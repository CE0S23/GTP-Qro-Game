using UnityEngine;
using UnityEngine.Rendering;

namespace GTP.EditorTools
{
    /// <summary>
    /// Objetos con los que se interactúa y escenografía especial (mejoras de diseño):
    /// celular con pantalla de bloqueo (notificaciones, 12 % de batería) que vibra hasta que lo revisas,
    /// audífonos de diadema modelados, baterías portátiles (power bank) que flotan, grafitis pintados sobre el muro
    /// (calcomanía con letras bubble en lugar del panel rosa con texto flotante), foto enmarcada, muebles del cuarto,
    /// fuente de la plaza, mirador y la ciudad con el acueducto vista desde el Spot.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private static Mesh headbandMesh;

        /// <summary>Malla de la diadema de los audífonos del personaje (se guarda con las mallas de la escena).</summary>
        private static Mesh HeadbandMesh()
        {
            if (headbandMesh != null) return headbandMesh;
            MeshData d = ArcData(0.25f, 0.032f, 0f, 180f, 18, 8);
            headbandMesh = new Mesh { name = "Diadema_Audifonos" };
            headbandMesh.SetVertices(d.v);
            headbandMesh.SetNormals(d.n);
            headbandMesh.SetUVs(0, d.uv);
            headbandMesh.SetTriangles(d.t, 0);
            headbandMesh.RecalculateBounds();
            sceneMeshes.Add(headbandMesh);
            return headbandMesh;
        }

        // =====================================================================
        // Grafitis
        // =====================================================================
        /// <summary>
        /// Grafiti interactivo: el collider (mismo tamaño que el panel del beta) queda pegado al muro y la pieza se
        /// pinta en la pared como calcomanía. Una lámpara de pared lo ilumina para que se lea de noche.
        /// </summary>
        private static GameObject Graffiti(string name, float x, float z, string text, string thought, string art,
                                           float width = 3f, float depth = 0.15f, float decalWidth = 0f, float decalY = 1.35f,
                                           bool lamp = true, string prompt = "Leer grafiti", string speaker = "Grafiti", float aspect = 2f)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(x, 0f, z);
            root.isStatic = true;
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(width, 1.6f, depth);
            root.AddComponent<Graffiti>().Configure(text, thought, prompt, speaker);

            float dw = decalWidth > 0f ? decalWidth : width * 1.4f;
            float dh = dw / aspect;
            float wallZ = z + depth * 0.5f + 0.012f;
            Lote L = Shared("Calcomanias");
            L.castShadows = false;
            L.Quad(new Vector3(x, decalY, wallZ), new Vector2(dw, dh), art);

            if (lamp)
            {
                Lote m = Shared("Mobiliario");
                float top = decalY + dh * 0.5f + 0.35f;
                m.Box(new Vector3(x, top, wallZ - 0.1f), new Vector3(0.5f, 0.08f, 0.2f), "Metal_Oscuro");
                m.Bar(new Vector3(x, top, wallZ), new Vector3(x, top + 0.1f, wallZ - 0.45f), 0.04f, "Metal_Oscuro");
                m.Box(new Vector3(x, top + 0.08f, wallZ - 0.5f), new Vector3(0.36f, 0.1f, 0.22f), "Foco_Calido");
                var lightGo = new GameObject("Luz_" + name);
                lightGo.transform.position = new Vector3(x, top - 0.2f, wallZ - 1.3f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 5.5f;
                light.intensity = 2.4f;
                light.color = new Color(1f, 0.88f, 0.7f);
                light.shadows = LightShadows.None;
            }
            return root;
        }

        // =====================================================================
        // Batería portátil (power bank)
        // =====================================================================
        private static void Pickup(string name, float x, float z)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(x, 0.6f, z);
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.5f, 2.1f, 1.05f); // mismo alcance que el cubo del beta (0.5 × 0.7 × 0.35 con collider × 3)
            var pickup = root.AddComponent<BatteryPickup>();

            Lote model = NewLote("Modelo", root.transform.position, 0f, root.transform, isStatic: false);
            model.root.localRotation = Quaternion.Euler(0f, 25f, 0f);
            model.root.localScale = Vector3.one * 1.3f;
            // Inclinada hacia la cámara cenital para que se vea la cara con los LED.
            Quaternion tilt = Quaternion.Euler(-38f, 0f, 0f);
            model.Box(tilt * new Vector3(0f, 0f, 0f), new Vector3(0.42f, 0.68f, 0.16f), "Powerbank", tilt);
            model.Box(tilt * new Vector3(0f, 0.16f, 0f), new Vector3(0.425f, 0.09f, 0.165f), "Powerbank_Franja", tilt);
            for (int k = 0; k < 4; k++)
                model.Box(tilt * new Vector3(-0.12f + k * 0.08f, -0.18f, -0.082f), new Vector3(0.06f, 0.06f, 0.012f), k < 1 ? "Calavera" : "LED_Cian", tilt);
            model.Box(tilt * new Vector3(0f, 0.05f, -0.082f), new Vector3(0.2f, 0.2f, 0.01f), "LED_Cian", tilt * Quaternion.Euler(0f, 0f, 45f));
            model.Box(tilt * new Vector3(0f, 0.345f, 0f), new Vector3(0.14f, 0.03f, 0.06f), "Plastico_Negro", tilt);
            model.Add(ArcData(0.16f, 0.016f, 0f, 200f, 12, 6), Matrix4x4.TRS(tilt * new Vector3(0.05f, 0.36f, 0f), tilt, Vector3.one), "Plastico_Negro");
            model.castShadows = true;
            pickup.Configure(model.root);

            Lote halo = NewLote("Halo", root.transform.position + Vector3.down * 0.57f, 0f, root.transform, isStatic: false);
            halo.castShadows = false;
            halo.Ball(Vector3.up * 0.12f, new Vector3(1.4f, 0.01f, 1.4f), "Halo_Cian");

            var lightGo = new GameObject("Luz_Bateria");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 3.2f;
            light.intensity = 2.2f;
            light.color = new Color(0.3f, 0.9f, 1f);
            light.shadows = LightShadows.None;
        }

        // =====================================================================
        // Celular y audífonos (Cuarto)
        // =====================================================================
        /// <summary>Celular sobre el escritorio, con la pantalla de bloqueo hacia arriba. Vibra y brilla hasta revisarlo.</summary>
        private static GameObject Celular(Vector3 position)
        {
            var root = new GameObject("Celular");
            root.transform.position = position;
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.6f, 0.3f, 0.8f);

            Lote m = NewLote("Modelo", position, 0f, root.transform);
            m.root.localRotation = Quaternion.Euler(0f, -12f, 0f);
            m.Box(new Vector3(0f, -0.035f, 0f), new Vector3(0.28f, 0.03f, 0.52f), "Celular_Funda");
            m.Box(new Vector3(0f, -0.019f, 0f), new Vector3(0.26f, 0.004f, 0.5f), "Celular_Cuerpo");
            m.Quad(new Vector3(0f, -0.016f, 0f), new Vector2(0.235f, 0.47f), "Celular_Pantalla", Quaternion.Euler(90f, 0f, 0f));
            m.Box(new Vector3(0.07f, -0.05f, 0.18f), new Vector3(0.08f, 0.01f, 0.08f), "Celular_Cuerpo"); // cámara (abajo)
            m.castShadows = true;

            var lightGo = new GameObject("Brillo_Pantalla");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 1.9f;
            light.intensity = 1f;
            light.color = new Color(0.75f, 0.85f, 1f);
            light.shadows = LightShadows.None;
            root.AddComponent<AttentionPulse>().Configure(light, 0.35f, 2f, 1.4f, SoundKeys.PhoneBuzz, 4f);
            return root;
        }

        /// <summary>Audífonos de diadema sobre la cama (más grandes que en la realidad para que se lean desde arriba).</summary>
        private static GameObject AudifonosProp(Vector3 position)
        {
            var root = new GameObject("Audifonos");
            root.transform.position = position;
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.9f, 0.3f, 0.8f);

            Lote m = NewLote("Modelo", position, 0f, root.transform);
            m.root.localRotation = Quaternion.Euler(0f, 18f, 0f);
            m.root.localScale = Vector3.one * 1.35f;
            Quaternion flat = Quaternion.Euler(90f, 0f, 0f); // el arco queda acostado, abriendo hacia -Z
            m.Add(ArcData(0.26f, 0.032f, 0f, 180f, 18, 8), Matrix4x4.TRS(new Vector3(0f, -0.02f, -0.06f), flat, Vector3.one), "Audifonos_Negro");
            m.Add(ArcData(0.262f, 0.042f, 50f, 130f, 10, 8), Matrix4x4.TRS(new Vector3(0f, -0.016f, -0.06f), flat, Vector3.one), "Audifonos_Cojin");
            m.Add(ArcData(0.258f, 0.036f, 20f, 30f, 3, 8), Matrix4x4.TRS(new Vector3(0f, -0.018f, -0.06f), flat, Vector3.one), "Audifonos_Acento");
            m.Add(ArcData(0.258f, 0.036f, 150f, 160f, 3, 8), Matrix4x4.TRS(new Vector3(0f, -0.018f, -0.06f), flat, Vector3.one), "Audifonos_Acento");
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 cup = new Vector3(side * 0.28f, -0.02f, -0.08f);
                Quaternion axis = Quaternion.Euler(0f, 0f, 90f);
                m.Cyl(cup, 0.24f, 0.1f, "Audifonos_Negro", axis);
                m.Cyl(cup + new Vector3(side * 0.055f, 0f, 0f), 0.2f, 0.02f, "Audifonos_Acento", axis);
                m.Cyl(cup - new Vector3(side * 0.06f, 0f, 0f), 0.2f, 0.04f, "Audifonos_Cojin", axis);
                m.Box(new Vector3(side * 0.262f, -0.01f, -0.0f), new Vector3(0.03f, 0.03f, 0.1f), "Metal_Brillante");
            }
            // Cable enrollado a un lado.
            m.Add(ArcData(0.09f, 0.008f, 0f, 330f, 16, 5), Matrix4x4.TRS(new Vector3(0.42f, -0.05f, 0.12f), flat, Vector3.one), "Audifonos_Negro");
            m.castShadows = true;
            return root;
        }

        // =====================================================================
        // Cuarto
        // =====================================================================
        private static void CuartoMuebles()
        {
            // Cama (mismo collider que el cubo del beta: 3 × 0.7 × 2)
            Lote cama = NewLote("Cama", new Vector3(-4f, 0f, 2.6f));
            var c1 = cama.root.gameObject.AddComponent<BoxCollider>();
            c1.center = new Vector3(0f, 0.35f, 0f);
            c1.size = new Vector3(3f, 0.7f, 2f);
            cama.Box(new Vector3(0f, 0.17f, 0f), new Vector3(3f, 0.3f, 2f), "Mueble");
            foreach (float x in new[] { -1.42f, 1.42f })
                foreach (float z in new[] { -0.92f, 0.92f })
                    cama.Box(new Vector3(x, 0.05f, z), new Vector3(0.12f, 0.1f, 0.12f), "Mueble");
            cama.Box(new Vector3(0f, 0.42f, 0f), new Vector3(2.9f, 0.2f, 1.9f), "Colchon");
            cama.TexBox(new Vector3(0.42f, 0.55f, 0f), new Vector3(2.05f, 0.08f, 1.96f), "Sarape");
            cama.Box(new Vector3(-0.58f, 0.58f, 0f), new Vector3(0.18f, 0.1f, 1.97f), "Sarape_Uv");
            cama.Ball(new Vector3(-1.08f, 0.6f, 0f), new Vector3(0.55f, 0.22f, 1.25f), "Almohada");
            cama.Box(new Vector3(-1.52f, 0.55f, 0f), new Vector3(0.1f, 1.1f, 2.02f), "Mueble");

            // Escritorio (2.6 × 0.9 × 1.2) con laptop, lámpara y silla
            Lote esc = NewLote("Escritorio", new Vector3(3.8f, 0f, 3.4f));
            var c2 = esc.root.gameObject.AddComponent<BoxCollider>();
            c2.center = new Vector3(0f, 0.45f, 0f);
            c2.size = new Vector3(2.6f, 0.9f, 1.2f);
            esc.Box(new Vector3(0f, 0.87f, 0f), new Vector3(2.6f, 0.06f, 1.2f), "Mueble_Claro");
            foreach (float x in new[] { -1.24f, 1.24f })
                foreach (float z in new[] { -0.54f, 0.54f })
                    esc.Box(new Vector3(x, 0.42f, z), new Vector3(0.06f, 0.84f, 0.06f), "Metal_Oscuro");
            esc.Box(new Vector3(0.95f, 0.5f, 0.05f), new Vector3(0.55f, 0.6f, 1.05f), "Mueble");
            esc.Box(new Vector3(0.95f, 0.62f, -0.48f), new Vector3(0.4f, 0.03f, 0.02f), "Metal_Brillante");
            esc.Box(new Vector3(0.8f, 0.915f, -0.1f), new Vector3(0.62f, 0.03f, 0.44f), "Plastico_Gris");
            Quaternion tilt = Quaternion.Euler(-14f, 0f, 0f);
            esc.Box(new Vector3(0.8f, 1.12f, 0.15f), new Vector3(0.62f, 0.42f, 0.02f), "Plastico_Gris", tilt);
            esc.Quad(new Vector3(0.8f, 1.12f, 0.135f), new Vector2(0.56f, 0.36f), "Pantalla_Laptop", tilt);
            esc.Box(new Vector3(0.3f, 0.91f, -0.2f), new Vector3(0.08f, 0.03f, 0.12f), "Plastico_Gris");
            esc.Cyl(new Vector3(-0.95f, 0.915f, 0.35f), 0.2f, 0.03f, "Metal_Oscuro");
            esc.Bar(new Vector3(-0.95f, 0.92f, 0.35f), new Vector3(-0.9f, 1.32f, 0.3f), 0.03f, "Metal_Oscuro");
            esc.Bar(new Vector3(-0.9f, 1.32f, 0.3f), new Vector3(-0.75f, 1.38f, 0.1f), 0.03f, "Metal_Oscuro");
            esc.Cyl(new Vector3(-0.72f, 1.32f, 0.05f), 0.24f, 0.16f, "Lampara_Pantalla", Quaternion.Euler(-20f, 0f, 0f));
            esc.Box(new Vector3(-0.3f, 0.95f, 0.38f), new Vector3(0.3f, 0.08f, 0.22f), "Libro_2");
            esc.Box(new Vector3(-0.3f, 1.01f, 0.38f), new Vector3(0.28f, 0.05f, 0.2f), "Libro_3");
            // Silla (sin collider: el jugador no se atora frente al escritorio)
            esc.Box(new Vector3(-0.1f, 0.5f, -1.0f), new Vector3(0.52f, 0.07f, 0.5f), "Plastico_Gris");
            esc.Box(new Vector3(-0.1f, 0.85f, -1.25f), new Vector3(0.5f, 0.6f, 0.06f), "Plastico_Gris");
            esc.Cyl(new Vector3(-0.1f, 0.26f, -1.0f), 0.06f, 0.46f, "Metal");
            esc.Box(new Vector3(-0.1f, 0.04f, -1.0f), new Vector3(0.6f, 0.04f, 0.06f), "Metal");
            esc.Box(new Vector3(-0.1f, 0.04f, -1.0f), new Vector3(0.06f, 0.04f, 0.6f), "Metal");
            var lamp = new GameObject("Luz_Lampara");
            lamp.transform.position = new Vector3(3.1f, 1.2f, 3.4f);
            var l = lamp.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 3.5f;
            l.intensity = 1.8f;
            l.color = new Color(1f, 0.82f, 0.55f);

            // Librero (0.8 × 1.6 × 2.5) contra la pared oeste
            Lote rep = NewLote("Repisa", new Vector3(-5.6f, 0f, -2.5f));
            var c3 = rep.root.gameObject.AddComponent<BoxCollider>();
            c3.center = new Vector3(0f, 0.8f, 0f);
            c3.size = new Vector3(0.8f, 1.6f, 2.5f);
            rep.Box(new Vector3(-0.37f, 0.8f, 0f), new Vector3(0.06f, 1.6f, 2.5f), "Mueble");
            foreach (float z in new[] { -1.22f, 1.22f })
                rep.Box(new Vector3(0f, 0.8f, z), new Vector3(0.8f, 1.6f, 0.06f), "Mueble");
            foreach (float y in new[] { 0.03f, 0.55f, 1.07f, 1.58f })
                rep.Box(new Vector3(0f, y, 0f), new Vector3(0.78f, 0.04f, 2.44f), "Mueble");
            foreach (float y in new[] { 0.05f, 0.57f, 1.09f })
            {
                float z = -1.12f;
                while (z < 1.0f)
                {
                    float t = Rf(0.05f, 0.1f), h = Rf(0.28f, 0.42f);
                    if (Chance(0.12f)) { z += 0.25f; continue; }
                    rep.Box(new Vector3(-0.05f, y + h * 0.5f, z + t * 0.5f), new Vector3(0.5f, h, t), Pick("Libro_1", "Libro_2", "Libro_3", "Libro_4"));
                    z += t + 0.01f;
                }
            }
            rep.Box(new Vector3(0f, 1.82f, -0.6f), new Vector3(0.4f, 0.45f, 0.35f), "Plastico_Negro");   // bocina
            rep.Cyl(new Vector3(-0.19f, 1.82f, -0.6f), 0.22f, 0.02f, "Metal_Oscuro", Quaternion.Euler(0f, 0f, 90f));
            rep.Cyl(new Vector3(0f, 1.72f, 0.6f), 0.3f, 0.28f, "Maceta");
            rep.Ball(new Vector3(0f, 2f, 0.6f), new Vector3(0.5f, 0.45f, 0.5f), "Hojas_Claro");

            // Tapete, mochila, patineta y bote de basura
            Lote piso = Shared("Cuarto_Detalles");
            piso.TexBox(new Vector3(0.4f, 0.006f, -0.6f), new Vector3(3f, 0.012f, 2.1f), "Sarape");
            piso.Ball(new Vector3(1.9f, 0.25f, -3.6f), new Vector3(0.55f, 0.55f, 0.35f), "Toldo_Rojo");
            piso.Box(new Vector3(1.9f, 0.3f, -3.42f), new Vector3(0.3f, 0.2f, 0.06f), "Plastico_Negro");
            piso.Box(new Vector3(-1.5f, 0.09f, -3.7f), new Vector3(0.85f, 0.03f, 0.24f), "Mueble_Claro", Quaternion.Euler(0f, 12f, 0f));
            foreach (float x in new[] { -1.82f, -1.18f })
                foreach (float z in new[] { -3.78f, -3.62f })
                    piso.Cyl(new Vector3(x, 0.04f, z), 0.07f, 0.04f, "Flor_Amarilla", Quaternion.Euler(90f, 0f, 0f));
            piso.Cyl(new Vector3(5.6f, 0.22f, 1.6f), 0.36f, 0.44f, "Plastico_Gris");
            piso.Box(new Vector3(-2.6f, 0.06f, 0.8f), new Vector3(0.32f, 0.12f, 0.16f), "Plastico_Negro"); // tenis
            piso.Box(new Vector3(-2.2f, 0.06f, 0.65f), new Vector3(0.32f, 0.12f, 0.16f), "Plastico_Negro", Quaternion.Euler(0f, 25f, 0f));
        }

        /// <summary>Ventana con cielo de atardecer, cortinas y póster en la pared norte del cuarto (cara en z = 4.5).</summary>
        private static void CuartoPared()
        {
            Lote L = Shared("Cuarto_Pared");
            const float wz = 4.49f;
            L.Box(new Vector3(-4.2f, 1.62f, wz - 0.01f), new Vector3(1.6f, 1.25f, 0.04f), "Marco");
            L.Quad(new Vector3(-4.2f, 1.62f, wz - 0.035f), new Vector2(1.45f, 1.1f), "Cielo_Ventana");
            L.Box(new Vector3(-4.2f, 1.62f, wz - 0.05f), new Vector3(0.05f, 1.1f, 0.03f), "Marco");
            L.Box(new Vector3(-4.2f, 0.98f, wz - 0.1f), new Vector3(1.8f, 0.06f, 0.2f), "Mueble_Claro");
            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k < 4; k++)
                    L.Box(new Vector3(-4.2f + side * (0.85f + k * 0.07f), 1.55f, wz - 0.08f - (k % 2) * 0.03f), new Vector3(0.08f, 1.5f, 0.04f), "Tela_Cortina");
            L.Bar(new Vector3(-5.3f, 2.32f, wz - 0.1f), new Vector3(-3.1f, 2.32f, wz - 0.1f), 0.03f, "Metal_Oscuro");
            light(new Vector3(-4.2f, 1.6f, 3.6f), new Color(1f, 0.6f, 0.45f), 2.6f, 1.2f);

            L.Quad(new Vector3(2.2f, 1.65f, wz - 0.02f), new Vector2(0.9f, 1.2f), "Poster");
            foreach (float x in new[] { 1.78f, 2.62f })
                foreach (float y in new[] { 1.08f, 2.22f })
                    L.Box(new Vector3(x, y, wz - 0.025f), new Vector3(0.08f, 0.08f, 0.01f), "Colchon");

            // Marco de la foto (la foto es el "grafiti" del cuarto y va pegada en z = 4.472, delante del marco)
            L.Box(new Vector3(-1f, 1.55f, 4.49f), new Vector3(1.48f, 1.24f, 0.02f), "Mueble");

            static void light(Vector3 p, Color c, float range, float intensity)
            {
                var go = new GameObject("Luz_Ventana");
                go.transform.position = p;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = range;
                l.intensity = intensity;
                l.color = c;
            }
        }

        /// <summary>Zoclo de madera al pie de un muro del cuarto.</summary>
        private static void Zoclo(Vector3 a, Vector3 b) => Shared("Cuarto_Pared").Bar(a + Vector3.up * 0.06f, b + Vector3.up * 0.06f, 0.1f, "Mueble");

        // =====================================================================
        // Plaza, mirador y ciudad lejana
        // =====================================================================
        /// <summary>Fuente de cantera (collider 4 × 1 × 4 como en el beta).</summary>
        private static void Fuente(float x, float z)
        {
            Lote L = NewLote("Fuente", new Vector3(x, 0f, z));
            var col = L.root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(4f, 1f, 4f);
            for (int k = 0; k < 8; k++)
            {
                Quaternion r = Quaternion.Euler(0f, k * 45f + 22.5f, 0f);
                L.Box(r * new Vector3(0f, 0.32f, -1.85f), new Vector3(1.56f, 0.64f, 0.34f), "Cantera_Muro", r);
                L.Box(r * new Vector3(0f, 0.66f, -1.85f), new Vector3(1.62f, 0.06f, 0.42f), "Concreto_Claro", r);
            }
            L.Cyl(new Vector3(0f, 0.48f, 0f), 3.5f, 0.04f, "Agua");
            L.Cyl(new Vector3(0f, 0.8f, 0f), 0.5f, 1.2f, "Cantera_Muro");
            L.Cyl(new Vector3(0f, 1.42f, 0f), 1.7f, 0.22f, "Cantera_Muro");
            L.Cyl(new Vector3(0f, 1.54f, 0f), 1.45f, 0.03f, "Agua");
            L.Cyl(new Vector3(0f, 1.8f, 0f), 0.3f, 0.5f, "Cantera_Muro");
            L.Ball(new Vector3(0f, 2.15f, 0f), new Vector3(0.36f, 0.36f, 0.36f), "Cantera_Muro");
            var lightGo = new GameObject("Luz_Fuente");
            lightGo.transform.position = new Vector3(x, 1.2f, z);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 4.5f;
            light.intensity = 1.6f;
            light.color = new Color(0.4f, 0.8f, 1f);
        }

        /// <summary>Barandal de piedra del mirador (collider 10 × 0.8 × 2 como en el beta).</summary>
        private static void Mirador(float x, float z, float sx, float sz)
        {
            Lote L = NewLote("Mirador", new Vector3(x, 0f, z));
            var col = L.root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.4f, 0f);
            col.size = new Vector3(sx, 0.8f, sz);
            L.TexBox(new Vector3(0f, 0.12f, 0f), new Vector3(sx, 0.24f, sz), "Cantera_Muro");
            L.Box(new Vector3(0f, 0.27f, -0.45f), new Vector3(sx, 0.08f, 0.35f), "Concreto_Claro");
            for (float k = -sx * 0.5f + 0.25f; k < sx * 0.5f; k += 0.38f)
            {
                L.Cyl(new Vector3(k, 0.55f, -0.45f), 0.16f, 0.5f, "Cantera_Muro");
                L.Ball(new Vector3(k, 0.6f, -0.45f), new Vector3(0.22f, 0.2f, 0.22f), "Cantera_Muro");
            }
            L.Box(new Vector3(0f, 0.86f, -0.45f), new Vector3(sx + 0.1f, 0.12f, 0.4f), "Cantera_Muro");
            foreach (float k in new[] { -sx * 0.5f, 0f, sx * 0.5f })
                L.Box(new Vector3(k, 0.5f, -0.45f), new Vector3(0.4f, 1f, 0.44f), "Cantera_Muro");
            // Borde del cerro: piso que termina en un risco hacia la ciudad.
            L.TexBox(new Vector3(0f, -0.1f, 1.6f), new Vector3(sx + 70f, 0.2f, 2.6f), "Tierra");
            // Risco: el borde superior queda en z ≈ 11.5 (mundo) y la pared baja inclinada hacia la ciudad.
            L.TexBox(new Vector3(0f, -20.5f, 6.9f), new Vector3(sx + 90f, 42f, 1.4f), "Tierra", Quaternion.Euler(-12f, 0f, 0f));
        }

        /// <summary>Ciudad de noche/amanecer al pie del cerro, con el acueducto de arcos (identidad de Querétaro).</summary>
        private static void CiudadLejana(float baseY, float z0, float z1, float x0, float x1)
        {
            Lote suelo = NewLote("Ciudad_Suelo", new Vector3(0f, baseY, 0f));
            suelo.castShadows = false;
            suelo.TexBox(new Vector3((x0 + x1) * 0.5f, -0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 + 160f, 0.1f, z1 - z0 + 60f), "Asfalto");
            for (float z = z0; z < z1; z += 14f)
            {
                suelo.Box(new Vector3((x0 + x1) * 0.5f, 0.02f, z), new Vector3(x1 - x0 + 40f, 0.04f, 0.25f), "Linea_Amarilla");
                for (float x = x0; x < x1; x += 9f)
                    suelo.Box(new Vector3(x, 0.2f, z + 1.5f), new Vector3(0.4f, 0.2f, 0.4f), "Foco_Calido");
            }
            // El acueducto va al fondo y bajo, para que no tape la ciudad desde el mirador.
            float az = z1 - 16f;
            int n = 0;
            for (float z = z0 + 4f; z < z1; z += 14f)
                for (float x = x0; x < x1; x += Rf(7f, 11f))
                {
                    if (Mathf.Abs(z - az) < 6f) continue; // espacio para el acueducto
                    float h = Rf(4f, z > (z0 + z1) * 0.5f ? 15f : 9f);
                    Fondo("Ciudad_" + (n++), x, z + Rf(0f, 4f), Rf(5f, 9f), Rf(5f, 8f), Mathf.Max(3f, Mathf.Round(h / 3f) * 3f), baseY);
                }

            // Acueducto: pilares y arcos de cantera
            Lote ac = NewLote("Acueducto", new Vector3(0f, baseY, az));
            ac.castShadows = false;
            const float span = 7f, pillarH = 9f;
            for (float x = x0 - 10f; x <= x1 + 10f; x += span)
            {
                ac.TexBox(new Vector3(x, pillarH * 0.5f, 0f), new Vector3(1.4f, pillarH, 1.8f), "Cantera_Muro");
                ac.Add(ArcData(span * 0.5f - 0.7f, 0.7f, 0f, 180f, 10, 4),
                    Matrix4x4.TRS(new Vector3(x + span * 0.5f, pillarH, 0f), Quaternion.identity, new Vector3(1f, 1f, 1.2f)), "Cantera_Muro");
            }
            ac.TexBox(new Vector3((x0 + x1) * 0.5f, pillarH + span * 0.5f + 0.4f, 0f), new Vector3(x1 - x0 + 30f, 1.2f, 1.8f), "Cantera_Muro");
            for (float x = x0; x <= x1; x += span * 4f)
            {
                var go = new GameObject("Luz_Acueducto");
                go.transform.position = new Vector3(x, baseY + 3f, az - 3f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 14f;
                l.intensity = 3f;
                l.color = new Color(1f, 0.75f, 0.45f);
            }
        }
    }
}
