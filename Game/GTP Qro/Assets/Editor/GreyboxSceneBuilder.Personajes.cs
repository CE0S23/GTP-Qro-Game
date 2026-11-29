using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GTP.EditorTools
{
    /// <summary>
    /// Personajes estilizados (GDD §4.7 "Vestimenta e identidad visual"): sustituyen a las cápsulas del greybox.
    /// Estilo cómic con vista cenital: proporciones de cabeza grande para que se lean desde arriba, sombreado en
    /// bandas y contorno grueso (shader GTP/Toon) y un color propio por personaje, como en el storyboard:
    /// protagonista azul marino, Orlando verde, novia morado, amigo turquesa, policía claro y asaltante rojo.
    /// Se construyen con primitivas para no depender de modelos externos; brazos y piernas cuelgan de pivotes
    /// que anima <see cref="CharacterLimbs"/>. El modelo mira hacia +Z.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private const string CharacterMatDir = "Assets/Materials/Personajes";
        private const float CharacterOutline = 0.04f;
        private static readonly Dictionary<string, Material> toonMats = new Dictionary<string, Material>();

        private enum Hair { Crop, Long, Short }
        private enum Headwear { None, CapForward, CapBackward, PoliceCap, HoodUp }

        private sealed class Look
        {
            public string id;
            public Color skin, hair, top, topDark, pants, pantsDark, shoes, soles;
            public Color headwear = Color.black, headwearDark = Color.black;
            public Hair hairStyle = Hair.Short;
            public Headwear headwearStyle = Headwear.None;
            public bool headphones, cargoPockets, hoodiePocket = true, hoodDown = true, zipper, police, bandana;
            public float torsoWidth = 0.64f;
        }

        private static Color C(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        /// <summary>Protagonista: french crop, hoodie azul marino, cargo baggy negro, tenis chunky y audífonos de diadema.</summary>
        private static Look Protagonista() => new Look
        {
            id = "Protagonista", skin = C("#b07a55"), hair = C("#2a1a12"), hairStyle = Hair.Crop,
            top = C("#22305a"), topDark = C("#161f3d"), pants = C("#1b1b20"), pantsDark = C("#2c2c33"),
            shoes = C("#26262b"), soles = C("#d9d9de"), headphones = true, cargoPockets = true
        };

        private static Look LookFor(string role)
        {
            switch (role)
            {
                case "Orlando": // verde, gorra roja (storyboard SD, viñeta 3)
                    return new Look
                    {
                        id = "Orlando", skin = C("#9a6a48"), hair = C("#1e1410"), top = C("#2f8a46"), topDark = C("#21653a"),
                        pants = C("#5c6f92"), pantsDark = C("#4a5a78"), shoes = C("#d6d6da"), soles = C("#a9a9b0"),
                        headwearStyle = Headwear.CapForward, headwear = C("#c8322a"), headwearDark = C("#8f221c"),
                        hoodiePocket = false, zipper = true
                    };
                case "Novia": // morado, cabello largo
                    return new Look
                    {
                        id = "Novia", skin = C("#c08a64"), hair = C("#3a2216"), hairStyle = Hair.Long, top = C("#7440ad"),
                        topDark = C("#55307f"), pants = C("#8aa0c6"), pantsDark = C("#7288b0"), shoes = C("#ececef"),
                        soles = C("#bdbdc3"), torsoWidth = 0.58f
                    };
                case "Amigo": // turquesa, gorra hacia atrás
                    return new Look
                    {
                        id = "Amigo", skin = C("#8c5c3c"), hair = C("#1a120d"), top = C("#1c9e9e"), topDark = C("#147373"),
                        pants = C("#85785a"), pantsDark = C("#6c6148"), shoes = C("#303036"), soles = C("#d0d0d5"),
                        headwearStyle = Headwear.CapBackward, headwear = C("#24242c"), headwearDark = C("#16161c"),
                        cargoPockets = true
                    };
                case "Policia": // policía claro: camisa gris azulada, gorra con visera, placa
                    return new Look
                    {
                        id = "Policia", skin = C("#a8744e"), hair = C("#1a120d"), top = C("#c3cde0"), topDark = C("#97a3bb"),
                        pants = C("#1b2340"), pantsDark = C("#141a30"), shoes = C("#121216"), soles = C("#2a2a30"),
                        headwearStyle = Headwear.PoliceCap, headwear = C("#1a2238"), headwearDark = C("#0d0f18"),
                        hoodiePocket = false, hoodDown = false, police = true, torsoWidth = 0.6f
                    };
                case "Asaltante": // rojo, capucha puesta y paliacate
                    return new Look
                    {
                        id = "Asaltante", skin = C("#a06c48"), hair = C("#120c08"), top = C("#b3221d"), topDark = C("#841712"),
                        pants = C("#23272f"), pantsDark = C("#1a1d23"), shoes = C("#2a2a2e"), soles = C("#55555c"),
                        headwearStyle = Headwear.HoodUp, hoodDown = false, bandana = true
                    };
                default:
                    return Protagonista();
            }
        }

        /// <summary>
        /// Construye el modelo bajo el Rig del personaje y agrega <see cref="CharacterLimbs"/> al Visual.
        /// Devuelve la raíz del modelo (sirve de pivote de orientación para el jugador).
        /// </summary>
        private static Transform BuildCharacter(Transform rig, GameObject visual, Look look)
        {
            var model = new GameObject("Modelo").transform;
            model.SetParent(rig, false);
            string id = look.id;

            // Piernas (pantalón baggy) y tenis chunky
            Transform legL = Pivot("Pierna_L", model, new Vector3(-0.16f, -0.22f, 0f));
            Transform legR = Pivot("Pierna_R", model, new Vector3(0.16f, -0.22f, 0f));
            foreach (Transform leg in new[] { legL, legR })
            {
                float side = leg == legL ? -1f : 1f;
                Part(PrimitiveType.Capsule, "Pantalon", leg, new Vector3(0f, -0.36f, 0f), new Vector3(0.3f, 0.38f, 0.3f), id + "_Pantalon", look.pants);
                if (look.cargoPockets)
                    Part(PrimitiveType.Cube, "BolsaCargo", leg, new Vector3(0.14f * side, -0.38f, 0.02f), new Vector3(0.05f, 0.14f, 0.13f), id + "_PantalonOscuro", look.pantsDark, false);
                Part(PrimitiveType.Cube, "Tenis", leg, new Vector3(0f, -0.7f, 0.07f), new Vector3(0.24f, 0.15f, 0.4f), id + "_Tenis", look.shoes);
                Part(PrimitiveType.Cube, "Suela", leg, new Vector3(0f, -0.775f, 0.07f), new Vector3(0.26f, 0.05f, 0.42f), id + "_Suela", look.soles, false);
            }

            // Torso (hoodie holgada / camisa)
            Part(PrimitiveType.Capsule, "Torso", model, new Vector3(0f, 0.18f, 0f), new Vector3(look.torsoWidth, 0.42f, 0.5f), id + "_Ropa", look.top);
            Part(PrimitiveType.Cylinder, "Resorte", model, new Vector3(0f, -0.15f, 0f), new Vector3(look.torsoWidth - 0.02f, 0.05f, 0.48f), id + "_RopaOscura", look.topDark, false);
            if (look.hoodiePocket)
                Part(PrimitiveType.Cube, "BolsaCanguro", model, new Vector3(0f, 0.02f, 0.235f), new Vector3(0.36f, 0.15f, 0.04f), id + "_RopaOscura", look.topDark, false);
            if (look.zipper)
                Part(PrimitiveType.Cube, "Cierre", model, new Vector3(0f, 0.2f, 0.245f), new Vector3(0.03f, 0.62f, 0.02f), id + "_RopaOscura", look.topDark, false);
            if (look.hoodDown)
                Part(PrimitiveType.Sphere, "Gorro", model, new Vector3(0f, 0.6f, -0.2f), new Vector3(0.42f, 0.26f, 0.26f), id + "_RopaOscura", look.topDark);
            if (look.police)
            {
                Part(PrimitiveType.Cylinder, "Cinturon", model, new Vector3(0f, -0.18f, 0f), new Vector3(0.64f, 0.06f, 0.52f), "Comun_Negro", C("#111114"), false);
                Part(PrimitiveType.Cube, "Placa", model, new Vector3(-0.15f, 0.38f, 0.245f), new Vector3(0.08f, 0.1f, 0.03f), "Comun_Dorado", C("#e0b53a"), false);
                Part(PrimitiveType.Cube, "Radio", model, new Vector3(0.2f, 0.5f, 0.16f), new Vector3(0.08f, 0.12f, 0.06f), "Comun_Negro", C("#111114"), false);
            }

            // Brazos
            Transform armL = Pivot("Brazo_L", model, new Vector3(-(look.torsoWidth * 0.5f + 0.04f), 0.46f, 0f));
            Transform armR = Pivot("Brazo_R", model, new Vector3(look.torsoWidth * 0.5f + 0.04f, 0.46f, 0f));
            foreach (Transform arm in new[] { armL, armR })
            {
                float side = arm == armL ? -1f : 1f;
                GameObject sleeve = Part(PrimitiveType.Capsule, "Manga", arm, new Vector3(0.02f * side, -0.24f, 0f), new Vector3(0.2f, 0.26f, 0.2f), id + "_Ropa", look.top);
                sleeve.transform.localRotation = Quaternion.Euler(0f, 0f, 8f * side);
                Part(PrimitiveType.Sphere, "Mano", arm, new Vector3(0.05f * side, -0.5f, 0f), new Vector3(0.14f, 0.14f, 0.14f), id + "_Piel", look.skin);
            }

            // Cuello, cabeza y cara
            Part(PrimitiveType.Cylinder, "Cuello", model, new Vector3(0f, 0.66f, 0f), new Vector3(0.18f, 0.06f, 0.18f), id + "_Piel", look.skin, false);
            Part(PrimitiveType.Sphere, "Cabeza", model, new Vector3(0f, 0.96f, 0.02f), new Vector3(0.5f, 0.5f, 0.48f), id + "_Piel", look.skin);
            foreach (float side in new[] { -1f, 1f })
                Part(PrimitiveType.Cube, "Ojo", model, new Vector3(0.1f * side, 0.97f, 0.235f), new Vector3(0.06f, 0.08f, 0.03f), "Comun_Ojos", C("#141018"), false);

            BuildHair(model, look);
            BuildHeadwear(model, look);

            if (look.headphones) // audífonos de diadema alrededor del cuello: siempre visibles en la silueta
            {
                // Grupo "Audifonos": en el cuarto empieza oculto y aparece al tomarlos de la cama.
                var group = new GameObject("Audifonos").transform;
                group.SetParent(model, false);
                var band = new GameObject("Audifonos_Diadema");
                band.transform.SetParent(group, false);
                band.transform.localPosition = new Vector3(0f, 0.665f, 0f);
                band.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // arco acostado que rodea el cuello por el frente
                band.AddComponent<MeshFilter>().sharedMesh = HeadbandMesh();
                var bandRenderer = band.AddComponent<MeshRenderer>();
                bandRenderer.sharedMaterial = Toon("Comun_Diadema_SinContorno", C("#141418"), 0f);
                bandRenderer.shadowCastingMode = ShadowCastingMode.Off;
                foreach (float side in new[] { -1f, 1f })
                {
                    GameObject cup = Part(PrimitiveType.Cylinder, "Audifonos_Copa", group, new Vector3(0.255f * side, 0.69f, 0f), new Vector3(0.2f, 0.05f, 0.2f), "Comun_Audifonos", C("#34343c"));
                    cup.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    GameObject ring = Part(PrimitiveType.Cylinder, "Audifonos_Aro", group, new Vector3(0.305f * side, 0.69f, 0f), new Vector3(0.16f, 0.012f, 0.16f), "Comun_Audifonos_Acento", C("#e0303c"), false);
                    ring.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }

            if (look.bandana)
                Part(PrimitiveType.Cube, "Paliacate", model, new Vector3(0f, 0.88f, 0.21f), new Vector3(0.38f, 0.14f, 0.1f), "Comun_Paliacate", C("#1a1a1e"));

            visual.AddComponent<CharacterLimbs>().Configure(legL, legR, armL, armR);
            return model;
        }

        private static void BuildHair(Transform model, Look look)
        {
            if (look.headwearStyle == Headwear.HoodUp || look.headwearStyle == Headwear.PoliceCap) return;
            string mat = look.id + "_Cabello";
            switch (look.hairStyle)
            {
                case Hair.Crop: // french crop: corona corta y fleco recto
                    Part(PrimitiveType.Sphere, "Cabello", model, new Vector3(0f, 1.06f, -0.02f), new Vector3(0.53f, 0.34f, 0.52f), mat, look.hair);
                    Part(PrimitiveType.Cube, "Fleco", model, new Vector3(0f, 1.1f, 0.2f), new Vector3(0.42f, 0.07f, 0.1f), mat, look.hair, false);
                    break;
                case Hair.Long:
                    Part(PrimitiveType.Sphere, "Cabello", model, new Vector3(0f, 1.05f, -0.02f), new Vector3(0.55f, 0.38f, 0.54f), mat, look.hair);
                    Part(PrimitiveType.Capsule, "Melena", model, new Vector3(0f, 0.74f, -0.17f), new Vector3(0.48f, 0.3f, 0.2f), mat, look.hair);
                    break;
                default:
                    if (look.headwearStyle == Headwear.None)
                        Part(PrimitiveType.Sphere, "Cabello", model, new Vector3(0f, 1.05f, -0.02f), new Vector3(0.52f, 0.32f, 0.51f), mat, look.hair);
                    break;
            }
        }

        private static void BuildHeadwear(Transform model, Look look)
        {
            string mat = look.id + "_Gorra", dark = look.id + "_GorraOscura";
            switch (look.headwearStyle)
            {
                case Headwear.CapForward:
                case Headwear.CapBackward:
                    float z = look.headwearStyle == Headwear.CapForward ? 0.27f : -0.27f;
                    Part(PrimitiveType.Sphere, "Gorra", model, new Vector3(0f, 1.07f, 0f), new Vector3(0.54f, 0.32f, 0.53f), mat, look.headwear);
                    Part(PrimitiveType.Cube, "Visera", model, new Vector3(0f, 1.03f, z), new Vector3(0.34f, 0.04f, 0.24f), dark, look.headwearDark);
                    break;
                case Headwear.PoliceCap:
                    Part(PrimitiveType.Sphere, "Cabello", model, new Vector3(0f, 1.03f, -0.03f), new Vector3(0.51f, 0.26f, 0.5f), look.id + "_Cabello", look.hair, false);
                    Part(PrimitiveType.Cylinder, "Gorra", model, new Vector3(0f, 1.15f, 0f), new Vector3(0.54f, 0.07f, 0.54f), mat, look.headwear);
                    Part(PrimitiveType.Cylinder, "Banda", model, new Vector3(0f, 1.07f, 0f), new Vector3(0.5f, 0.05f, 0.5f), dark, look.headwearDark, false);
                    Part(PrimitiveType.Cube, "Visera", model, new Vector3(0f, 1.04f, 0.27f), new Vector3(0.34f, 0.03f, 0.2f), dark, look.headwearDark);
                    Part(PrimitiveType.Cube, "Insignia", model, new Vector3(0f, 1.15f, 0.27f), new Vector3(0.08f, 0.06f, 0.02f), "Comun_Dorado", C("#e0b53a"), false);
                    break;
                case Headwear.HoodUp: // capucha puesta: tapa cabello y orejas, deja ver los ojos
                    Part(PrimitiveType.Sphere, "Capucha", model, new Vector3(0f, 1.0f, -0.09f), new Vector3(0.6f, 0.58f, 0.58f), look.id + "_Ropa", look.top);
                    break;
            }
        }

        private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            return pivot;
        }

        private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale,
                                       string material, Color color, bool outline = true)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>()); // las piezas no deben tapar rayos de visión ni chocar
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            var renderer = g.GetComponent<Renderer>();
            renderer.sharedMaterial = Toon(material + (outline ? "" : "_SinContorno"), color, outline ? CharacterOutline : 0f);
            renderer.shadowCastingMode = outline ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return g;
        }

        /// <summary>Material GTP/Toon en Assets/Materials/Personajes (se reutiliza entre escenas).</summary>
        private static Material Toon(string name, Color color, float outlineWidth)
        {
            if (toonMats.TryGetValue(name, out Material cached) && cached != null) return cached;
            EnsureFolder(CharacterMatDir);
            Material m = LoadOrCreate(name, "GTP/Toon", CharacterMatDir);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_OutlineWidth", outlineWidth);
            // De noche (Barrio, Ruta del Mal) los colores oscuros se perdían: piso de brillo y borde de luz más altos.
            m.SetFloat("_MinBrightness", 0.5f);
            m.SetFloat("_RimStrength", 0.28f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            toonMats[name] = m;
            return m;
        }
    }
}
