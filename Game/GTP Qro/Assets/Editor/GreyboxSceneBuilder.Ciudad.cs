using UnityEngine;
using UnityEngine.Rendering;

namespace GTP.EditorTools
{
    /// <summary>
    /// Piezas de ciudad para las escenas (mejoras de diseño): calles con banqueta, guarnición, líneas, cruces,
    /// topes y coladeras; edificios de barrio con fachada (zoclo, ventanas con protección, cortinas metálicas,
    /// letreros pintados, toldos, tinacos, tanques de gas, tendederos...); autos (sedán, vocho, camioneta,
    /// patrulla), contenedores, postes, rejas, mallas, árboles y bancas.
    /// Todo lo que es solo decoración no tiene collider (no cambia el NavMesh ni el sigilo). Lo que ya era
    /// obstáculo en el beta conserva su nombre, posición y tamaño de collider.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private enum Tipo { Casa, Tienda, Bodega, Departamentos, Colonial, Ruina }

        private sealed class Spec
        {
            public string name;
            public float a0, a1;          // tramo de fachada en el mundo (X si mira al norte/sur, Z si mira al este/oeste)
            public float face;            // plano de la fachada (Z o X)
            public float yaw;             // 0: fachada hacia -Z (sur) · 180: hacia +Z · -90: hacia +X · 90: hacia -X
            public float depth = 9f;
            public int floors = 2;
            public float floorH = 3f;
            public string color;          // clave de Facades (Estuco_X) o null = al azar
            public string wall;           // material de muro completo (Block, Ladrillo...)
            public Tipo tipo = Tipo.Casa;
            public string sign;           // letrero_x (tiendas)
            public bool open;             // tienda abierta, con luz
            public float blank0, blank1;  // tramo (en el mundo) de muro liso en planta baja, para un grafiti
            public bool solid = true;
            public string roof;
            public string neon;           // "farmacia"
            public bool roofProps = true;
        }

        // =====================================================================
        // Sólidos y suelos
        // =====================================================================
        /// <summary>Obstáculo con collider (mismo tamaño que la caja del beta) y muro texturizado.</summary>
        private static GameObject Solido(string name, float cx, float cz, float sx, float sz, float height, string mat, float visualHeight = -1f)
        {
            float vh = visualHeight > 0f ? visualHeight : height;
            Lote L = NewLote(name, new Vector3(cx, 0f, cz));
            var col = L.root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.size = new Vector3(sx, height, sz);
            L.TexBox(new Vector3(0f, vh * 0.5f, 0f), new Vector3(sx, vh, sz), mat, uvOffset: new Vector2(cx, 0f));
            return L.root.gameObject;
        }

        /// <summary>Losa de piso solo visual (sin collider) con la parte de arriba en <paramref name="top"/>.</summary>
        private static void Losa(float x0, float x1, float z0, float z1, string mat, float top, float thickness = 0.1f)
        {
            if (x1 - x0 < 0.01f || z1 - z0 < 0.01f) return;
            Shared("Suelo_Detalle").TexBox(new Vector3((x0 + x1) * 0.5f, top - thickness * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0, thickness, z1 - z0), mat, uvOffset: new Vector2(x0 * 0f, 0f));
        }

        // =====================================================================
        // Calles
        // =====================================================================
        private const float SidewalkTop = 0.08f;
        private const float RoadTop = 0.015f;

        /// <summary>
        /// Calle a lo largo de X centrada en <paramref name="zc"/>: asfalto, guarniciones, banquetas hasta
        /// <paramref name="northEdge"/> y <paramref name="southEdge"/> (z absolutas) y línea central discontinua.
        /// Los huecos (pares x0,x1) dejan paso a calles transversales.
        /// </summary>
        private static void Calle(float x0, float x1, float roadHalf, float northEdge, float southEdge,
                                  float[] northGaps = null, float[] southGaps = null, bool centerLine = true, float zc = 0f)
        {
            Lote S = Shared("Suelo_Calle");
            S.TexBox(new Vector3((x0 + x1) * 0.5f, RoadTop - 0.05f, zc), new Vector3(x1 - x0, 0.1f, roadHalf * 2f), "Asfalto");
            foreach (var (a, b) in Segments(x0, x1, northGaps))
            {
                Losa(a, b, zc + roadHalf, northEdge, "Banqueta", SidewalkTop);
                Curb(a, b, zc + roadHalf + 0.08f, true);
            }
            foreach (var (a, b) in Segments(x0, x1, southGaps))
            {
                Losa(a, b, southEdge, zc - roadHalf, "Banqueta", SidewalkTop);
                Curb(a, b, zc - roadHalf - 0.08f, true);
            }
            if (centerLine)
                for (float x = x0 + 1f; x + 2.4f < x1; x += 5f)
                    S.Box(new Vector3(x + 1.2f, RoadTop + 0.002f, zc), new Vector3(2.4f, 0.004f, 0.13f), "Linea_Amarilla");
        }

        private static System.Collections.Generic.List<(float, float)> Segments(float x0, float x1, float[] gaps)
        {
            var list = new System.Collections.Generic.List<(float, float)>();
            float start = x0;
            if (gaps != null)
                for (int i = 0; i + 1 < gaps.Length; i += 2)
                {
                    list.Add((start, gaps[i]));
                    start = gaps[i + 1];
                }
            list.Add((start, x1));
            return list;
        }

        /// <summary>Guarnición a lo largo de X; pintada de amarillo en los extremos (esquinas).</summary>
        private static void Curb(float x0, float x1, float z, bool paintEnds)
        {
            Lote S = Shared("Suelo_Calle");
            float len = x1 - x0;
            if (len <= 0.05f) return;
            S.Box(new Vector3((x0 + x1) * 0.5f, 0.055f, z), new Vector3(len, 0.11f, 0.16f), "Guarnicion");
            if (paintEnds && len > 5f)
            {
                S.Box(new Vector3(x0 + 1.2f, 0.056f, z), new Vector3(2.4f, 0.113f, 0.165f), "Guarnicion_Amarilla");
                S.Box(new Vector3(x1 - 1.2f, 0.056f, z), new Vector3(2.4f, 0.113f, 0.165f), "Guarnicion_Amarilla");
            }
        }

        /// <summary>Calle transversal a lo largo de Z (de z0 a z1) con guarniciones y banquetas a los lados.</summary>
        private static void CalleTransversal(float cx, float halfWidth, float z0, float z1, float sidewalk = 2.2f)
        {
            Lote S = Shared("Suelo_Calle");
            float zc = (z0 + z1) * 0.5f, len = Mathf.Abs(z1 - z0);
            S.TexBox(new Vector3(cx, RoadTop - 0.05f, zc), new Vector3(halfWidth * 2f, 0.1f, len), "Asfalto", uvOffset: new Vector2(3f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                float xc = cx + side * (halfWidth + 0.08f);
                S.Box(new Vector3(xc, 0.055f, zc), new Vector3(0.16f, 0.11f, len), "Guarnicion");
                float sx = cx + side * (halfWidth + sidewalk * 0.5f);
                Shared("Suelo_Detalle").TexBox(new Vector3(sx, SidewalkTop - 0.05f, zc), new Vector3(sidewalk, 0.1f, len), "Banqueta");
            }
            for (float z = Mathf.Min(z0, z1) + 1f; z + 2.4f < Mathf.Max(z0, z1); z += 5f)
                S.Box(new Vector3(cx, RoadTop + 0.002f, z + 1.2f), new Vector3(0.13f, 0.004f, 2.4f), "Linea_Amarilla");
        }

        /// <summary>Paso de cebra. <paramref name="acrossZ"/>: las franjas cruzan una calle que corre a lo largo de X.</summary>
        private static void PasoCebra(float cx, float cz, float length, bool acrossZ)
        {
            Lote S = Shared("Suelo_Calle");
            for (float k = -length * 0.5f + 0.5f; k <= length * 0.5f - 0.3f; k += 1.1f)
            {
                if (acrossZ) S.Box(new Vector3(cx, RoadTop + 0.003f, cz + k), new Vector3(2.6f, 0.006f, 0.55f), "Linea_Blanca");
                else S.Box(new Vector3(cx + k, RoadTop + 0.003f, cz), new Vector3(0.55f, 0.006f, 2.6f), "Linea_Blanca");
            }
        }

        /// <summary>Tope (reductor de velocidad) a rayas amarillas y negras que cruza la calle.</summary>
        private static void Tope(float x, float z0, float z1)
        {
            Lote S = Shared("Suelo_Calle");
            int k = 0;
            for (float z = z0; z < z1 - 0.1f; z += 0.7f, k++)
                S.Box(new Vector3(x, RoadTop + 0.03f, z + 0.35f), new Vector3(0.55f, 0.06f, 0.7f), k % 2 == 0 ? "Tope_Amarillo" : "Tope_Negro");
        }

        private static void Coladera(float x, float z) =>
            Shared("Suelo_Calle").Cyl(new Vector3(x, RoadTop + 0.01f, z), 0.85f, 0.02f, "Coladera");

        private static void Rejilla(float x, float z) =>
            Shared("Suelo_Calle").Box(new Vector3(x, RoadTop + 0.008f, z), new Vector3(1f, 0.016f, 0.4f), "Coladera");

        private static void Charco(float x, float z, float sx, float sz) =>
            Shared("Suelo_Calle").Ball(new Vector3(x, RoadTop + 0.012f, z), new Vector3(sx, 0.004f, sz), "Charco");

        private static void Mancha(float x, float z, float s) =>
            Shared("Suelo_Calle").Ball(new Vector3(x, RoadTop + 0.008f, z), new Vector3(s, 0.003f, s * 0.7f), "Mancha");

        // =====================================================================
        // Edificios
        // =====================================================================
        private static Transform Edificio(Spec s)
        {
            float w = s.a1 - s.a0, c = (s.a0 + s.a1) * 0.5f;
            bool alongX = Mathf.Abs(Mathf.DeltaAngle(s.yaw, 0f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(s.yaw, 180f)) < 1f;
            Vector3 pos = alongX ? new Vector3(c, 0f, s.face) : new Vector3(s.face, 0f, c);
            Lote L = NewLote(s.name, pos, s.yaw);
            float flip = Mathf.Abs(Mathf.DeltaAngle(s.yaw, 180f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(s.yaw, 90f)) < 1f ? -1f : 1f;
            float lb0 = (s.blank0 - c) * flip, lb1 = (s.blank1 - c) * flip;
            if (lb0 > lb1) (lb0, lb1) = (lb1, lb0);
            bool hasBlank = s.blank1 > s.blank0;

            float H = s.floors * s.floorH;
            string wall = s.wall ?? "Estuco_" + (s.color ?? Pick(Facades));
            if (s.solid)
            {
                var col = L.root.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, (H + 0.5f) * 0.5f, s.depth * 0.5f);
                col.size = new Vector3(w, H + 0.5f, s.depth);
            }

            L.TexBox(new Vector3(0f, H * 0.5f, s.depth * 0.5f), new Vector3(w, H, s.depth), wall, uvOffset: new Vector2(Rf(0f, 2f), 0f));
            string zoclo = s.tipo == Tipo.Bodega ? "Zoclo_Gris" : Pick("Zoclo_Rojo", "Zoclo_Gris", "Zoclo_Verde", "Zoclo_Rojo");
            L.Box(new Vector3(0f, 0.35f, -0.015f), new Vector3(w + 0.01f, 0.7f, 0.03f), zoclo);
            for (int f = 1; f < s.floors; f++)
                L.Box(new Vector3(0f, f * s.floorH, -0.07f), new Vector3(w + 0.06f, 0.16f, 0.14f), "Concreto_Claro");
            Pretil(L, w, s.depth, H, wall, s.tipo == Tipo.Colonial);
            L.TexBox(new Vector3(0f, H + 0.02f, s.depth * 0.5f), new Vector3(w - 0.36f, 0.04f, s.depth - 0.36f),
                s.roof ?? Pick("Azotea_Roja", "Azotea_Gris", "Azotea_Roja", "Azotea_Blanca"));

            int nb = Mathf.Max(1, Mathf.RoundToInt(w / 3f));
            float bw = w / nb;
            bool BayBlank(float x) => hasBlank && x + bw * 0.5f > lb0 - 0.2f && x - bw * 0.5f < lb1 + 0.2f;

            PlantaBaja(L, s, w, nb, bw, BayBlank);

            for (int f = 1; f < s.floors; f++)
            {
                float y = f * s.floorH + 1.5f;
                for (int i = 0; i < nb; i++)
                {
                    float x = -w * 0.5f + bw * (i + 0.5f);
                    if (s.tipo == Tipo.Departamentos && i % 2 == 1)
                        Balcon(L, x, f * s.floorH, Mathf.Min(bw * 0.8f, 2.6f));
                    else if (s.tipo == Tipo.Colonial)
                        Ventana(L, x, y + 0.1f, Mathf.Min(1.1f, bw * 0.45f), 2.0f, GlassPick(), false, "Cantera_Muro", true);
                    else
                        Ventana(L, x, y, Mathf.Min(1.5f, bw * 0.55f), 1.3f, s.tipo == Tipo.Ruina ? "Ventana_Oscura" : GlassPick(),
                            Chance(0.45f), "Marco");
                    if (s.tipo != Tipo.Colonial && s.tipo != Tipo.Ruina && Chance(0.18f))
                        L.Box(new Vector3(x + 0.95f, y - 0.75f, -0.2f), new Vector3(0.7f, 0.45f, 0.38f), "Marco"); // minisplit
                }
            }

            L.Cyl(new Vector3(w * 0.5f - 0.22f, H * 0.5f, -0.08f), 0.1f, H, "PVC");
            if (s.roofProps) RoofProps(L, w, s.depth, H, wall);
            if (s.neon == "farmacia") NeonCruz(L, w);
            return L.root;
        }

        private static string GlassPick()
        {
            double r = rnd.NextDouble();
            return r < 0.38 ? "Ventana_Luz" : r < 0.46 ? "Ventana_TV" : "Ventana_Oscura";
        }

        private static void Pretil(Lote L, float w, float depth, float H, string wall, bool heavy)
        {
            float h = heavy ? 0.7f : 0.5f;
            L.Box(new Vector3(0f, H + h * 0.5f, 0.1f), new Vector3(w, h, 0.2f), wall);
            L.Box(new Vector3(0f, H + h + 0.03f, 0.1f), new Vector3(w + 0.08f, 0.06f, heavy ? 0.4f : 0.28f), heavy ? "Cantera_Muro" : "Concreto_Claro");
            L.Box(new Vector3(-w * 0.5f + 0.1f, H + h * 0.5f, depth * 0.5f), new Vector3(0.2f, h, depth), wall);
            L.Box(new Vector3(w * 0.5f - 0.1f, H + h * 0.5f, depth * 0.5f), new Vector3(0.2f, h, depth), wall);
            L.Box(new Vector3(0f, H + h * 0.5f, depth - 0.1f), new Vector3(w, h, 0.2f), wall);
            if (heavy) L.Box(new Vector3(0f, H - 0.2f, -0.12f), new Vector3(w + 0.1f, 0.3f, 0.24f), "Cantera_Muro");
        }

        private static void PlantaBaja(Lote L, Spec s, float w, int nb, float bw, System.Func<float, bool> blank)
        {
            var bays = new System.Collections.Generic.List<float>();
            for (int i = 0; i < nb; i++)
            {
                float x = -w * 0.5f + bw * (i + 0.5f);
                if (!blank(x)) bays.Add(x);
            }
            if (bays.Count == 0) return;

            switch (s.tipo)
            {
                case Tipo.Tienda:
                {
                    float shopW = Mathf.Min(w - 1.2f, Mathf.Max(2.6f, bw * (bays.Count > 2 ? 2f : 1f) - 0.6f), 6f);
                    float x = bays.Count > 2 ? (bays[0] + bays[1]) * 0.5f : bays[0];
                    if (s.open) VitrinaAbierta(L, x, shopW, 2.25f);
                    else Cortina(L, x, shopW, 2.4f, Pick("Lamina", "Lamina_Verde", "Lamina_Azul", "Lamina_Roja"));
                    if (s.sign != null) Letrero(L, x, 2.86f, Mathf.Min(Mathf.Max(shopW, 3.6f), w - 0.4f), "Letrero_" + s.sign);
                    if (s.open && Chance(0.6f)) Toldo(L, x, shopW + 0.4f, 2.32f);
                    for (int i = 0; i < bays.Count; i++)
                    {
                        float bx = bays[i];
                        if (Mathf.Abs(bx - x) < shopW * 0.5f + 0.9f) continue;
                        if (i == bays.Count - 1) Puerta(L, bx, 1f, 2.15f, Pick("Puerta_Metal", "Puerta_Madera"));
                        else Ventana(L, bx, 1.55f, Mathf.Min(1.3f, bw * 0.5f), 1.1f, GlassPick(), true, "Marco");
                    }
                    break;
                }
                case Tipo.Bodega:
                {
                    float x = bays[bays.Count - 1];
                    float doorW = Mathf.Min(4f, bw * 0.9f);
                    Cortina(L, x, doorW, Mathf.Min(3.4f, s.floorH - 0.6f), "Lamina");
                    if (s.sign != null) Letrero(L, x, Mathf.Min(3.4f, s.floorH - 0.6f) + 0.55f, 2.2f, "Letrero_" + s.sign, 2f);
                    for (int i = 0; i < bays.Count - 1; i++)
                    {
                        if (i == 0) Puerta(L, bays[i], 1f, 2.15f, "Puerta_Metal");
                        if (s.floorH > 3.6f)
                            Ventana(L, bays[i], s.floorH - 0.9f, Mathf.Min(1.6f, bw * 0.5f), 0.6f, "Ventana_Oscura", true, "Marco");
                    }
                    break;
                }
                case Tipo.Ruina:
                {
                    for (int i = 0; i < bays.Count; i++)
                        Ventana(L, bays[i], 1.55f, Mathf.Min(1.2f, bw * 0.5f), 1.1f, "Ventana_Oscura", true, "Marco", tablas: true);
                    break;
                }
                case Tipo.Colonial:
                {
                    for (int i = 0; i < bays.Count; i++)
                    {
                        if (i == bays.Count / 2) Puerta(L, bays[i], 1.5f, 2.7f, "Puerta_Madera", "Cantera_Muro");
                        else Ventana(L, bays[i], 1.7f, Mathf.Min(1.1f, bw * 0.45f), 1.9f, GlassPick(), true, "Cantera_Muro", true);
                    }
                    break;
                }
                default: // Casa y Departamentos
                {
                    int door = s.tipo == Tipo.Departamentos ? bays.Count / 2 : Ri(0, bays.Count);
                    int garage = w >= 8f && bays.Count >= 3 && Chance(0.45f) ? (door + 1) % bays.Count : -1;
                    for (int i = 0; i < bays.Count; i++)
                    {
                        if (i == door) Puerta(L, bays[i], s.tipo == Tipo.Departamentos ? 1.3f : 1f, 2.15f,
                            s.tipo == Tipo.Departamentos ? "Puerta_Metal" : Pick("Puerta_Madera", "Puerta_Metal", "Puerta_Roja"));
                        else if (i == garage) Cortina(L, bays[i], Mathf.Min(2.6f, bw * 0.9f), 2.3f, Pick("Lamina", "Lamina_Verde", "Puerta_Metal"));
                        else Ventana(L, bays[i], 1.55f, Mathf.Min(1.4f, bw * 0.55f), 1.15f, GlassPick(), true, "Marco");
                    }
                    if (Chance(0.6f)) // medidor de luz junto a la puerta
                        L.Box(new Vector3(bays[door] + 0.85f, 1.6f, -0.08f), new Vector3(0.3f, 0.4f, 0.14f), "Medidor");
                    break;
                }
            }
        }

        private static void Ventana(Lote L, float x, float y, float ww, float wh, string glass, bool bars, string frame,
                                    bool tall = false, bool tablas = false)
        {
            float border = tall ? 0.22f : 0.14f;
            L.Box(new Vector3(x, y, -0.03f), new Vector3(ww + border, wh + border, 0.06f), frame);
            L.Quad(new Vector3(x, y, -0.065f), new Vector2(ww, wh), glass);
            L.Box(new Vector3(x, y - wh * 0.5f - 0.1f, -0.09f), new Vector3(ww + 0.26f, 0.07f, 0.18f), tall ? "Cantera_Muro" : "Concreto_Claro");
            if (tall) L.Box(new Vector3(x, y + wh * 0.5f + 0.16f, -0.08f), new Vector3(ww + 0.36f, 0.14f, 0.16f), "Cantera_Muro");
            if (bars)
            {
                int n = Mathf.Max(3, Mathf.RoundToInt(ww / 0.17f));
                for (int k = 0; k < n; k++)
                    L.Box(new Vector3(x - ww * 0.5f + (k + 0.5f) * ww / n, y, -0.12f), new Vector3(0.025f, wh + 0.08f, 0.025f), "Herreria");
                L.Box(new Vector3(x, y + wh * 0.32f, -0.12f), new Vector3(ww + 0.06f, 0.03f, 0.03f), "Herreria");
                L.Box(new Vector3(x, y - wh * 0.32f, -0.12f), new Vector3(ww + 0.06f, 0.03f, 0.03f), "Herreria");
            }
            if (tablas)
            {
                L.Box(new Vector3(x, y + 0.15f, -0.14f), new Vector3(ww + 0.3f, 0.16f, 0.03f), "Tarima", Quaternion.Euler(0f, 0f, 14f));
                L.Box(new Vector3(x, y - 0.2f, -0.15f), new Vector3(ww + 0.3f, 0.16f, 0.03f), "Tarima", Quaternion.Euler(0f, 0f, -11f));
            }
        }

        private static void Puerta(Lote L, float x, float w, float h, string mat, string frame = "Marco")
        {
            L.Box(new Vector3(x, h * 0.5f + 0.04f, -0.025f), new Vector3(w + 0.18f, h + 0.1f, 0.05f), frame);
            L.Box(new Vector3(x, h * 0.5f, -0.06f), new Vector3(w, h, 0.04f), mat);
            L.Box(new Vector3(x, h * 0.72f, -0.083f), new Vector3(w * 0.7f, h * 0.3f, 0.01f), "Herreria");
            L.Box(new Vector3(x + w * 0.36f, h * 0.48f, -0.1f), new Vector3(0.05f, 0.14f, 0.05f), "Metal_Brillante");
            L.Box(new Vector3(x, 0.05f, -0.3f), new Vector3(w + 0.5f, 0.1f, 0.6f), "Concreto");
            L.Box(new Vector3(x + w * 0.5f + 0.35f, h + 0.3f, -0.1f), new Vector3(0.16f, 0.22f, 0.14f), "Foco_Calido");
        }

        private static void Cortina(Lote L, float x, float w, float h, string mat)
        {
            L.TexBox(new Vector3(x, h * 0.5f, -0.05f), new Vector3(w, h, 0.06f), mat);
            L.Box(new Vector3(x, h + 0.16f, -0.13f), new Vector3(w + 0.12f, 0.32f, 0.26f), "Metal_Oscuro");
            L.Box(new Vector3(x, 0.07f, -0.09f), new Vector3(w, 0.1f, 0.07f), "Metal_Oscuro");
            L.Box(new Vector3(x + w * 0.3f, 0.28f, -0.11f), new Vector3(0.09f, 0.12f, 0.05f), "Metal_Brillante");
        }

        private static void VitrinaAbierta(Lote L, float x, float w, float h)
        {
            L.Box(new Vector3(x, h * 0.5f, -0.02f), new Vector3(w + 0.2f, h + 0.12f, 0.04f), "Metal_Oscuro");
            L.Quad(new Vector3(x, h * 0.5f, -0.045f), new Vector2(w, h), "Tienda_Interior");
            L.Box(new Vector3(x, h + 0.16f, -0.13f), new Vector3(w + 0.12f, 0.32f, 0.26f), "Metal_Oscuro"); // cortina enrollada
            // Luz de la tienda sobre la banqueta.
            var lightGo = new GameObject("Luz_Tienda");
            lightGo.transform.SetParent(L.root, false);
            lightGo.transform.localPosition = new Vector3(x, 2.1f, -1.3f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 6.5f;
            light.intensity = 2.6f;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.shadows = LightShadows.None;
        }

        private static void Letrero(Lote L, float x, float y, float w, string mat, float aspect = 4f)
        {
            float h = w / aspect;
            L.Box(new Vector3(x, y, -0.1f), new Vector3(w + 0.12f, h + 0.12f, 0.1f), "Metal_Oscuro");
            L.Quad(new Vector3(x, y, -0.155f), new Vector2(w, h), mat);
        }

        private static void Toldo(Lote L, float x, float w, float y)
        {
            string mat = Pick("Toldo_Rojo", "Toldo_Verde", "Toldo_Azul", "Toldo_Amarillo");
            L.Box(new Vector3(x, y - 0.18f, -0.55f), new Vector3(w, 0.05f, 1.15f), mat, Quaternion.Euler(-18f, 0f, 0f));
            L.Box(new Vector3(x, y - 0.42f, -1.08f), new Vector3(w, 0.22f, 0.03f), mat);
        }

        private static void Balcon(Lote L, float x, float floorY, float w)
        {
            L.Box(new Vector3(x, floorY + 0.06f, -0.45f), new Vector3(w, 0.12f, 0.9f), "Concreto_Claro");
            Ventana(L, x, floorY + 1.15f, w * 0.55f, 2.0f, GlassPick(), false, "Marco");
            L.Box(new Vector3(x, floorY + 1.05f, -0.88f), new Vector3(w, 0.05f, 0.05f), "Herreria");
            for (float k = -w * 0.5f; k <= w * 0.5f + 0.01f; k += 0.16f)
                L.Box(new Vector3(x + k, floorY + 0.58f, -0.88f), new Vector3(0.025f, 0.92f, 0.025f), "Herreria");
            if (Chance(0.6f))
            {
                L.Cyl(new Vector3(x - w * 0.3f, floorY + 0.32f, -0.6f), 0.36f, 0.36f, "Maceta");
                L.Ball(new Vector3(x - w * 0.3f, floorY + 0.68f, -0.6f), new Vector3(0.6f, 0.55f, 0.6f), Pick("Arbusto", "Hojas_Claro"));
            }
        }

        private static void NeonCruz(Lote L, float w)
        {
            float x = w * 0.5f - 0.7f;
            L.Box(new Vector3(x, 3.6f, -0.45f), new Vector3(0.08f, 0.08f, 0.8f), "Metal_Oscuro");
            L.Box(new Vector3(x, 3.6f, -0.85f), new Vector3(0.6f, 0.18f, 0.08f), "Neon_Verde");
            L.Box(new Vector3(x, 3.6f, -0.85f), new Vector3(0.18f, 0.6f, 0.08f), "Neon_Verde");
            var lightGo = new GameObject("Luz_Neon");
            lightGo.transform.SetParent(L.root, false);
            lightGo.transform.localPosition = new Vector3(x, 3.4f, -1.2f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 5f;
            light.intensity = 2f;
            light.color = new Color(0.2f, 1f, 0.45f);
        }

        private static void RoofProps(Lote L, float w, float depth, float H, string wall)
        {
            float RandX(float margin) => Rf(-w * 0.5f + margin, w * 0.5f - margin);
            float RandZ(float margin) => Rf(margin, depth - margin);
            if (w < 2.5f || depth < 2.5f) return;

            if (Chance(0.9f))
            {
                Vector3 p = new Vector3(RandX(1.1f), H, RandZ(1.1f));
                L.Box(p + Vector3.up * 0.15f, new Vector3(1.3f, 0.3f, 1.3f), "Concreto");
                L.Cyl(p + Vector3.up * 0.95f, 1.1f, 1.3f, "Tinaco");
                L.Cyl(p + Vector3.up * 1.63f, 0.5f, 0.06f, "Tinaco");
                L.Bar(p + new Vector3(0.55f, 0.4f, 0f), p + new Vector3(0.55f, 0.4f, -1.2f), 0.05f, "PVC");
            }
            if (Chance(0.4f))
            {
                Vector3 p = new Vector3(RandX(1.2f), H, RandZ(0.8f));
                L.Cyl(p + Vector3.up * 0.55f, 0.8f, 1.8f, "Gas", Quaternion.Euler(0f, 0f, 90f));
                L.Box(p + new Vector3(-0.6f, 0.15f, 0f), new Vector3(0.12f, 0.3f, 0.7f), "Metal_Oscuro");
                L.Box(p + new Vector3(0.6f, 0.15f, 0f), new Vector3(0.12f, 0.3f, 0.7f), "Metal_Oscuro");
            }
            if (Chance(0.5f))
            {
                Vector3 p = new Vector3(RandX(0.6f), H, RandZ(0.6f));
                L.Cyl(p + Vector3.up * 1.1f, 0.05f, 2.2f, "Metal");
                L.Box(p + Vector3.up * 1.8f, new Vector3(1f, 0.03f, 0.03f), "Metal");
                L.Box(p + Vector3.up * 2.1f, new Vector3(0.7f, 0.03f, 0.03f), "Metal");
            }
            if (Chance(0.38f) && w > 4f)
            {
                float z = RandZ(1f), x0 = RandX(2f);
                float len = Mathf.Min(3f, w * 0.5f);
                L.Cyl(new Vector3(x0 - len * 0.5f, H + 0.8f, z), 0.05f, 1.6f, "Metal");
                L.Cyl(new Vector3(x0 + len * 0.5f, H + 0.8f, z), 0.05f, 1.6f, "Metal");
                L.Box(new Vector3(x0, H + 1.58f, z), new Vector3(len, 0.015f, 0.015f), "Cable");
                for (float k = -len * 0.5f + 0.4f; k < len * 0.5f - 0.2f; k += Rf(0.55f, 0.8f))
                    L.Box(new Vector3(x0 + k, H + 1.3f, z), new Vector3(Rf(0.35f, 0.55f), Rf(0.4f, 0.6f), 0.03f),
                        Pick("Ropa_Rojo", "Ropa_Azul", "Ropa_Amarillo", "Ropa_Blanco", "Ropa_Rosa", "Ropa_Verde"));
            }
            if (Chance(0.25f) && w >= 7f && depth >= 6f)
            {
                Vector3 p = new Vector3(RandX(2f), H, depth - 1.8f);
                L.TexBox(p + Vector3.up * 1.2f, new Vector3(3f, 2.4f, 2.6f), wall);
                L.Box(p + new Vector3(0f, 2.43f, 0f), new Vector3(3.1f, 0.06f, 2.7f), "Concreto_Claro");
                L.Box(p + new Vector3(0.6f, 1.05f, -1.31f), new Vector3(0.8f, 2.0f, 0.04f), "Puerta_Metal");
            }
            if (Chance(0.3f))
                L.Ball(new Vector3(RandX(0.8f), H + 0.9f, RandZ(0.8f)), new Vector3(0.75f, 0.75f, 0.2f), "Gas", Quaternion.Euler(-35f, 0f, 0f)); // antena parabólica
        }

        /// <summary>Edificios de fondo (lejos, fuera del área de juego): caja con ventanas iluminadas en la textura.</summary>
        private static void Fondo(string name, float cx, float cz, float sx, float sz, float height, float baseY = 0f)
        {
            Lote L = NewLote(name, new Vector3(cx, baseY, cz));
            L.castShadows = false;
            L.TexBox(new Vector3(0f, height * 0.5f, 0f), new Vector3(sx, height, sz), "Fachada_Fondo", uvOffset: new Vector2(Rf(0f, 16f), 0f));
            L.Box(new Vector3(0f, height + 0.25f, 0f), new Vector3(sx + 0.1f, 0.5f, sz + 0.1f), "Concreto");
            if (Chance(0.7f)) L.Cyl(new Vector3(Rf(-sx * 0.3f, sx * 0.3f), height + 1.1f, Rf(-sz * 0.3f, sz * 0.3f)), 1.1f, 1.3f, "Tinaco");
        }

        // =====================================================================
        // Calles: bardas, rejas, mallas, obra, cables, placas
        // =====================================================================
        private static void Barda(Lote L, Vector3 a, Vector3 b, float height, string mat, bool cap = true)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            Quaternion r = Quaternion.LookRotation(Vector3.Cross(Vector3.up, d.normalized));
            Vector3 mid = (a + b) * 0.5f;
            L.TexBox(mid + Vector3.up * height * 0.5f, new Vector3(len, height, 0.2f), mat, r);
            if (cap) L.Box(mid + Vector3.up * (height + 0.03f), new Vector3(len + 0.04f, 0.06f, 0.28f), "Concreto_Claro", r);
        }

        private static void Reja(Lote L, Vector3 a, Vector3 b, float baseHeight, float height)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            Vector3 dir = d / len;
            if (baseHeight > 0f) Barda(L, a, b, baseHeight, "Estuco_Blanco");
            L.Bar(a + Vector3.up * (height - 0.05f), b + Vector3.up * (height - 0.05f), 0.05f, "Herreria");
            L.Bar(a + Vector3.up * (baseHeight + 0.1f), b + Vector3.up * (baseHeight + 0.1f), 0.04f, "Herreria");
            for (float k = 0.1f; k < len; k += 0.18f)
            {
                Vector3 p = a + dir * k;
                L.Bar(p + Vector3.up * baseHeight, p + Vector3.up * height, 0.025f, "Herreria");
            }
            for (float k = 0f; k <= len + 0.01f; k += 2.5f)
                L.Box(a + dir * k + Vector3.up * (height * 0.5f), new Vector3(0.08f, height + 0.05f, 0.08f), "Herreria");
        }

        private static void MallaCiclonica(Lote L, Vector3 a, Vector3 b, float height)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            Vector3 dir = d / len;
            Quaternion r = Quaternion.LookRotation(Vector3.Cross(Vector3.up, dir));
            for (float k = 0f; k <= len + 0.01f; k += 3f)
                L.Cyl(a + dir * Mathf.Min(k, len) + Vector3.up * height * 0.5f, 0.07f, height, "Metal");
            L.Bar(a + Vector3.up * height, b + Vector3.up * height, 0.04f, "Metal");
            // la malla se repite cada metro (UV 0..len)
            var data = new MeshData
            {
                v = new[] { new Vector3(-len * 0.5f, 0f, 0f), new Vector3(len * 0.5f, 0f, 0f), new Vector3(-len * 0.5f, height, 0f), new Vector3(len * 0.5f, height, 0f) },
                n = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                uv = new[] { new Vector2(0f, 0f), new Vector2(len, 0f), new Vector2(0f, height), new Vector2(len, height) },
                t = new[] { 0, 3, 1, 3, 0, 2 }
            };
            L.Add(data, Matrix4x4.TRS((a + b) * 0.5f, r, Vector3.one), "Malla_Ciclonica");
            // alambre de púas
            L.Bar(a + Vector3.up * (height + 0.25f), b + Vector3.up * (height + 0.25f), 0.02f, "Metal_Oscuro");
        }

        /// <summary>Cierre de calle por obra: vallas naranja y blanco, conos y letrero.</summary>
        private static void Obra(float x0, float x1, float z, float facing)
        {
            Lote L = Shared("Mobiliario");
            for (float x = x0 + 0.8f; x < x1 - 0.5f; x += 1.7f)
            {
                for (int k = 0; k < 3; k++)
                    L.Box(new Vector3(x, 0.55f + k * 0.25f, z), new Vector3(1.4f, 0.14f, 0.06f), k % 2 == 0 ? "Obra_Naranja" : "Obra_Blanco");
                L.Box(new Vector3(x - 0.6f, 0.5f, z), new Vector3(0.06f, 1f, 0.5f), "Metal_Oscuro");
                L.Box(new Vector3(x + 0.6f, 0.5f, z), new Vector3(0.06f, 1f, 0.5f), "Metal_Oscuro");
            }
            for (float x = x0 + 1.4f; x < x1; x += 2.3f)
            {
                Vector3 p = new Vector3(x, 0f, z - facing * 0.9f);
                L.Box(p + Vector3.up * 0.02f, new Vector3(0.45f, 0.04f, 0.45f), "Tope_Negro");
                L.Cyl(p + Vector3.up * 0.32f, 0.28f, 0.6f, "Obra_Naranja");
                L.Cyl(p + Vector3.up * 0.38f, 0.29f, 0.1f, "Obra_Blanco");
            }
            float cx = (x0 + x1) * 0.5f;
            L.Cyl(new Vector3(cx - 1.1f, 0.9f, z + facing * 0.3f), 0.06f, 1.8f, "Metal");
            L.Cyl(new Vector3(cx + 1.1f, 0.9f, z + facing * 0.3f), 0.06f, 1.8f, "Metal");
            L.Box(new Vector3(cx, 1.6f, z + facing * 0.33f), new Vector3(2.5f, 1.25f, 0.05f), "Metal_Oscuro");
            L.Quad(new Vector3(cx, 1.6f, z + facing * 0.3f), new Vector2(2.4f, 1.2f), "Letrero_obra",
                facing > 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f));
        }

        /// <summary>Cables de luz colgando entre postes (catenaria aproximada).</summary>
        private static void Cables(float[] xs, float z, float y)
        {
            Lote L = Shared("Mobiliario");
            for (int i = 0; i + 1 < xs.Length; i++)
                foreach (float dz in new[] { -0.12f, 0.12f })
                {
                    Vector3 a = new Vector3(xs[i], y, z + dz), b = new Vector3(xs[i + 1], y, z + dz);
                    const int segs = 8;
                    float sag = Mathf.Abs(xs[i + 1] - xs[i]) * 0.035f;
                    for (int s = 0; s < segs; s++)
                    {
                        float t0 = (float)s / segs, t1 = (float)(s + 1) / segs;
                        Vector3 p0 = Vector3.Lerp(a, b, t0) + Vector3.down * sag * 4f * t0 * (1f - t0);
                        Vector3 p1 = Vector3.Lerp(a, b, t1) + Vector3.down * sag * 4f * t1 * (1f - t1);
                        L.Bar(p0, p1, 0.025f, "Cable");
                    }
                }
        }

        private static void PlacaCalle(float x, float z, string plate, float yaw)
        {
            Lote L = Shared("Mobiliario");
            L.Cyl(new Vector3(x, 1.4f, z), 0.07f, 2.8f, "Metal");
            Quaternion r = Quaternion.Euler(0f, yaw, 0f);
            L.Box(new Vector3(x, 2.75f, z), new Vector3(1.24f, 0.33f, 0.04f), "Metal_Oscuro", r);
            L.Quad(new Vector3(x, 2.75f, z) + r * new Vector3(0f, 0f, -0.03f), new Vector2(1.2f, 0.3f), "Placa_" + plate, r);
        }

        /// <summary>Tag (firma) de aerosol sobre un muro que mira hacia -Z (o girado con <paramref name="yaw"/>).</summary>
        private static void TagMuro(Vector3 p, string tag, float width, float yaw = 0f)
        {
            Lote L = Shared("Calcomanias");
            L.castShadows = false;
            L.Quad(p, new Vector2(width, width * 0.5f), "Tag_" + tag, Quaternion.Euler(0f, yaw, 0f));
        }

        // =====================================================================
        // Postes de luz
        // =====================================================================
        private enum Poste { Calle, Farol, Parque }

        private static void Lamp(float x, float z, Color? color = null, Poste style = Poste.Calle)
        {
            Lote L = Shared("Postes");
            bool red = color.HasValue && color.Value.r > 0.8f && color.Value.g < 0.5f;
            string bulb = red ? "Foco_Rojo" : "Foco_Calido";
            Vector3 lightPos;
            switch (style)
            {
                case Poste.Farol:
                    L.Cyl(new Vector3(x, 0.25f, z), 0.4f, 0.5f, "Cantera_Muro");
                    L.Cyl(new Vector3(x, 1.8f, z), 0.13f, 3f, "Herreria");
                    L.Box(new Vector3(x, 3.38f, z), new Vector3(0.36f, 0.55f, 0.36f), bulb);
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * 90f;
                        L.Box(new Vector3(x, 3.38f, z) + Quaternion.Euler(0f, a, 0f) * new Vector3(0.18f, 0f, 0.18f), new Vector3(0.04f, 0.6f, 0.04f), "Herreria");
                    }
                    L.Box(new Vector3(x, 3.7f, z), new Vector3(0.5f, 0.08f, 0.5f), "Herreria", Quaternion.Euler(0f, 45f, 0f));
                    L.Cyl(new Vector3(x, 3.82f, z), 0.12f, 0.16f, "Herreria");
                    lightPos = new Vector3(x, 3.3f, z);
                    break;
                case Poste.Parque:
                    L.Cyl(new Vector3(x, 1.6f, z), 0.12f, 3.2f, "Herreria");
                    L.Cyl(new Vector3(x, 0.15f, z), 0.3f, 0.3f, "Herreria");
                    L.Ball(new Vector3(x, 3.4f, z), new Vector3(0.5f, 0.5f, 0.5f), bulb);
                    lightPos = new Vector3(x, 3.3f, z);
                    break;
                default:
                    float dir = z > 0.01f ? -1f : 1f; // el brazo apunta hacia el centro de la calle
                    L.Cyl(new Vector3(x, 0.2f, z), 0.32f, 0.4f, "Concreto");
                    L.Cyl(new Vector3(x, 2.3f, z), 0.15f, 4.2f, "Metal_Oscuro");
                    L.Bar(new Vector3(x, 4.25f, z), new Vector3(x, 4.42f, z + dir * 1.45f), 0.08f, "Metal_Oscuro");
                    L.Box(new Vector3(x, 4.42f, z + dir * 1.55f), new Vector3(0.32f, 0.13f, 0.62f), "Metal_Oscuro");
                    L.Box(new Vector3(x, 4.34f, z + dir * 1.55f), new Vector3(0.24f, 0.04f, 0.48f), bulb);
                    L.Box(new Vector3(x, 1.9f, z - dir * 0.1f), new Vector3(0.26f, 0.36f, 0.16f), "Medidor"); // registro
                    lightPos = new Vector3(x, 4.15f, z + dir * 1.55f);
                    break;
            }
            var lightGo = new GameObject("Luz_Poste");
            lightGo.transform.position = lightPos;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = style == Poste.Calle ? 12f : 10f;
            light.intensity = style == Poste.Calle ? 4.4f : 3.6f;
            light.color = color ?? new Color(1f, 0.78f, 0.45f);
            light.shadows = LightShadows.None;
        }

        // =====================================================================
        // Autos
        // =====================================================================
        private enum Auto { Sedan, Vocho, Camioneta, Patrulla }

        /// <summary>
        /// Auto con el mismo collider que la caja del beta (sx × 1.3 × sz). El modelo se orienta por el lado largo.
        /// </summary>
        private static GameObject Car(string name, float cx, float cz, float sx, float sz, Auto? kind = null, string color = null, Transform parent = null)
        {
            bool alongZ = sz > sx;
            float L = Mathf.Max(sx, sz), W = Mathf.Min(sx, sz);
            float yaw = (alongZ ? 90f : 0f) + (Chance(0.5f) ? 180f : 0f);
            Lote lote = NewLote(name, new Vector3(cx, 0f, cz), yaw, parent);
            var col = lote.root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.size = new Vector3(L, 1.3f, W);
            Auto k = kind ?? (Chance(0.45f) ? Auto.Sedan : Chance(0.5f) ? Auto.Vocho : Auto.Camioneta);
            string body = k == Auto.Patrulla ? "Auto_Blanco" : "Auto_" + (color ?? Pick(CarColors));
            CarModel(lote, k, L, W, body);
            return lote.root.gameObject;
        }

        private static void CarModel(Lote c, Auto kind, float L, float W, string body)
        {
            float wheelX = L * (kind == Auto.Vocho ? 0.3f : 0.32f);
            float wd = kind == Auto.Vocho ? 0.56f : 0.62f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    Vector3 p = new Vector3(sx * wheelX, wd * 0.5f, sz * (W * 0.5f - 0.13f));
                    c.Cyl(p, wd, 0.24f, "Llanta", Quaternion.Euler(90f, 0f, 0f));
                    c.Cyl(p + new Vector3(0f, 0f, sz * 0.02f), wd * 0.55f, 0.25f, "Rin", Quaternion.Euler(90f, 0f, 0f));
                }

            switch (kind)
            {
                case Auto.Vocho:
                    c.Ball(new Vector3(-0.05f, 0.66f, 0f), new Vector3(L * 0.98f, 0.95f, W * 0.94f), body);
                    c.Ball(new Vector3(-0.12f, 0.96f, 0f), new Vector3(L * 0.5f, 0.62f, W * 0.82f), "Vidrio_Auto");
                    c.Ball(new Vector3(-0.15f, 1.06f, 0f), new Vector3(L * 0.4f, 0.5f, W * 0.78f), body);
                    foreach (float sx in new[] { -1f, 1f })
                        foreach (float sz in new[] { -1f, 1f })
                            c.Ball(new Vector3(sx * wheelX, 0.62f, sz * (W * 0.5f - 0.18f)), new Vector3(0.75f, 0.45f, 0.36f), body);
                    c.Ball(new Vector3(L * 0.47f, 0.62f, W * 0.3f), new Vector3(0.1f, 0.16f, 0.16f), "Faro");
                    c.Ball(new Vector3(L * 0.47f, 0.62f, -W * 0.3f), new Vector3(0.1f, 0.16f, 0.16f), "Faro");
                    c.Box(new Vector3(-L * 0.49f, 0.58f, W * 0.3f), new Vector3(0.05f, 0.14f, 0.1f), "Calavera");
                    c.Box(new Vector3(-L * 0.49f, 0.58f, -W * 0.3f), new Vector3(0.05f, 0.14f, 0.1f), "Calavera");
                    c.Box(new Vector3(L * 0.5f, 0.38f, 0f), new Vector3(0.06f, 0.08f, W * 0.8f), "Metal_Brillante");
                    c.Box(new Vector3(-L * 0.5f, 0.38f, 0f), new Vector3(0.06f, 0.08f, W * 0.8f), "Metal_Brillante");
                    break;

                case Auto.Camioneta:
                    c.Box(new Vector3(0f, 0.68f, 0f), new Vector3(L, 0.56f, W - 0.04f), body);
                    c.Box(new Vector3(L * 0.17f, 1.15f, 0f), new Vector3(L * 0.3f, 0.44f, W * 0.86f), "Vidrio_Auto");
                    c.Box(new Vector3(L * 0.15f, 1.38f, 0f), new Vector3(L * 0.25f, 0.05f, W * 0.84f), body);
                    c.Box(new Vector3(-L * 0.2f, 0.97f, 0f), new Vector3(L * 0.56f, 0.03f, W - 0.2f), "Plastico_Negro");
                    c.Box(new Vector3(-L * 0.2f, 1.1f, W * 0.5f - 0.05f), new Vector3(L * 0.56f, 0.26f, 0.06f), body);
                    c.Box(new Vector3(-L * 0.2f, 1.1f, -W * 0.5f + 0.05f), new Vector3(L * 0.56f, 0.26f, 0.06f), body);
                    c.Box(new Vector3(-L * 0.48f, 1.1f, 0f), new Vector3(0.06f, 0.26f, W - 0.04f), body);
                    if (Chance(0.6f))
                    {
                        c.Box(new Vector3(-L * 0.25f, 1.15f, 0.15f), new Vector3(0.5f, 0.35f, 0.4f), "Caja_Carton", Quaternion.Euler(0f, 12f, 0f));
                        c.Cyl(new Vector3(-L * 0.34f, 1.08f, -0.25f), 0.55f, 0.2f, "Llanta_Vieja");
                    }
                    CarLights(c, L, W, 0.78f);
                    break;

                default: // Sedán y patrulla
                    c.Box(new Vector3(0f, 0.64f, 0f), new Vector3(L, 0.5f, W - 0.04f), body);
                    c.Box(new Vector3(L * 0.34f, 0.92f, 0f), new Vector3(L * 0.3f, 0.06f, W - 0.1f), body, Quaternion.Euler(0f, 0f, -4f));
                    c.Box(new Vector3(-L * 0.03f, 1.1f, 0f), new Vector3(L * 0.5f, 0.42f, W * 0.86f), "Vidrio_Auto");
                    c.Box(new Vector3(-L * 0.05f, 1.32f, 0f), new Vector3(L * 0.4f, 0.06f, W * 0.84f), body);
                    c.Box(new Vector3(L * 0.2f, 0.98f, W * 0.5f + 0.04f), new Vector3(0.1f, 0.08f, 0.1f), body);
                    c.Box(new Vector3(L * 0.2f, 0.98f, -W * 0.5f - 0.04f), new Vector3(0.1f, 0.08f, 0.1f), body);
                    if (kind == Auto.Patrulla)
                    {
                        c.Box(new Vector3(-L * 0.02f, 0.66f, 0f), new Vector3(L * 0.46f, 0.3f, W + 0.005f), "Patrulla_Azul");
                        c.Box(new Vector3(-L * 0.05f, 1.37f, 0f), new Vector3(0.24f, 0.05f, W * 0.7f), "Plastico_Negro");
                    }
                    CarLights(c, L, W, 0.72f);
                    break;
            }
        }

        private static void CarLights(Lote c, float L, float W, float y)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                c.Box(new Vector3(L * 0.5f, y, s * W * 0.32f), new Vector3(0.05f, 0.13f, 0.28f), "Faro");
                c.Box(new Vector3(-L * 0.5f, y, s * W * 0.34f), new Vector3(0.05f, 0.13f, 0.24f), "Calavera");
            }
            c.Box(new Vector3(L * 0.5f + 0.03f, 0.48f, 0f), new Vector3(0.08f, 0.16f, W - 0.1f), "Plastico_Negro");
            c.Box(new Vector3(-L * 0.5f - 0.03f, 0.48f, 0f), new Vector3(0.08f, 0.16f, W - 0.1f), "Plastico_Negro");
            c.Box(new Vector3(-L * 0.5f - 0.075f, 0.52f, 0f), new Vector3(0.02f, 0.14f, 0.36f), "Placa");
        }

        /// <summary>Torreta de patrulla: dos focos separados (no se combinan) que parpadean rojo/azul con luces reales.</summary>
        private static void Torreta(Transform car, float phase)
        {
            var bar = new GameObject("Torreta").transform;
            bar.SetParent(car, false);
            bar.localPosition = new Vector3(-0.15f, 1.43f, 0f);
            Renderer Lamp(string n, float z, string mat)
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.name = n;
                g.transform.SetParent(bar, false);
                g.transform.localPosition = new Vector3(0f, 0f, z);
                g.transform.localScale = new Vector3(0.26f, 0.12f, 0.5f);
                var r = g.GetComponent<Renderer>();
                r.sharedMaterial = M(mat);
                r.shadowCastingMode = ShadowCastingMode.Off;
                return r;
            }
            Renderer redR = Lamp("Torreta_Roja", 0.3f, "Torreta_Roja");
            Renderer blueR = Lamp("Torreta_Azul", -0.3f, "Torreta_Azul");
            Light MakeLight(string n, float z, Color color)
            {
                var go = new GameObject(n);
                go.transform.SetParent(bar, false);
                go.transform.localPosition = new Vector3(0f, 0.4f, z);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 9f;
                l.color = color;
                l.intensity = 0f;
                l.shadows = LightShadows.None;
                return l;
            }
            Light red = MakeLight("Luz_Roja", 0.5f, new Color(1f, 0.1f, 0.06f));
            Light blue = MakeLight("Luz_Azul", -0.5f, new Color(0.15f, 0.3f, 1f));
            bar.gameObject.AddComponent<EmergencyLights>().Configure(red, blue, redR, blueR, phase);
        }

        // =====================================================================
        // Contenedor de basura, cajas, barreras
        // =====================================================================
        private static void ContenedorModelo(Lote L)
        {
            L.Box(new Vector3(0f, 0.72f, 0f), new Vector3(2.3f, 1.1f, 1.32f), "Contenedor_Verde");
            foreach (float z in new[] { -0.67f, 0.67f })
                for (int k = -1; k <= 1; k++)
                    L.Box(new Vector3(k * 0.72f, 0.72f, z), new Vector3(0.09f, 1.02f, 0.05f), "Contenedor_Tapa");
            L.Box(new Vector3(-0.58f, 1.31f, 0.02f), new Vector3(1.14f, 0.06f, 1.42f), "Contenedor_Tapa", Quaternion.Euler(-4f, 0f, 2f));
            L.Box(new Vector3(0.58f, 1.36f, -0.05f), new Vector3(1.14f, 0.06f, 1.42f), "Contenedor_Tapa", Quaternion.Euler(9f, 0f, -2f));
            foreach (float x in new[] { -0.62f, 0.62f })
                L.Box(new Vector3(x, 0.42f, 0f), new Vector3(0.34f, 0.2f, 1.38f), "Contenedor_Tapa");
            foreach (float x in new[] { -0.95f, 0.95f })
                foreach (float z in new[] { -0.5f, 0.5f })
                    L.Cyl(new Vector3(x, 0.1f, z), 0.2f, 0.08f, "Llanta", Quaternion.Euler(90f, 0f, 0f));
            if (Chance(0.8f)) L.Ball(new Vector3(1.4f, 0.24f, Rf(-0.4f, 0.4f)), new Vector3(0.55f, 0.48f, 0.55f), "Bolsa_Basura");
            if (Chance(0.5f)) L.Ball(new Vector3(-1.38f, 0.2f, Rf(-0.4f, 0.4f)), new Vector3(0.45f, 0.4f, 0.5f), "Bolsa_Basura");
            if (Chance(0.4f)) L.Box(new Vector3(Rf(-0.8f, 0.8f), 0.12f, -0.95f), new Vector3(0.5f, 0.24f, 0.4f), "Caja_Carton", Quaternion.Euler(0f, Rf(-30f, 30f), 0f));
        }

        /// <summary>Cobertura de la redada que no es auto: tarimas con cajas o barrera de concreto (mismo collider).</summary>
        private static void Cobertura(string name, float cx, float cz, float sx, float sz)
        {
            Lote L = NewLote(name, new Vector3(cx, 0f, cz));
            var col = L.root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.size = new Vector3(sx, 1.3f, sz);
            if (Chance(0.5f))
            {
                L.Box(new Vector3(0f, 0.08f, 0f), new Vector3(sx, 0.16f, sz), "Tarima");
                float x = -sx * 0.5f + 0.35f;
                while (x < sx * 0.5f - 0.3f)
                {
                    float w = Rf(0.5f, 0.8f), h = Rf(0.4f, 0.6f);
                    L.Box(new Vector3(x + w * 0.5f, 0.16f + h * 0.5f, Rf(-0.1f, 0.1f)), new Vector3(w, h, sz * 0.85f), "Caja_Carton");
                    if (Chance(0.6f)) L.Box(new Vector3(x + w * 0.5f, 0.16f + h + 0.25f, 0f), new Vector3(w * 0.85f, 0.5f, sz * 0.7f), "Caja_Carton", Quaternion.Euler(0f, Rf(-10f, 10f), 0f));
                    x += w + 0.05f;
                }
            }
            else
            {
                for (float x = -sx * 0.5f + 0.75f; x < sx * 0.5f; x += 1.5f)
                {
                    L.Box(new Vector3(x, 0.3f, 0f), new Vector3(1.45f, 0.6f, sz * 0.8f), "Barrera_Concreto");
                    L.Box(new Vector3(x, 0.85f, 0f), new Vector3(1.45f, 0.5f, sz * 0.35f), "Barrera_Concreto");
                    L.Box(new Vector3(x, 0.62f, 0f), new Vector3(1.45f, 0.08f, sz * 0.6f), "Obra_Naranja");
                }
            }
        }

        // =====================================================================
        // Vegetación y mobiliario
        // =====================================================================
        private static void Arbol(Lote L, Vector3 p, float s)
        {
            L.Cyl(p + Vector3.up * 1.2f * s, 0.28f * s, 2.4f * s, "Tronco");
            L.Ball(p + new Vector3(0f, 2.9f, 0f) * s, new Vector3(2.4f, 1.8f, 2.4f) * s, "Hojas");
            L.Ball(p + new Vector3(0.55f, 3.3f, 0.3f) * s, new Vector3(1.6f, 1.4f, 1.6f) * s, "Hojas_Claro");
            L.Ball(p + new Vector3(-0.5f, 3.2f, -0.35f) * s, new Vector3(1.5f, 1.3f, 1.5f) * s, "Hojas_Oscuro");
            L.Ball(p + new Vector3(0f, 3.8f, 0f) * s, new Vector3(1.2f, 1f, 1.2f) * s, "Hojas_Claro");
        }

        /// <summary>Árbol con collider solo en el tronco (antes era un cubo de 1.4 m).</summary>
        private static void ArbolSolido(string name, float x, float z, float s = 1f)
        {
            Lote L = NewLote(name, new Vector3(x, 0f, z));
            var col = L.root.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.2f, 0f);
            col.radius = 0.35f * s;
            col.height = 2.4f;
            Arbol(L, Vector3.zero, s);
        }

        private static void Arbusto(Lote L, Vector3 p, float s, bool flores = false)
        {
            L.Ball(p + Vector3.up * 0.35f * s, new Vector3(1.1f, 0.8f, 1f) * s, "Arbusto");
            L.Ball(p + new Vector3(0.35f, 0.3f, 0.2f) * s, new Vector3(0.7f, 0.6f, 0.7f) * s, "Hojas_Claro");
            if (flores)
                for (int k = 0; k < 5; k++)
                    L.Ball(p + new Vector3(Rf(-0.4f, 0.4f), 0.65f, Rf(-0.35f, 0.35f)) * s, Vector3.one * 0.14f * s, Pick("Flor_Rosa", "Flor_Amarilla"));
        }

        /// <summary>Banca de hierro y madera. La banca mira hacia -Z local (respaldo en +Z).</summary>
        private static void BancaModelo(Lote L, float length)
        {
            for (int k = 0; k < 3; k++)
                L.Box(new Vector3(0f, 0.46f, -0.18f + k * 0.17f), new Vector3(length, 0.05f, 0.13f), "Mueble_Claro");
            for (int k = 0; k < 2; k++)
                L.Box(new Vector3(0f, 0.7f + k * 0.2f, 0.32f), new Vector3(length, 0.12f, 0.04f), "Mueble_Claro", Quaternion.Euler(-12f, 0f, 0f));
            foreach (float x in new[] { -length * 0.42f, length * 0.42f })
            {
                L.Box(new Vector3(x, 0.22f, 0f), new Vector3(0.07f, 0.44f, 0.6f), "Herreria");
                L.Box(new Vector3(x, 0.7f, 0.3f), new Vector3(0.07f, 0.55f, 0.07f), "Herreria", Quaternion.Euler(-12f, 0f, 0f));
            }
        }

        private static GameObject Banca(string name, float cx, float cz, float sx, float sz, float yaw, float colliderHeight = 0.5f)
        {
            Lote L = NewLote(name, new Vector3(cx, 0f, cz), yaw);
            var col = L.root.gameObject.AddComponent<BoxCollider>();
            bool swap = Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(yaw, -90f)) < 1f;
            col.center = new Vector3(0f, colliderHeight * 0.5f, 0f);
            col.size = swap ? new Vector3(sz, colliderHeight, sx) : new Vector3(sx, colliderHeight, sz);
            BancaModelo(L, swap ? sz : sx);
            return L.root.gameObject;
        }
    }
}
