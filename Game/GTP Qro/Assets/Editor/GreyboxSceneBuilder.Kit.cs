using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GTP.EditorTools
{
    /// <summary>
    /// Kit de construcción del entorno (mejoras de diseño): materiales con texturas generadas
    /// (Tools/generar_texturas.py), mallas con UV en metros y "lotes" que juntan muchas piezas pequeñas
    /// (ventanas, herrería, autos, postes...) en una malla por material. Así una fachada con cientos de piezas
    /// queda en 6-10 renderers estáticos en lugar de cientos de GameObjects; las mallas se guardan en
    /// Assets/_Scenes/Mallas/&lt;Escena&gt;_Mallas.asset.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private const string CityMatDir = "Assets/Materials/Ciudad";
        private const string TexDir = "Assets/Textures/Generadas";
        private const string MeshDir = "Assets/_Scenes/Mallas";

        private static readonly Dictionary<string, Material> cityMats = new Dictionary<string, Material>();
        private static readonly List<Mesh> sceneMeshes = new List<Mesh>();
        private static readonly List<Lote> openLotes = new List<Lote>();
        private static readonly Dictionary<string, Lote> sharedLotes = new Dictionary<string, Lote>();
        private static System.Random rnd = new System.Random(1);
        private static int sceneSeed;

        // =====================================================================
        // Datos de mallas base
        // =====================================================================
        private sealed class MeshData
        {
            public Vector3[] v;
            public Vector3[] n;
            public Vector2[] uv;
            public int[] t;
        }

        private static MeshData cubeData, cylinderData, quadData, sphereData;

        /// <summary>
        /// Copia una malla integrada y la normaliza a medidas conocidas (centrada, con <paramref name="halfExtents"/>):
        /// el "Cylinder.fbx" integrado no mide lo mismo que el primitivo de CreatePrimitive y las piezas salían al doble.
        /// </summary>
        private static MeshData FromMesh(Mesh m, Vector3 halfExtents)
        {
            Vector3[] v = m.vertices;
            Bounds b = new Bounds(v[0], Vector3.zero);
            foreach (Vector3 p in v) b.Encapsulate(p);
            Vector3 s = new Vector3(b.extents.x > 1e-5f ? halfExtents.x / b.extents.x : 1f,
                                    b.extents.y > 1e-5f ? halfExtents.y / b.extents.y : 1f,
                                    b.extents.z > 1e-5f ? halfExtents.z / b.extents.z : 1f);
            for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i] - b.center, s);
            return new MeshData { v = v, n = m.normals, uv = m.uv, t = m.triangles };
        }

        private static MeshData Cube => cubeData ??= FromMesh(Resources.GetBuiltinResource<Mesh>("Cube.fbx"), Vector3.one * 0.5f);
        private static MeshData Cylinder => cylinderData ??= FromMesh(Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"), new Vector3(0.5f, 1f, 0.5f));
        private static MeshData QuadM => quadData ??= FromMesh(Resources.GetBuiltinResource<Mesh>("Quad.fbx"), new Vector3(0.5f, 0.5f, 0f));
        private static MeshData LowSphere => sphereData ??= BuildLowSphere(10, 7);

        /// <summary>Esfera de pocos polígonos (88 vértices en lugar de 515): copas de árbol, vochos, cojines.</summary>
        private static MeshData BuildLowSphere(int lon, int lat)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            for (int y = 0; y <= lat; y++)
            {
                float a = Mathf.PI * y / lat;
                for (int x = 0; x <= lon; x++)
                {
                    float b = Mathf.PI * 2f * x / lon;
                    v.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * 0.5f);
                    uv.Add(new Vector2((float)x / lon, 1f - (float)y / lat));
                }
            }
            var t = new List<int>();
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int i = y * (lon + 1) + x;
                    t.AddRange(new[] { i, i + 1, i + lon + 1, i + 1, i + lon + 2, i + lon + 1 });
                }
            var n = new Vector3[v.Count];
            for (int i = 0; i < v.Count; i++) n[i] = v[i].normalized;
            return new MeshData { v = v.ToArray(), n = n, uv = uv.ToArray(), t = t.ToArray() };
        }

        /// <summary>Caja centrada con UV en metros (la textura no se estira aunque la caja sea larga).</summary>
        private static MeshData BoxData(Vector3 size, Vector2 uvOffset)
        {
            Vector3 h = size * 0.5f;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();

            void Face(Vector3 normal, Vector3 u, Vector3 w, float su, float sw)
            {
                // u, w: ejes de la cara (con longitud = media medida); normal: hacia afuera.
                Vector3 c = Vector3.Scale(normal, h);
                int s = v.Count;
                Vector3[] corners = { c - u - w, c + u - w, c + u + w, c - u + w };
                Vector2[] uvs =
                {
                    new Vector2(0f, 0f), new Vector2(su, 0f), new Vector2(su, sw), new Vector2(0f, sw)
                };
                for (int i = 0; i < 4; i++)
                {
                    v.Add(corners[i]);
                    n.Add(normal);
                    uv.Add(uvs[i] + uvOffset);
                }
                // Orden de los triángulos según la normal: en Unity una cara visible cumple cross(v1-v0, v2-v0)·normal > 0.
                if (Vector3.Dot(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]), normal) > 0f)
                    t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
                else
                    t.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            }

            Face(Vector3.back, new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), size.x, size.y);
            Face(Vector3.forward, new Vector3(-h.x, 0, 0), new Vector3(0, h.y, 0), size.x, size.y);
            Face(Vector3.left, new Vector3(0, 0, -h.z), new Vector3(0, h.y, 0), size.z, size.y);
            Face(Vector3.right, new Vector3(0, 0, h.z), new Vector3(0, h.y, 0), size.z, size.y);
            Face(Vector3.up, new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), size.x, size.z);
            Face(Vector3.down, new Vector3(h.x, 0, 0), new Vector3(0, 0, -h.z), size.x, size.z);
            return new MeshData { v = v.ToArray(), n = n.ToArray(), uv = uv.ToArray(), t = t.ToArray() };
        }

        /// <summary>
        /// Arco de tubo (sección circular o cuadrada con <paramref name="sides"/> = 4) en el plano XY, centrado en el origen:
        /// diademas de audífonos, arcos coloniales, cables.
        /// </summary>
        private static MeshData ArcData(float radius, float tube, float fromDeg, float toDeg, int segments, int sides)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(fromDeg, toDeg, (float)i / segments);
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 center = dir * radius;
                for (int j = 0; j <= sides; j++)
                {
                    float b = Mathf.PI * 2f * j / sides + (sides == 4 ? Mathf.PI / 4f : 0f);
                    Vector3 normal = dir * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v.Add(center + normal * tube);
                    n.Add(normal);
                    uv.Add(new Vector2((float)i / segments, (float)j / sides));
                }
            }
            for (int i = 0; i < segments; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a0 = i * (sides + 1) + j, a1 = a0 + 1, b0 = a0 + sides + 1, b1 = b0 + 1;
                    t.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            return new MeshData { v = v.ToArray(), n = n.ToArray(), uv = uv.ToArray(), t = t.ToArray() };
        }

        // =====================================================================
        // Lote: piezas en el espacio local de una raíz, combinadas por material al cerrar
        // =====================================================================
        private sealed class Lote
        {
            public readonly Transform root;
            public bool castShadows = true;
            private readonly Dictionary<Material, Acc> parts = new Dictionary<Material, Acc>();

            private sealed class Acc
            {
                public readonly List<Vector3> v = new List<Vector3>();
                public readonly List<Vector3> n = new List<Vector3>();
                public readonly List<Vector2> uv = new List<Vector2>();
                public readonly List<int> t = new List<int>();
            }

            public Lote(Transform root) { this.root = root; }

            public void Add(MeshData d, Matrix4x4 m, string mat) => Add(d, m, M(mat));

            public void Add(MeshData d, Matrix4x4 m, Material mat)
            {
                if (!parts.TryGetValue(mat, out Acc acc)) parts[mat] = acc = new Acc();
                int start = acc.v.Count;
                Matrix4x4 nm = m.inverse.transpose;
                for (int i = 0; i < d.v.Length; i++)
                {
                    acc.v.Add(m.MultiplyPoint3x4(d.v[i]));
                    acc.n.Add(nm.MultiplyVector(d.n[i]).normalized);
                    acc.uv.Add(d.uv != null && d.uv.Length == d.v.Length ? d.uv[i] : Vector2.zero);
                }
                bool flip = m.determinant < 0f;
                for (int i = 0; i < d.t.Length; i += 3)
                {
                    acc.t.Add(start + d.t[i]);
                    acc.t.Add(start + (flip ? d.t[i + 2] : d.t[i + 1]));
                    acc.t.Add(start + (flip ? d.t[i + 1] : d.t[i + 2]));
                }
            }

            // ---- Atajos (coordenadas locales a la raíz del lote) ----
            public void Box(Vector3 c, Vector3 s, string mat, Quaternion? r = null) =>
                Add(Cube, Matrix4x4.TRS(c, r ?? Quaternion.identity, s), mat);

            /// <summary>Caja con UV en metros: muros, suelos, cortinas metálicas.</summary>
            public void TexBox(Vector3 c, Vector3 s, string mat, Quaternion? r = null, Vector2 uvOffset = default) =>
                Add(BoxData(s, uvOffset), Matrix4x4.TRS(c, r ?? Quaternion.identity, Vector3.one), mat);

            /// <summary>Cilindro vertical: diámetro y altura reales.</summary>
            public void Cyl(Vector3 c, float diameter, float height, string mat, Quaternion? r = null) =>
                Add(Cylinder, Matrix4x4.TRS(c, r ?? Quaternion.identity, new Vector3(diameter, height * 0.5f, diameter)), mat);

            public void Ball(Vector3 c, Vector3 s, string mat, Quaternion? r = null) =>
                Add(LowSphere, Matrix4x4.TRS(c, r ?? Quaternion.identity, s), mat);

            /// <summary>Cuadro que mira hacia -Z local (hacia la calle en una fachada).</summary>
            public void Quad(Vector3 c, Vector2 s, string mat, Quaternion? r = null) =>
                Add(QuadM, Matrix4x4.TRS(c, r ?? Quaternion.identity, new Vector3(s.x, s.y, 1f)), mat);

            /// <summary>Barra entre dos puntos (cables, barandales, varillas).</summary>
            public void Bar(Vector3 a, Vector3 b, float thickness, string mat)
            {
                Vector3 d = b - a;
                if (d.sqrMagnitude < 1e-6f) return;
                Add(Cube, Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d.normalized, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up),
                    new Vector3(thickness, thickness, d.magnitude)), mat);
            }

            public void Finish()
            {
                foreach (var pair in parts)
                {
                    Acc acc = pair.Value;
                    if (acc.v.Count == 0) continue;
                    var mesh = new Mesh { name = root.name + "_" + pair.Key.name };
                    if (acc.v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                    mesh.SetVertices(acc.v);
                    mesh.SetNormals(acc.n);
                    mesh.SetUVs(0, acc.uv);
                    mesh.SetTriangles(acc.t, 0);
                    mesh.RecalculateBounds();
                    sceneMeshes.Add(mesh);

                    var go = new GameObject("Malla_" + pair.Key.name);
                    go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = pair.Key;
                    bool transparent = pair.Key.renderQueue >= (int)RenderQueue.Transparent;
                    renderer.shadowCastingMode = castShadows && !transparent ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    renderer.receiveShadows = true;
                    go.isStatic = root.gameObject.isStatic;
                }
                parts.Clear();
            }
        }

        /// <summary>Lote nuevo con su propia raíz (se cierra solo al guardar la escena).</summary>
        private static Lote NewLote(string name, Vector3 position, float yaw = 0f, Transform parent = null, bool isStatic = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.isStatic = isStatic;
            var lote = new Lote(go.transform);
            openLotes.Add(lote);
            return lote;
        }

        /// <summary>Lote común de la escena (suelo, mobiliario urbano): una sola raíz en el origen.</summary>
        private static Lote Shared(string name)
        {
            if (sharedLotes.TryGetValue(name, out Lote lote)) return lote;
            lote = NewLote(name, Vector3.zero);
            sharedLotes[name] = lote;
            return lote;
        }

        private static void ResetKit(int seed)
        {
            sceneMeshes.Clear();
            openLotes.Clear();
            sharedLotes.Clear();
            rnd = new System.Random(seed);
        }

        /// <summary>Cierra todos los lotes y guarda sus mallas en un asset por escena.</summary>
        private static void FlushKit(string sceneName)
        {
            foreach (Lote lote in openLotes) lote.Finish();
            openLotes.Clear();
            sharedLotes.Clear();

            EnsureFolder(MeshDir);
            string path = MeshDir + "/" + sceneName + "_Mallas.asset";
            AssetDatabase.DeleteAsset(path);
            if (sceneMeshes.Count == 0) return;
            foreach (Mesh mesh in sceneMeshes) Compress(mesh);
            AssetDatabase.CreateAsset(sceneMeshes[0], path);
            for (int i = 1; i < sceneMeshes.Count; i++) AssetDatabase.AddObjectToAsset(sceneMeshes[i], path);
            sceneMeshes.Clear();
        }

        /// <summary>Compresión de malla (cuantiza vértices): el asset de mallas por escena pesa varias veces menos.</summary>
        private static void Compress(Mesh mesh) => MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Low);

        // =====================================================================
        // Azar determinista
        // =====================================================================
        private static float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        private static int Ri(int a, int bExclusive) => rnd.Next(a, bExclusive);
        private static bool Chance(float p) => rnd.NextDouble() < p;
        private static T Pick<T>(params T[] items) => items[rnd.Next(items.Length)];

        // =====================================================================
        // Texturas y materiales
        // =====================================================================
        private static readonly string[] ClampedPrefixes =
            { "grafiti_", "tag_", "letrero_", "placa_", "celular_", "foto_", "poster", "ventana_", "tienda_", "cielo_" };

        private static void ConfigureTextures()
        {
            if (!AssetDatabase.IsValidFolder(TexDir))
                throw new InvalidOperationException("Faltan las texturas: ejecuta 'python Tools/generar_texturas.py' en Game/GTP Qro.");
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                string file = Path.GetFileNameWithoutExtension(path);
                bool clamp = false;
                foreach (string p in ClampedPrefixes) clamp |= file.StartsWith(p, StringComparison.Ordinal);
                bool alpha = file.StartsWith("grafiti_") || file.StartsWith("tag_") || file == "malla";
                TextureWrapMode wrap = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;

                bool changed = importer.textureType != TextureImporterType.Default || importer.wrapMode != wrap ||
                               importer.alphaIsTransparency != alpha || importer.anisoLevel != 8 || importer.maxTextureSize != 1024 ||
                               !importer.mipmapEnabled;
                if (!changed) continue;
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.wrapMode = wrap;
                importer.alphaIsTransparency = alpha;
                importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                importer.anisoLevel = 8;
                importer.maxTextureSize = 1024;
                importer.filterMode = FilterMode.Trilinear;
                importer.SaveAndReimport();
            }
        }

        private static Texture2D Tex(string file)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + file + ".png");
            if (t == null) throw new InvalidOperationException("Falta la textura " + file + ".png (Tools/generar_texturas.py)");
            return t;
        }

        private static Material M(string name)
        {
            if (cityMats.TryGetValue(name, out Material m) && m != null) return m;
            throw new InvalidOperationException("Material de ciudad no definido: " + name);
        }

        /// <param name="tile">Metros que cubre la textura (las mallas del kit tienen UV en metros). 0 = UV 0..1.</param>
        private static Material CityMat(string name, Color color, float smooth = 0.12f, string tex = null, float tile = 0f,
                                        Color? emission = null, string emissionTex = null, bool transparent = false,
                                        float metallic = 0f, Vector2? tileXY = null)
        {
            EnsureFolder(CityMatDir);
            Material m = LoadOrCreate(name, "Universal Render Pipeline/Lit", CityMatDir);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metallic);
            Vector2 scale = tileXY ?? (tile > 0f ? new Vector2(1f / tile, 1f / tile) : Vector2.one);
            Texture2D baseTex = tex != null ? Tex(tex) : null;
            m.SetTexture("_BaseMap", baseTex);
            m.SetTextureScale("_BaseMap", scale);
            m.SetTexture("_MainTex", baseTex);
            m.SetTextureScale("_MainTex", scale);

            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.SetTexture("_EmissionMap", emissionTex != null ? Tex(emissionTex) : baseTex);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
                m.SetTexture("_EmissionMap", null);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                // Igual que lo deja la validación de URP ("Preserve Specular"): el shader premultiplica el alfa.
                m.SetFloat("_BlendModePreserveSpecular", 1f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_AlphaClip", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHATEST_ON");
                m.SetShaderPassEnabled("ShadowCaster", false);
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.SetOverrideTag("RenderType", "Opaque");
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetShaderPassEnabled("ShadowCaster", true);
                m.renderQueue = -1;
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            cityMats[name] = m;
            return m;
        }

        private static Color H(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        /// <summary>Paletas de fachada (colores de barrio de Querétaro: ocres, terracotas, pasteles).</summary>
        private static readonly string[] Facades =
            { "Ocre", "Terracota", "Crema", "Rosa", "VerdeAgua", "Azul", "Amarillo", "Blanco", "Lila", "Naranja", "Gris", "Durazno" };

        private static readonly string[] CarColors =
            { "Rojo", "Blanco", "Plata", "Azul", "Verde", "Negro", "Beige", "Amarillo", "Vino", "Celeste" };

        private static void CreateCityMaterials()
        {
            cityMats.Clear();
            ConfigureTextures();

            // Suelos
            CityMat("Asfalto", new Color(0.92f, 0.92f, 0.95f), 0.32f, "asfalto", 5f);
            CityMat("Banqueta", Color.white, 0.12f, "banqueta", 2f);
            CityMat("Cantera_Piso", Color.white, 0.18f, "cantera", 2f);
            CityMat("Pasto_Suelo", Color.white, 0.05f, "pasto", 3f);
            CityMat("Tierra", Color.white, 0.05f, "tierra", 3f);
            CityMat("Madera_Piso", Color.white, 0.35f, "madera_piso", 2f);
            CityMat("Concreto_Piso", new Color(0.78f, 0.78f, 0.76f), 0.15f, "banqueta", 4f);
            CityMat("Charco", new Color(0.05f, 0.06f, 0.08f, 0.85f), 0.98f, transparent: true);
            CityMat("Mancha", new Color(0.02f, 0.02f, 0.02f, 0.55f), 0.6f, transparent: true);
            CityMat("Agua", new Color(0.7f, 0.85f, 1f), 0.95f, "agua", 2f, new Color(0.05f, 0.18f, 0.25f));

            // Muros
            var facade = new Dictionary<string, string>
            {
                { "Ocre", "#d6a24e" }, { "Terracota", "#bf6446" }, { "Crema", "#e8dcbf" }, { "Rosa", "#d98ea0" },
                { "VerdeAgua", "#86bfb0" }, { "Azul", "#6a8fc4" }, { "Amarillo", "#e6c55a" }, { "Blanco", "#ebe8e1" },
                { "Lila", "#a58cc2" }, { "Naranja", "#de8a48" }, { "Gris", "#a3a3a0" }, { "Durazno", "#e8b08a" },
                { "Cuarto", "#7fa6cf" }, { "Morado", "#8a5fb0" }
            };
            foreach (var pair in facade)
                CityMat("Estuco_" + pair.Key, H(pair.Value), 0.08f, "estuco", 2f);
            CityMat("Block", Color.white, 0.05f, "block", 2f);
            CityMat("Ladrillo", Color.white, 0.08f, "ladrillo", 2f);
            CityMat("Lamina", Color.white, 0.35f, "lamina", 2f, metallic: 0.3f);
            CityMat("Lamina_Verde", H("#7fb08a"), 0.35f, "lamina", 2f, metallic: 0.3f);
            CityMat("Lamina_Azul", H("#7f9ccf"), 0.35f, "lamina", 2f, metallic: 0.3f);
            CityMat("Lamina_Roja", H("#c47a6a"), 0.35f, "lamina", 2f, metallic: 0.3f);
            CityMat("Cortina_Puerta", H("#b0aaa0"), 0.35f, "lamina", 0f, metallic: 0.3f, tileXY: new Vector2(1f, 1.1f));
            CityMat("Cantera_Muro", H("#d9a58f"), 0.1f, "cantera", 2f);
            CityMat("Triplay", Color.white, 0.1f, "triplay", 2f);
            CityMat("Fachada_Fondo", H("#b9b3c4"), 0.1f, "fachada_fondo", 0f, new Color(1.6f, 1.4f, 1.2f), "fachada_fondo_emision",
                tileXY: new Vector2(1f / 16f, 1f / 12f));
            CityMat("Azotea_Roja", H("#9a4234"), 0.2f, "estuco", 2f);
            CityMat("Azotea_Gris", H("#8a8a88"), 0.15f, "estuco", 2f);
            CityMat("Azotea_Blanca", H("#cfcbc2"), 0.2f, "estuco", 2f);

            // Detalles de fachada
            CityMat("Concreto", H("#8f8d88"), 0.12f);
            CityMat("Concreto_Claro", H("#c9c5bc"), 0.12f);
            CityMat("Marco", H("#dedad2"), 0.2f);
            CityMat("Herreria", H("#18181b"), 0.45f, metallic: 0.4f);
            CityMat("Metal", H("#8a8e94"), 0.5f, metallic: 0.5f);
            CityMat("Metal_Oscuro", H("#3b3e44"), 0.45f, metallic: 0.4f);
            CityMat("Puerta_Madera", H("#6e4528"), 0.25f);
            CityMat("Puerta_Metal", H("#3f5068"), 0.35f, metallic: 0.2f);
            CityMat("Puerta_Roja", H("#8a2a22"), 0.35f, metallic: 0.2f);
            CityMat("Zoclo_Rojo", H("#7a2f24"), 0.15f);
            CityMat("Zoclo_Gris", H("#4d4d50"), 0.15f);
            CityMat("Zoclo_Verde", H("#2f5a44"), 0.15f);
            CityMat("Ventana_Luz", Color.white, 0.6f, "ventana_luz", 0f, new Color(1.25f, 1.1f, 0.95f));
            CityMat("Ventana_TV", Color.white, 0.6f, "ventana_tv", 0f, new Color(0.9f, 1f, 1.3f));
            CityMat("Ventana_Oscura", Color.white, 0.9f, "ventana_oscura", 0f);
            CityMat("Tienda_Interior", Color.white, 0.3f, "tienda_interior", 0f, new Color(1.1f, 1.1f, 1.05f));
            CityMat("Foco_Calido", H("#ffe2a8"), 0.5f, emission: H("#ffcf7a") * 2.6f);
            CityMat("Foco_Blanco", H("#f4f8ff"), 0.5f, emission: H("#e8f0ff") * 2.4f);
            CityMat("Foco_Rojo", H("#ff6050"), 0.5f, emission: H("#ff3020") * 2.6f);
            CityMat("Neon_Verde", H("#30ff80"), 0.5f, emission: H("#20ff70") * 3.5f);
            CityMat("Neon_Rosa", H("#ff5fc0"), 0.5f, emission: H("#ff3fb0") * 3.2f);
            CityMat("Medidor", H("#b5b8ba"), 0.4f, metallic: 0.3f);
            CityMat("PVC", H("#9a9c9e"), 0.3f);
            CityMat("Tinaco", H("#16161a"), 0.35f);
            CityMat("Gas", H("#e4e4e0"), 0.45f, metallic: 0.2f);
            CityMat("Cable", H("#0c0c0e"), 0.2f);
            foreach (var pair in new Dictionary<string, string>
                     { { "Rojo", "#b8302a" }, { "Verde", "#2f7a4a" }, { "Azul", "#2b5c9c" }, { "Amarillo", "#d9a520" }, { "Rosa", "#d45a92" }, { "Blanco", "#e6e6e0" } })
            {
                CityMat("Toldo_" + pair.Key, H(pair.Value), 0.2f);
                CityMat("Ropa_" + pair.Key, H(pair.Value), 0.1f);
            }
            CityMat("Linea_Amarilla", H("#e8b923"), 0.3f, emission: H("#e8b923") * 0.12f);
            CityMat("Linea_Blanca", H("#e8e8e0"), 0.3f, emission: H("#e8e8e0") * 0.1f);
            CityMat("Guarnicion", H("#a7a49c"), 0.15f);
            CityMat("Guarnicion_Amarilla", H("#d9b02a"), 0.25f);
            CityMat("Tope_Amarillo", H("#e8c020"), 0.3f);
            CityMat("Tope_Negro", H("#1c1c1e"), 0.3f);
            CityMat("Coladera", H("#5a5a5e"), 0.45f, metallic: 0.4f);
            CityMat("Obra_Naranja", H("#f06a18"), 0.35f, emission: H("#f06a18") * 0.15f);
            CityMat("Obra_Blanco", H("#f0f0ea"), 0.35f, emission: H("#f0f0ea") * 0.1f);
            CityMat("Malla_Ciclonica", new Color(0.55f, 0.57f, 0.6f, 0.55f), 0.2f, "malla", 0f, transparent: true, tileXY: new Vector2(1f, 1f))
                .SetFloat("_Cull", 0f); // doble cara: se ve desde cualquier lado

            // Vegetación
            CityMat("Tronco", H("#5a4030"), 0.1f);
            CityMat("Hojas", H("#2f5e2c"), 0.08f);
            CityMat("Hojas_Claro", H("#4a7d36"), 0.08f);
            CityMat("Hojas_Oscuro", H("#24481f"), 0.08f);
            CityMat("Arbusto", H("#3a6a2c"), 0.08f);
            CityMat("Flor_Rosa", H("#e85aa0"), 0.1f);
            CityMat("Flor_Amarilla", H("#f2c63a"), 0.1f);
            CityMat("Maceta", H("#a8502e"), 0.15f);

            // Autos
            var car = new Dictionary<string, string>
            {
                { "Rojo", "#9c1f1f" }, { "Blanco", "#dadad4" }, { "Plata", "#9ea4aa" }, { "Azul", "#22427a" }, { "Verde", "#2f5e45" },
                { "Negro", "#1c1c20" }, { "Beige", "#c8b88a" }, { "Amarillo", "#d9a81f" }, { "Vino", "#5e1a2a" }, { "Celeste", "#6fa3c8" }
            };
            foreach (var pair in car) CityMat("Auto_" + pair.Key, H(pair.Value), 0.72f, metallic: 0.35f);
            CityMat("Patrulla_Azul", H("#1d3d8a"), 0.72f, metallic: 0.3f);
            CityMat("Llanta", H("#121214"), 0.25f);
            CityMat("Rin", H("#a6aaae"), 0.6f, metallic: 0.7f);
            CityMat("Vidrio_Auto", H("#1a222c"), 0.95f, metallic: 0.2f);
            CityMat("Faro", H("#fff6d0"), 0.6f, emission: H("#fff0c0") * 0.35f);
            CityMat("Calavera", H("#ff3020"), 0.6f, emission: H("#ff2010") * 0.45f);
            CityMat("Plastico_Negro", H("#202022"), 0.3f);
            CityMat("Placa", H("#e8e8e8"), 0.4f);
            CityMat("Torreta_Roja", H("#ff2a1a"), 0.6f, emission: H("#ff2a1a") * 3f);
            CityMat("Torreta_Azul", H("#2a5aff"), 0.6f, emission: H("#2a5aff") * 3f);

            // Contenedor, cajas
            CityMat("Contenedor_Verde", H("#2f5a3c"), 0.35f, metallic: 0.3f);
            CityMat("Contenedor_Tapa", H("#1f3d29"), 0.35f, metallic: 0.2f);
            CityMat("Bolsa_Basura", H("#101012"), 0.7f);
            CityMat("Tarima", H("#9c7a4e"), 0.1f);
            CityMat("Caja_Carton", H("#b08a5a"), 0.1f);
            CityMat("Barrera_Concreto", H("#b8b4aa"), 0.1f);
            CityMat("Llanta_Vieja", H("#18181a"), 0.2f);
            CityMat("Oxido", H("#7a4a2c"), 0.2f, metallic: 0.2f);

            // Letreros, grafitis, placas (calcomanías con UV 0..1)
            foreach (string sign in new[] { "abarrotes", "tortilleria", "farmacia", "taller", "lavanderia", "papeleria", "tacos", "cerrajeria", "serenta", "parque", "bodega", "obra" })
                CityMat("Letrero_" + sign, Color.white, 0.3f, "letrero_" + sign, 0f, new Color(0.55f, 0.55f, 0.55f));
            foreach (string plate in new[] { "mezquite", "acueducto", "luna" })
                CityMat("Placa_" + plate, Color.white, 0.4f, "placa_" + plate, 0f, new Color(0.35f, 0.35f, 0.35f));
            foreach (string g in new[] { "no_es_salida", "tu_vida", "necesitas", "pide_ayuda", "los_tuyos", "dosis", "el_punto" })
                CityMat("Grafiti_" + g, Color.white, 0.25f, "grafiti_" + g, 0f, new Color(0.42f, 0.42f, 0.42f), transparent: true);
            foreach (string t in new[] { "krono", "zeta", "brk", "vato" })
                CityMat("Tag_" + t, Color.white, 0.2f, "tag_" + t, 0f, new Color(0.15f, 0.15f, 0.15f), transparent: true);

            // Objetos y cuarto
            CityMat("Celular_Pantalla", Color.white, 0.9f, "celular_pantalla", 0f, new Color(1.25f, 1.25f, 1.25f));
            CityMat("Celular_Cuerpo", H("#121216"), 0.85f, metallic: 0.4f);
            CityMat("Celular_Funda", H("#2a6cc0"), 0.3f);
            CityMat("Foto", Color.white, 0.4f, "foto_spot", 0f, new Color(0.35f, 0.35f, 0.35f));
            CityMat("Poster", Color.white, 0.3f, "poster", 0f, new Color(0.2f, 0.2f, 0.2f));
            CityMat("Sarape", Color.white, 0.1f, "sarape", 2f);
            CityMat("Sarape_Uv", Color.white, 0.1f, "sarape", 0f);
            CityMat("Cielo_Ventana", Color.white, 0.6f, "cielo_atardecer", 0f, new Color(1.2f, 1.1f, 1f));
            CityMat("Audifonos_Negro", H("#141418"), 0.55f, metallic: 0.2f);
            CityMat("Audifonos_Acento", H("#e0303c"), 0.6f, emission: H("#e0303c") * 0.35f);
            CityMat("Audifonos_Cojin", H("#2c2c33"), 0.15f);
            CityMat("Metal_Brillante", H("#c8ccd2"), 0.8f, metallic: 0.9f);
            CityMat("Powerbank", H("#26292f"), 0.55f, metallic: 0.3f);
            CityMat("Powerbank_Franja", H("#e8e8ea"), 0.5f);
            CityMat("LED_Cian", H("#40e8ff"), 0.6f, emission: H("#30e0ff") * 3.2f);
            CityMat("Halo_Cian", new Color(0.3f, 0.9f, 1f, 0.45f), 0.2f, emission: new Color(0.2f, 0.9f, 1.1f), transparent: true);
            CityMat("Mueble", H("#7a5236"), 0.3f);
            CityMat("Mueble_Claro", H("#b48a5e"), 0.3f);
            CityMat("Colchon", H("#e6e2da"), 0.1f);
            CityMat("Almohada", H("#f2f0ea"), 0.1f);
            CityMat("Pantalla_Laptop", H("#2a4a8a"), 0.9f, emission: H("#4a7ad8") * 1.2f);
            CityMat("Plastico_Gris", H("#4a4c52"), 0.4f);
            CityMat("Libro_1", H("#b83a3a"), 0.2f);
            CityMat("Libro_2", H("#3a6ab8"), 0.2f);
            CityMat("Libro_3", H("#e0b84a"), 0.2f);
            CityMat("Libro_4", H("#3a9a5a"), 0.2f);
            CityMat("Lampara_Pantalla", H("#f0e6c8"), 0.2f, emission: H("#ffd890") * 1.6f);
            CityMat("Tela_Cortina", H("#c0503c"), 0.1f);
        }
    }
}
