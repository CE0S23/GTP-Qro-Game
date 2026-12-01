using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GTP.EditorTools
{
    /// <summary>
    /// Genera las 7 escenas del GDD (§8.1) con todos los componentes ya conectados (eventos en el Inspector).
    /// Menú: GTP > Construir escenas greybox. La jugabilidad (posiciones, colliders, rutas, zonas) es la del beta;
    /// la escenografía (calles, fachadas, autos, objetos, grafitis) la arma el kit de GreyboxSceneBuilder.Kit/Ciudad/Objetos
    /// con las texturas de Tools/generar_texturas.py.
    /// ADVERTENCIA: sobrescribe Assets/_Scenes/Escena_*.unity. Si se editan escenas a mano,
    /// no volver a ejecutar o pasar esos cambios a este script.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private const string SceneDir = "Assets/_Scenes";
        private const string MatDir = "Assets/Materials/Greybox";
        private static readonly Vector3 CamOffset = new Vector3(0f, 14f, -10f);
        /// <summary>
        /// Profundidad (Z) de las zonas que cruzan la calle de lado a lado (límites en Z = ±10).
        /// Error E-08/E-09 (Parte 2): con 17 m centradas en Z = -1.5 quedaba un hueco de 3 m junto a la
        /// barda norte por el que se podían rodear el fin del sigilo y los puntos de control.
        /// </summary>
        private const float FullDepth = 20f;
        private static Quaternion CamRotation => Quaternion.LookRotation(-CamOffset, Vector3.up);

        private static Dictionary<string, Material> mats;
        private static Font font;
        private static int counter;
        /// <summary>Suelo por defecto de los pasos en la escena que se construye (concreto, pasto, madera).</summary>
        private static string stepSurface = "concreto";

        [MenuItem("GTP/Construir escenas greybox")]
        public static void BuildAllMenu()
        {
            if (!EditorUtility.DisplayDialog("Construir escenas greybox",
                    "Se regenerarán las escenas Escena_* en Assets/_Scenes. Los cambios manuales en esas escenas se perderán.",
                    "Construir", "Cancelar"))
                return;
            BuildAll();
        }

        /// <summary>Punto de entrada para línea de comandos (-executeMethod).</summary>
        public static void BuildAllBatch()
        {
            try
            {
                BuildAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void BuildAll()
        {
            EnsureFolder(SceneDir);
            EnsureFolder(MatDir);
            EnsureFolder("Assets/Resources");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            CreateMaterials();
            CreateCityMaterials();
            EnsureConfig();
            PrepareHito03Assets();
            sceneSeed = 1000;

            BuildMenu();
            BuildCuarto();
            BuildBarrio();
            BuildEncrucijada();
            BuildRutaBien();
            BuildRutaMal();
            BuildSpot();

            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string name in SceneNames.BuildOrder)
                scenes.Add(new EditorBuildSettingsScene(SceneDir + "/" + name + ".unity", true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GTP] Escenas construidas: " + string.Join(", ", SceneNames.BuildOrder));
        }

        // =====================================================================
        // ESCENAS
        // =====================================================================

        private static void BuildMenu()
        {
            NewScene();
            Lighting(new Color(0.45f, 0.5f, 0.9f), 0.35f, new Color(0.22f, 0.22f, 0.36f), new Vector3(50f, -30f, 0f));
            Ground(0f, 0f, 70f, 40f, "Asfalto", visual: false);
            Calle(-40f, 40f, 4f, 6f, -8f);
            float x = -34f;
            int i = 0;
            foreach (var (w, floors, color, tipo, sign, open) in new (float, int, string, Tipo, string, bool)[]
                     {
                         (8f, 2, "Ocre", Tipo.Casa, null, false), (9f, 2, "Amarillo", Tipo.Tienda, "abarrotes", true),
                         (7f, 1, "VerdeAgua", Tipo.Casa, null, false), (10f, 3, "Terracota", Tipo.Departamentos, null, false),
                         (8f, 2, "Blanco", Tipo.Tienda, "farmacia", true), (7f, 2, "Rosa", Tipo.Casa, null, false),
                         (9f, 1, "Gris", Tipo.Tienda, "taller", false), (10f, 2, "Azul", Tipo.Casa, null, false)
                     })
            {
                Edificio(new Spec { name = "Edificio_" + (i++), a0 = x, a1 = x + w, face = 6f, floors = floors, color = color, tipo = tipo,
                    sign = sign, open = open, neon = sign == "farmacia" ? "farmacia" : null });
                x += w;
            }
            for (float fx = -30f; fx < 36f; fx += 12f) Fondo("Fondo_" + fx, fx, 30f, 10f, 8f, Pick(12f, 15f, 18f, 21f));
            foreach (float lx in new[] { -18f, -6f, 6f, 18f }) Lamp(lx, 4.6f);
            Car("Auto_M1", -11f, 2.6f, 3.6f, 1.7f);
            Car("Auto_M2", 13f, -2.8f, 3.6f, 1.7f);
            Tope(-2f, -4f, 4f);
            Label3D("GTP", new Vector3(0f, 1f, 3f), new Color(1f, 0.8f, 0.3f), 0.25f);
            var cam = CreateCamera(null, new Vector3(0f, 9f, -12f));
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -9f, 15f));
            new GameObject("MainMenu").AddComponent<MainMenu>();
            Save(SceneNames.Menu);
        }

        private static void BuildCuarto()
        {
            NewScene();
            stepSurface = "madera";
            Lighting(new Color(1f, 0.62f, 0.38f), 0.9f, new Color(0.38f, 0.28f, 0.26f), new Vector3(35f, -60f, 0f));
            Ground(0f, 0f, 13f, 10f, "Madera_Piso");
            Ground(7.75f, 0f, 3f, 2.5f, "Madera_Piso");
            Solido("Pared_N", 0f, 4.75f, 12.5f, 0.5f, 2.5f, "Estuco_Cuarto");
            Solido("Pared_O", -6.25f, 0f, 0.5f, 10f, 2.5f, "Estuco_Cuarto");
            Solido("Pared_E1", 6.25f, 3f, 0.5f, 4f, 2.5f, "Estuco_Cuarto");
            Solido("Pared_E2", 6.25f, -3f, 0.5f, 4f, 2.5f, "Estuco_Cuarto");
            Solido("Pared_S", 0f, -4.75f, 12.5f, 0.5f, 0.6f, "Estuco_Cuarto");
            Solido("Pasillo_N", 7.75f, 1.4f, 3f, 0.3f, 2f, "Estuco_Crema");
            Solido("Pasillo_S", 7.75f, -1.4f, 3f, 0.3f, 0.6f, "Estuco_Crema");
            Solido("Pasillo_Fin", 9.4f, 0f, 0.3f, 3f, 2f, "Estuco_Crema");
            Zoclo(new Vector3(-6f, 0f, 4.45f), new Vector3(6f, 0f, 4.45f));
            Zoclo(new Vector3(-5.95f, 0f, -4.45f), new Vector3(-5.95f, 0f, 4.45f));
            Zoclo(new Vector3(5.95f, 0f, 1.05f), new Vector3(5.95f, 0f, 4.45f));
            Zoclo(new Vector3(5.95f, 0f, -4.45f), new Vector3(5.95f, 0f, -1.05f));
            Lote marco = Shared("Cuarto_Pared");
            marco.Box(new Vector3(6.25f, 2.2f, 1.05f), new Vector3(0.6f, 0.12f, 0.12f), "Mueble");
            marco.Box(new Vector3(6.25f, 1.1f, 1.08f), new Vector3(0.6f, 2.2f, 0.1f), "Mueble");
            marco.Box(new Vector3(6.25f, 1.1f, -1.08f), new Vector3(0.6f, 2.2f, 0.1f), "Mueble");
            marco.Box(new Vector3(6.25f, 2.2f, 0f), new Vector3(0.6f, 0.12f, 2.2f), "Mueble");
            marco.Box(new Vector3(6.75f, 1.05f, 0.62f), new Vector3(0.9f, 2.1f, 0.05f), "Puerta_Madera", Quaternion.Euler(0f, -60f, 0f));
            CuartoMuebles();
            CuartoPared();

            GameObject player = Player(new Vector3(-2f, 1f, -1f));
            CreateCamera(player.transform, null);
            GameObject playerHeadphones = player.transform.Find("Visual/Rig/Modelo/Audifonos")?.gameObject;
            if (playerHeadphones != null) playerHeadphones.SetActive(false); // se los pone al tomarlos de la cama

            GameObject phone = Celular(new Vector3(3.8f, 0.95f, 3.4f));
            LevelExit exit = Exit("Salida_Barrio", 8.5f, 0f, 1f, 2.4f, SceneNames.Barrio, true,
                "Primero debería revisar mi celular.");

            ObjectiveStep revisar = Objective("Objetivo_Celular", "Revisa tu celular (escritorio)", phone.transform, true);
            ObjectiveStep salir = Objective("Objetivo_Salir", "Sal por la puerta", exit.transform, false);

            var phoneTalk = phone.AddComponent<NarrativeInteractable>();
            phoneTalk.Configure("Revisar celular", new[]
            {
                L("Celular", "Batería: 12 %."),
                L("Celular", "Mensajes a tu novia: 3 sin respuesta."),
                L("Pensamiento", "Ya no queda nada. Voy al Punto."),
                L("Tutorial", "La batería baja con el tiempo; si llega a 0 % pierdes. Recoge baterías portátiles (las que brillan en azul) en el camino.")
            }, new[] { L("Celular", "Sigue sin contestar...") }, true);
            phoneTalk.SetSound(SoundKeys.PhoneUnlock);
            On(phoneTalk.OnFirstFinished, exit.Unlock);
            On(phoneTalk.OnFirstFinished, salir.Activate);
            OnBool(phoneTalk.OnFirstFinished, phone.SetActive, false); // lo guarda en la bolsa

            // Música de fondo: empieza cuando ya trae los audífonos y revisó el celular (GameMusic).
            var musicCue = new GameObject("Musica_Disparador").AddComponent<MusicCue>();
            On(phoneTalk.OnFirstFinished, musicCue.PhoneChecked);

            GameObject headphones = AudifonosProp(new Vector3(-4.6f, 0.8f, 2.6f));
            var headTalk = headphones.AddComponent<NarrativeInteractable>();
            headTalk.Configure("Tomar audífonos", new[]
            {
                L("Pensamiento", "Sin música no salgo."),
                L("", "Te pones los audífonos. Con el celular le das play a tus beats.")
            }, new[] { L("Pensamiento", "Ya los traigo puestos.") }, true);
            headTalk.SetSound(SoundKeys.Headphones);
            if (playerHeadphones != null) OnBool(headTalk.OnFirstFinished, playerHeadphones.SetActive, true);
            OnBool(headTalk.OnFirstFinished, headphones.SetActive, false);
            On(headTalk.OnFirstFinished, musicCue.HeadphonesOn);

            Graffiti("Grafiti_Foto", -1f, 4.4f, "Foto: tú, tu novia y tus amigos en el Spot",
                "Hace mucho que no salimos juntos...", "Foto", 2.2f, 0.12f, 1.3f, 1.55f, false, "Ver foto", "Foto", 512f / 420f);

            Sequence("Intro", true,
                L("", "Atardecer en Querétaro."),
                L("Pensamiento", "Otro día igual... y ella sigue sin contestar."),
                L("Tutorial", "Muévete con WASD o flechas. Shift: correr. C: agacharse. E: interactuar. Esc: pausa."),
                L("Tutorial", "Tienes 3 intentos por nivel. Lee mensajes y recoge baterías para sumar puntos."));
            _ = revisar;
            Save(SceneNames.Cuarto);
        }

        private static void BuildBarrio()
        {
            NewScene();
            Night();
            Ground(60f, 0f, 124f, 22f, "Asfalto", visual: false);
            Bounds(0f, 120f, -10f, 10f);

            // --- Calle Mezquite: asfalto, banquetas, cruces, topes ---
            Calle(-14f, 142f, 4.5f, 10.6f, -7f, new[] { 72f, 79f }, new[] { 88f, 95f });
            CalleTransversal(75.5f, 3.5f, 4.5f, 30f);
            CalleTransversal(91.5f, 3.5f, -4.5f, -30f);
            Losa(-14f, 88f, -10.6f, -7f, "Tierra", 0.06f);
            Losa(95f, 142f, -10.6f, -7f, "Tierra", 0.06f);
            Losa(10f, 14f, 10.6f, 16f, "Concreto_Piso", 0.05f); // callejón entre N1 y N2
            Obra(72f, 79f, 10.25f, 1f);
            Obra(88f, 95f, -10.25f, -1f);
            PasoCebra(66f, 0f, 9f, true);
            PasoCebra(100f, 0f, 9f, true);
            PasoCebra(75.5f, 6.2f, 7f, false);
            PasoCebra(91.5f, -6.2f, 7f, false);
            Tope(25f, -4.5f, 4.5f);
            Tope(58f, -4.5f, 4.5f);
            foreach (Vector3 c in new[] { V(35f, 1.5f), V(63f, -2f), V(110f, 1f), V(12f, -1.8f) }) Coladera(c.x, c.z);
            foreach (float rx in new[] { 20f, 52f, 84f, 108f }) { Rejilla(rx, 4.2f); Rejilla(rx + 9f, -4.2f); }
            Charco(45f, -3f, 2.4f, 1.4f);
            Charco(85f, 2.6f, 2f, 1.2f);
            Charco(101f, -3.6f, 1.6f, 1f);
            Mancha(30f, 2.5f, 1.2f); Mancha(62f, -3f, 1f); Mancha(96f, 3f, 1.3f);

            // --- Lado norte (los que ya eran obstáculos conservan nombre y collider; se extienden fuera del mapa) ---
            Edificio(new Spec { name = "Edificio_N1", a0 = 0f, a1 = 10f, face = 7f, floors = 2, color = "Amarillo", tipo = Tipo.Tienda, sign = "abarrotes", open = true });
            Edificio(new Spec { name = "Edificio_N2", a0 = 14f, a1 = 26f, face = 7f, floors = 1, floorH = 4.6f, wall = "Block", tipo = Tipo.Bodega, blank0 = 15.4f, blank1 = 22.6f });
            Edificio(new Spec { name = "Edificio_N3", a0 = 30f, a1 = 38f, face = 7f, floors = 1, floorH = 3.2f, color = "VerdeAgua", tipo = Tipo.Casa });
            Edificio(new Spec { name = "Casa_N38", a0 = 38f, a1 = 44f, face = 10f, floors = 2, color = "Rosa" });
            Edificio(new Spec { name = "Edificio_N4", a0 = 44f, a1 = 56f, face = 7f, floors = 3, color = "Terracota", tipo = Tipo.Tienda, sign = "tortilleria" });
            Edificio(new Spec { name = "Taller", a0 = 56f, a1 = 64f, face = 10f, floors = 1, floorH = 4f, color = "Gris", tipo = Tipo.Tienda, sign = "taller" });
            Edificio(new Spec { name = "Casa_N64", a0 = 64f, a1 = 72f, face = 10f, floors = 2, color = "Azul" });
            Edificio(new Spec { name = "Farmacia", a0 = 79f, a1 = 87f, face = 10f, floors = 2, color = "Blanco", tipo = Tipo.Tienda, sign = "farmacia", open = true, neon = "farmacia" });
            Edificio(new Spec { name = "Casa_N87", a0 = 87f, a1 = 93f, face = 10f, floors = 2, color = "Lila" });
            Edificio(new Spec { name = "Lavanderia", a0 = 93f, a1 = 100f, face = 10f, floors = 1, floorH = 3.4f, color = "Ocre", tipo = Tipo.Tienda, sign = "lavanderia" });
            Edificio(new Spec { name = "Edificio_N5", a0 = 100f, a1 = 108f, face = 7f, floors = 2, color = "Crema", blank0 = 100f, blank1 = 104.2f });
            Edificio(new Spec { name = "El_Punto", a0 = 108f, a1 = 118f, face = 4f, depth = 12f, floors = 2, color = "Gris", tipo = Tipo.Ruina, blank0 = 108.2f, blank1 = 114.4f });
            Edificio(new Spec { name = "Tacos", a0 = 118f, a1 = 126f, face = 10f, floors = 2, color = "Naranja", tipo = Tipo.Tienda, sign = "tacos", open = true });
            Edificio(new Spec { name = "Casa_N126", a0 = 126f, a1 = 134f, face = 10f, floors = 2, color = "Durazno" });
            Edificio(new Spec { name = "Casa_N134", a0 = 134f, a1 = 144f, face = 10f, floors = 1, color = "Lila", tipo = Tipo.Tienda, sign = "papeleria" });
            Edificio(new Spec { name = "Casa_Protagonista", a0 = -10.6f, a1 = 10.6f, face = -1f, yaw = -90f, depth = 10f, floors = 2, color = "Azul" });
            Edificio(new Spec { name = "Casa_NO", a0 = -16f, a1 = 0f, face = 10.6f, floors = 2, color = "Durazno", depth = 8f });
            // Callejón con portón y lote baldío con malla
            Lote alley = Shared("Mobiliario");
            alley.TexBox(new Vector3(12f, 1.25f, 15.9f), new Vector3(4f, 2.5f, 0.08f), "Lamina_Verde");
            alley.Ball(new Vector3(11f, 0.25f, 13f), new Vector3(0.55f, 0.45f, 0.5f), "Bolsa_Basura");
            alley.Ball(new Vector3(13.2f, 0.22f, 14.2f), new Vector3(0.5f, 0.4f, 0.5f), "Bolsa_Basura");
            MallaCiclonica(Shared("Mobiliario"), new Vector3(26f, 0f, 10.4f), new Vector3(30f, 0f, 10.4f), 2.2f);
            Losa(26f, 30f, 10.6f, 17f, "Tierra", 0.05f);
            Arbusto(Shared("Mobiliario"), new Vector3(27.2f, 0f, 13f), 1.2f);
            Arbusto(Shared("Mobiliario"), new Vector3(28.8f, 0f, 15f), 0.9f);
            Shared("Mobiliario").Cyl(new Vector3(28.4f, 0.12f, 12f), 0.75f, 0.25f, "Llanta_Vieja");
            Shared("Mobiliario").Quad(new Vector3(34f, 2.35f, 6.84f), new Vector2(1.3f, 0.65f), "Letrero_serenta");
            TagMuro(new Vector3(21.6f, 1.15f, 6.985f), "zeta", 1.5f);
            TagMuro(new Vector3(59.5f, 1.2f, 9.9f), "vato", 1.7f);
            TagMuro(new Vector3(12f, 1.3f, 15.85f), "krono", 1.8f);
            TagMuro(new Vector3(110.2f, 0.45f, 3.985f), "brk", 1.1f);
            PlacaCalle(71.2f, 5.0f, "mezquite", 0f);
            PlacaCalle(95.8f, -5.0f, "acueducto", 0f);

            // --- Lado sur: rejas bajas, jardines y casas de un piso (no tapan al jugador desde la cámara) ---
            Lote sur = Shared("Mobiliario");
            Reja(sur, new Vector3(-1f, 0f, -10.5f), new Vector3(88f, 0f, -10.5f), 0.5f, 1.3f);
            Reja(sur, new Vector3(95f, 0f, -10.5f), new Vector3(142f, 0f, -10.5f), 0.5f, 1.3f);
            Losa(-14f, 88f, -14f, -10.6f, "Pasto_Suelo", 0.04f);
            Losa(95f, 142f, -14f, -10.6f, "Pasto_Suelo", 0.04f);
            HousesRow("Casa_S", -14f, 88f, -14f);
            HousesRow("Casa_S", 95f, 142f, -14f);
            for (float fx = -6f; fx < 140f; fx += Rf(11f, 15f)) Fondo("Fondo_N" + Mathf.RoundToInt(fx), fx, Rf(24f, 30f), Rf(8f, 11f), 8f, Pick(9f, 12f, 15f, 18f));

            // Postes: el de x = 102 se recorrió a 106 para no tapar el grafiti; los de 78 y 90 quedaban en los cruces.
            foreach (float lx in new[] { 6f, 30f, 54f, 80f, 106f }) Lamp(lx, 6f);
            foreach (float lx in new[] { 18f, 42f, 66f, 86f, 114f }) Lamp(lx, -6f);
            Cables(new[] { 6f, 30f, 54f, 80f, 106f }, 6f, 4.4f);

            GameObject player = Player(new Vector3(3f, 1f, 0f));
            CreateCamera(player.transform, null);

            // 1D · El Punto (se crea antes para que el objetivo apunte a la puerta)
            Shared("Calcomanias").Quad(new Vector3(110.2f, 1.75f, 3.985f), new Vector2(3.2f, 1.6f), "Grafiti_el_punto");
            GameObject door = Prop("Puerta_Punto", new Vector3(113f, 1.1f, 3.9f), new Vector3(2f, 2.2f, 0.2f), "Puerta");
            door.GetComponent<Renderer>().sharedMaterial = M("Cortina_Puerta");
            LevelExit exit = Exit("Salida_Encrucijada", 119f, -5f, 2f, 8f, SceneNames.Encrucijada, true,
                "Primero quiero ver si el Punto está abierto.");

            Objective("Objetivo_Punto", "Llega al Punto (sigue la flecha del mapa)", door.transform, true);
            ObjectiveStep toPlaza = Objective("Objetivo_Plaza", "Ve a la plaza a buscar a Orlando", exit.transform, false);
            Sequence("Intro", true,
                L("Pensamiento", "El Punto está al final de esta calle. El mapa del celular marca el camino."),
                L("Tutorial", "Lee los grafitis con E: suman puntos y dicen cosas que vale la pena escuchar."));

            // 1A · Orientación
            Graffiti("Grafiti_NoEsSalida", 18f, 6.9f, "NO ES UNA SALIDA", "¿Y si lo que busco no me va a ayudar?", "Grafiti_no_es_salida",
                3f, 0.15f, 4.6f, 1.6f);
            Pickup("Bateria_01", 24f, -5f);

            // 1B · Asalto
            Zone("Aviso_Asalto", 28f, 0f, 1.5f, FullDepth, "Este tramo está feo... si alguien me sigue, corro (Shift).");
            Container("Contenedor_01", 40f, -1f);
            Car("Auto_01", 48f, 4f, 3.5f, 1.6f);
            Car("Auto_02", 50f, -5f, 3.5f, 1.6f);
            // Balance: apenas más rápido que caminar (4) y mucho más lento que correr (6.4); se activa más cerca
            // y se rinde antes, para que escapar o esconderse en el contenedor sea factible.
            ChaserNPC mugger = Chaser("Asaltante", new Vector3(42.6f, 1f, -1f), "Asaltante", 4.2f, 4.5f, 15f,
                "El asaltante te alcanzó y te arrebató el celular un momento.", "Asaltante: ¡Dame el celular!", false, false);
            TriggerZone safe = Zone("Zona_Segura", 56f, 0f, 1.5f, FullDepth, "Lo perdí... Ahora, cuidado con la patrulla.");
            On(safe.OnPlayerEnter, mugger.GiveUp);
            Checkpoint("Checkpoint_01", 58.5f, 0f, FullDepth);

            // 1C · Sigilo con patrullas
            var section = new GameObject("Tramo_Sigilo_Barrio").AddComponent<StealthSection>();
            On(Zone("Sigilo_Inicio", 61f, 0f, 1.5f, FullDepth, "Una patrulla. Me agacho (C) y me cubro detrás de los autos. Si paso pegado a un policía, me agarra.").OnPlayerEnter, section.Begin);
            On(Zone("Sigilo_Fin", 96f, 0f, 1.5f, FullDepth, "").OnPlayerEnter, section.Complete);
            Car("Auto_03", 66f, 3f, 3.5f, 1.6f);
            Car("Auto_04", 68f, -5f, 3.5f, 1.6f);
            Car("Auto_05", 76f, 1f, 1.6f, 3.5f);
            Car("Auto_06", 84f, 4.5f, 3.5f, 1.6f);
            Car("Auto_07", 84f, -4f, 3.5f, 1.6f);
            Car("Auto_08", 91f, -1f, 1.6f, 3.5f);
            Container("Contenedor_02", 79f, -8.6f);
            Container("Contenedor_03", 88f, 7.2f);
            Police("Policia_A", new[] { V(72f, -8f), V(72f, 6f) }, true, 2f, 1.5f);
            Police("Policia_B", new[] { V(80f, -8f), V(94f, -8f), V(94f, 6f), V(80f, 6f) }, false, 2.2f, 1f);
            Pickup("Bateria_02", 82f, -1f);
            Checkpoint("Checkpoint_02", 98f, 0f, FullDepth);

            // Jardineras del lado sur (antes "bardas"): mismo collider, con plantas encima.
            foreach (var (n, bx, bw) in new[] { ("Barda_S1", 8f, 10f), ("Barda_S2", 24f, 10f), ("Barda_S3", 46f, 8f) })
            {
                Solido(n, bx, -8.5f, bw, 3f, 1.2f, "Estuco_Blanco", 0.9f);
                Lote j = Shared("Mobiliario");
                j.TexBox(new Vector3(bx, 0.92f, -8.5f), new Vector3(bw - 0.3f, 0.06f, 2.7f), "Tierra");
                for (float px = bx - bw * 0.5f + 1f; px < bx + bw * 0.5f - 0.6f; px += Rf(1.2f, 1.8f))
                    Arbusto(j, new Vector3(px, 0.9f, -8.5f + Rf(-0.6f, 0.6f)), Rf(0.8f, 1.1f), Chance(0.5f));
            }

            // 1D · Punto cerrado
            Graffiti("Grafiti_TuVida", 102f, 6.9f, "TU VIDA VALE MÁS", "Últimamente se me olvida.", "Grafiti_tu_vida",
                3f, 0.15f, 3.8f, 1.5f);
            Pickup("Bateria_03", 106f, -7f);
            var doorTalk = door.AddComponent<NarrativeInteractable>();
            doorTalk.Configure("Tocar la puerta", new[]
            {
                L("", "La cortina está abajo. No hay nadie."),
                L("Pensamiento", "Está cerrado... ¿Y ahora?"),
                L("Pensamiento", "Orlando dijo que andaría por la plaza. Igual sabe de otro lugar.")
            }, new[] { L("Pensamiento", "Sigue cerrado.") }, true);
            doorTalk.SetSound(SoundKeys.Knock);
            On(doorTalk.OnFirstFinished, exit.Unlock);
            On(doorTalk.OnFirstFinished, toPlaza.Activate);
            Save(SceneNames.Barrio);
        }

        /// <summary>Fila de casas de un piso que dan la espalda a la cámara (lado sur): se ven sus azoteas.</summary>
        private static void HousesRow(string prefix, float x0, float x1, float face)
        {
            float x = x0;
            while (x < x1 - 3f)
            {
                float w = Mathf.Min(Rf(6.5f, 10f), x1 - x);
                Edificio(new Spec { name = prefix + Mathf.RoundToInt(x), a0 = x, a1 = x + w, face = face, yaw = 180f, depth = 8f,
                    floors = 1, floorH = 3.1f, solid = false, tipo = Chance(0.2f) ? Tipo.Tienda : Tipo.Casa });
                x += w;
            }
        }

        private static void BuildEncrucijada()
        {
            NewScene();
            Lighting(new Color(0.55f, 0.5f, 0.9f), 0.3f, new Color(0.26f, 0.22f, 0.38f), new Vector3(55f, -20f, 0f));
            Ground(0f, 0f, 32f, 26f, "Cantera_Piso");
            Bounds(-15f, 15f, -12f, 12f);
            // Calles que salen de la plaza: al oeste (al parque) y al este (al nuevo punto); una al sur.
            Calle(-50f, -16f, 4f, 7.5f, -7.5f);
            Calle(16f, 50f, 4f, 7.5f, -7.5f);
            Calle(-50f, 50f, 3.5f, -12.5f, -21f, zc: -16f);
            Losa(-28f, -16f, 7.5f, 12f, "Banqueta", SidewalkTop);
            Losa(16f, 28f, 7.5f, 12f, "Banqueta", SidewalkTop);
            Lote borde = Shared("Suelo_Detalle");
            foreach (float sx in new[] { -16f, 16f })
            {
                borde.Box(new Vector3(sx, 0.06f, 9.75f), new Vector3(0.2f, 0.12f, 4.5f), "Guarnicion");
                borde.Box(new Vector3(sx, 0.06f, -9.75f), new Vector3(0.2f, 0.12f, 4.5f), "Guarnicion");
            }
            Edificio(new Spec { name = "Colonial_O", a0 = -28f, a1 = -10f, face = 12f, floors = 2, floorH = 3.6f, color = "Ocre", tipo = Tipo.Colonial });
            Edificio(new Spec { name = "Colonial_C", a0 = -10f, a1 = 8f, face = 12f, floors = 2, floorH = 3.6f, color = "Terracota", tipo = Tipo.Colonial });
            Edificio(new Spec { name = "Colonial_E", a0 = 8f, a1 = 28f, face = 12f, floors = 2, floorH = 3.6f, color = "Crema", tipo = Tipo.Colonial });
            Edificio(new Spec { name = "Esquina_NO", a0 = -50f, a1 = -28f, face = 7.5f, floors = 2, color = "Rosa", tipo = Tipo.Tienda, sign = "papeleria" });
            Edificio(new Spec { name = "Esquina_NE", a0 = 28f, a1 = 50f, face = 7.5f, floors = 2, color = "Gris", tipo = Tipo.Ruina });
            Edificio(new Spec { name = "Esquina_SO", a0 = -50f, a1 = -16f, face = -7.5f, yaw = 180f, floors = 1, solid = false });
            Edificio(new Spec { name = "Esquina_SE", a0 = 16f, a1 = 50f, face = -7.5f, yaw = 180f, floors = 1, solid = false });
            HousesRow("Casa_S", -50f, 50f, -21f);
            for (float fx = -40f; fx < 44f; fx += 13f) Fondo("Fondo_" + Mathf.RoundToInt(fx), fx, Rf(28f, 34f), 10f, 8f, Pick(12f, 15f, 18f));
            // Torre de templo al fondo (silueta del centro histórico)
            Lote torre = NewLote("Torre_Templo", new Vector3(-4f, 0f, 30f));
            torre.TexBox(new Vector3(0f, 9f, 0f), new Vector3(5f, 18f, 5f), "Cantera_Muro");
            torre.TexBox(new Vector3(0f, 21f, 0f), new Vector3(3.6f, 6f, 3.6f), "Cantera_Muro");
            torre.Ball(new Vector3(0f, 25.5f, 0f), new Vector3(3.4f, 3.4f, 3.4f), "Azotea_Blanca");
            torre.Box(new Vector3(0f, 21f, -1.82f), new Vector3(1.4f, 2.6f, 0.05f), "Ventana_Luz");

            // Tapial de obra frente al edificio en restauración: ahí está el grafiti.
            Solido("Tapial", -8f, 11.75f, 6.4f, 0.5f, 2.4f, "Triplay");
            TagMuro(new Vector3(-5.6f, 0.6f, 11.49f), "krono", 0.9f);
            Fuente(0f, -1f);
            Banca("Banca_1", -7f, -2f, 3f, 1f, 0f);
            Banca("Banca_2", 7f, -2f, 3f, 1f, 0f);
            Lamp(-10f, 0f, null, Poste.Farol);
            Lamp(10f, 0f, null, Poste.Farol);
            Lamp(0f, 9f, null, Poste.Farol);
            Lamp(-10f, -9f, null, Poste.Farol);
            Lamp(10f, -9f, null, Poste.Farol);
            Lamp(-30f, 6f); Lamp(-22f, -6f); Lamp(22f, 6f, new Color(1f, 0.3f, 0.3f)); Lamp(34f, -6f, new Color(1f, 0.3f, 0.3f));
            foreach (Vector3 t in new[] { V(-12.5f, 8.5f), V(12.5f, 8.5f), V(-12.5f, -9.5f), V(12.5f, -9.8f) })
            {
                string n = "Jardinera_" + (counter++);
                Lote j = NewLote(n, t);
                var col = j.root.gameObject.AddComponent<CapsuleCollider>();
                col.radius = 1.05f;
                col.height = 3f;
                col.center = new Vector3(0f, 1.5f, 0f);
                j.Cyl(new Vector3(0f, 0.22f, 0f), 2.2f, 0.44f, "Cantera_Muro");
                j.Cyl(new Vector3(0f, 0.45f, 0f), 2f, 0.02f, "Tierra");
                Arbol(j, new Vector3(0f, 0.4f, 0f), 1.05f);
            }
            for (float tx = -46f; tx < -18f; tx += 6f) Arbol(Shared("Mobiliario"), new Vector3(tx, 0f, -6.4f), 0.9f);
            Label3D("← Con tu novia y tu amigo", new Vector3(-9f, 1.5f, 8f), new Color(0.6f, 1f, 0.7f), 0.08f);
            Label3D("Nuevo punto →", new Vector3(9f, 1.5f, 8f), new Color(1f, 0.5f, 0.5f), 0.08f);

            GameObject player = Player(new Vector3(0f, 1f, -9f));
            CreateCamera(player.transform, null);

            GameObject orlando = Npc("Orlando", new Vector3(0f, 1f, 4.5f), "Orlando", false);
            orlando.transform.rotation = Quaternion.LookRotation(Vector3.back);
            var branching = new GameObject("BranchingManager").AddComponent<BranchingManager>();
            var talk = orlando.AddComponent<NarrativeInteractable>();
            talk.Configure("Hablar con Orlando", new[]
            {
                L("Orlando", "¿Qué onda? ¿Buscando lo mismo?"),
                L("Protagonista", "El Punto está cerrado."),
                L("Orlando", "Sé de otro lugar. Está caliente con la poli, pero hay."),
                L("Pensamiento", "Mi novia no contesta... pero mi amigo dijo que estaría con ella en el parque."),
                L("Pensamiento", "Puedo seguir buscando... o ir con ellos.")
            }, new[] { L("Orlando", "¿Entonces qué? ¿Vienes?") }, true);
            On(talk.OnFirstFinished, branching.OpenDecision);

            Objective("Objetivo_Orlando", "Habla con Orlando", orlando.transform, true);
            Sequence("Intro", true, L("Pensamiento", "La plaza. Ahí está Orlando."));
            Graffiti("Grafiti_Necesitas", -8f, 11.4f, "¿DE VERDAD LO NECESITAS?", "Tal vez no...", "Grafiti_necesitas",
                3f, 0.15f, 4.6f, 1.2f);
            Pickup("Bateria_04", 11f, -7f);
            Save(SceneNames.Encrucijada);
        }

        private static void BuildRutaBien()
        {
            NewScene();
            stepSurface = "pasto";
            Lighting(new Color(0.65f, 0.6f, 0.9f), 0.4f, new Color(0.24f, 0.22f, 0.32f), new Vector3(50f, -40f, 0f));
            Ground(35f, 0f, 74f, 22f, "Pasto_Suelo");
            Losa(-2f, 72f, -2f, 2f, "Cantera_Piso", 0.03f);
            var path = new GameObject("Superficie_Camino");
            path.transform.position = new Vector3(35f, 0f, 0f);
            path.AddComponent<SurfaceArea>().Configure("concreto", new Vector2(76f, 4f));
            Bounds(0f, 70f, -10f, 10f);
            Solido("Barda_N1", 12f, 9.2f, 10f, 1.5f, 2.2f, "Estuco_Blanco", 3.2f);
            Solido("Barda_N2", 32f, 9.2f, 10f, 1.5f, 2.2f, "Estuco_Blanco", 3.2f);
            Solido("Barda_N3", 55f, 9.2f, 10f, 1.5f, 2.2f, "Estuco_Blanco", 3.2f);
            Lote rejas = Shared("Mobiliario");
            foreach (var (a, b) in new[] { (-1f, 7f), (17f, 27f), (37f, 50f), (60f, 71f) })
                Reja(rejas, new Vector3(a, 0f, 10.3f), new Vector3(b, 0f, 10.3f), 0.4f, 1.6f);
            Reja(rejas, new Vector3(-1f, 0f, -10.4f), new Vector3(71f, 0f, -10.4f), 0.4f, 1.4f);
            // Calle y casas al norte del parque
            Calle(-20f, 90f, 3f, 20f, 10.6f, zc: 14f);
            for (float hx = -16f; hx < 88f;)
            {
                float w = Rf(7f, 10f);
                Edificio(new Spec { name = "Casa_N" + Mathf.RoundToInt(hx), a0 = hx, a1 = hx + w, face = 20f, floors = Ri(1, 3), solid = false,
                    tipo = Chance(0.2f) ? Tipo.Tienda : Tipo.Casa, sign = Chance(0.5f) ? "abarrotes" : "tacos", open = true });
                hx += w;
            }
            foreach (float lx in new[] { 0f, 20f, 40f, 60f, 80f }) Lamp(lx, 18.6f);
            Lote fondoSur = Shared("Mobiliario");
            for (float tx = -4f; tx < 74f; tx += Rf(5f, 8f)) Arbol(fondoSur, new Vector3(tx, 0f, Rf(-17f, -15f)), Rf(1f, 1.3f));
            Losa(-12f, 82f, -24f, -10.6f, "Pasto_Suelo", 0.02f);
            Losa(-12f, -0.5f, -10.6f, 24f, "Pasto_Suelo", 0.02f);
            Losa(70.5f, 82f, -10.6f, 10.6f, "Pasto_Suelo", 0.02f);
            int ti = 0;
            foreach (Vector3 t in new[] { V(15f, -5f), V(28f, 3.5f), V(38f, 6f), V(47f, -6f), V(60f, -3f), V(8f, 5f) })
                ArbolSolido("Arbol_" + (ti++), t.x, t.z, Rf(1f, 1.2f));
            foreach (float x in new[] { 10f, 25f, 40f, 55f }) Lamp(x, -3f, null, Poste.Parque);
            Lote flores = Shared("Mobiliario");
            for (float fx = 4f; fx < 66f; fx += Rf(4f, 6f))
            {
                if (Mathf.Abs(fx - 33f) < 3f || Mathf.Abs(fx - 26f) < 2f || Mathf.Abs(fx - 50f) < 2f) continue;
                float fz = Chance(0.5f) ? 2.7f : -2.7f;
                if ((Mathf.Abs(fx - 20f) < 2f && fz > 0f) || (Mathf.Abs(fx - 42f) < 2f && fz < 0f)) continue;
                Arbusto(flores, new Vector3(fx, 0f, fz), Rf(0.7f, 1f), true);
            }
            Lote cartel = Shared("Mobiliario");
            cartel.Cyl(new Vector3(1.2f, 0.8f, 3.2f), 0.1f, 1.6f, "Herreria");
            cartel.Cyl(new Vector3(4.8f, 0.8f, 3.2f), 0.1f, 1.6f, "Herreria");
            cartel.Box(new Vector3(3f, 1.55f, 3.22f), new Vector3(3.7f, 0.98f, 0.06f), "Metal_Oscuro");
            cartel.Quad(new Vector3(3f, 1.55f, 3.18f), new Vector2(3.6f, 0.9f), "Letrero_parque");

            GameObject player = Player(new Vector3(3f, 1f, 0f));
            CreateCamera(player.transform, null);

            GameObject novia = Npc("Novia", new Vector3(20f, 1f, 5f), "Novia", true);
            GameObject amigo = Npc("Amigo", new Vector3(42f, 1f, -4f), "Amigo", true);
            novia.GetComponent<CompanionFollower>().Configure(false, new Vector3(-1.2f, 0f, -1.2f));
            amigo.GetComponent<CompanionFollower>().Configure(false, new Vector3(1.2f, 0f, -1.4f));
            LevelExit exit = Exit("Salida_Spot", 68f, 0f, 2f, 8f, SceneNames.Spot, true, "Falta encontrar a mi amigo.");

            ObjectiveStep o1 = Objective("Objetivo_Novia", "Encuentra a tu novia en el parque", novia.transform, true);
            ObjectiveStep o2 = Objective("Objetivo_Amigo", "Encuentra a tu amigo", amigo.transform, false);
            ObjectiveStep o3 = Objective("Objetivo_Spot", "Lleguen juntos al Spot", exit.transform, false);
            _ = o1;

            var amigoTalk = amigo.AddComponent<NarrativeInteractable>();
            amigoTalk.Configure("Hablar con tu amigo", new[]
            {
                L("Amigo", "¡Ey! Pensé que ya no venías."),
                L("Amigo", "Vamos al Spot a ver el amanecer, como antes."),
                L("Pensamiento", "Hace mucho que no me sentía así.")
            }, new[] { L("Amigo", "¡Vámonos, que ya va a salir el sol!") }, false);
            On(amigoTalk.OnFirstFinished, amigo.GetComponent<CompanionFollower>().StartFollowing);
            On(amigoTalk.OnFirstFinished, exit.Unlock);
            On(amigoTalk.OnFirstFinished, o3.Activate);

            var noviaTalk = novia.AddComponent<NarrativeInteractable>();
            noviaTalk.Configure("Hablar con tu novia", new[]
            {
                L("Novia", "¡Por fin! Te estuve marcando; me quedé sin pila toda la tarde."),
                L("Novia", "Tu amigo está más adelante. Vamos juntos."),
                L("Pensamiento", "Esto sí vale la pena.")
            }, new[] { L("Novia", "Aquí estoy, vamos.") }, true);
            On(noviaTalk.OnFirstFinished, novia.GetComponent<CompanionFollower>().StartFollowing);
            OnBool(noviaTalk.OnFirstFinished, amigoTalk.SetAvailable, true);
            On(noviaTalk.OnFirstFinished, o2.Activate);

            GameObject bench = Banca("Banca", 33f, -2.6f, 3f, 1f, 0f);
            bench.AddComponent<NarrativeInteractable>().Configure("Sentarse un momento", new[]
            {
                L("Pensamiento", "Me siento un momento. El ruido de la ciudad se oye lejos."),
                L("Pensamiento", "Toda la noche buscando algo para no sentir... y lo que necesitaba era esto."),
            }, new[] { L("Pensamiento", "Se está bien aquí.") }, true);

            Sequence("Intro", true,
                L("Pensamiento", "Mejor voy con ellos. Le marco otra vez..."),
                L("Celular", "Novia: «Estoy en el parque con tu amigo. Ven.»"));
            Graffiti("Grafiti_NoEsSalida", 12f, 8.35f, "NO ES UNA SALIDA", "Esto sí vale la pena.", "Grafiti_no_es_salida", 3f, 0.15f, 5.8f, 1.55f);
            Graffiti("Grafiti_PideAyuda", 32f, 8.35f, "PIDE AYUDA, NO ESTÁS SOLO", "Pedir ayuda no es de débiles.", "Grafiti_pide_ayuda", 3f, 0.15f, 5.8f, 1.55f);
            Graffiti("Grafiti_LosTuyos", 55f, 8.35f, "LA SALIDA ES CON LOS TUYOS", "Ya entendí.", "Grafiti_los_tuyos", 3f, 0.15f, 5.8f, 1.55f);
            Pickup("Bateria_05", 26f, -6f);
            Pickup("Bateria_06", 50f, 6f);
            Save(SceneNames.RutaBien);
        }

        private static void BuildRutaMal()
        {
            NewScene();
            Lighting(new Color(0.35f, 0.4f, 0.8f), 0.22f, new Color(0.19f, 0.19f, 0.32f), new Vector3(60f, -30f, 0f));
            Ground(65f, 0f, 134f, 22f, "Asfalto", visual: false);
            Bounds(0f, 130f, -10f, 10f);

            // Patio industrial (0..62) con cajones de estacionamiento, callejón (62..80) y calle (80..)
            Losa(-12f, 62f, -10.6f, 10.6f, "Concreto_Piso", 0.03f);
            Losa(62f, 80f, -2f, 2f, "Concreto_Piso", 0.03f);
            Lote patio = Shared("Suelo_Calle");
            for (float px = 22f; px <= 60f; px += 3f)
            {
                patio.Box(new Vector3(px, 0.035f, 8.2f), new Vector3(0.12f, 0.006f, 3.6f), "Linea_Blanca");
                patio.Box(new Vector3(px, 0.035f, -8.2f), new Vector3(0.12f, 0.006f, 3.6f), "Linea_Blanca");
            }
            Mancha(24f, 2f, 1.4f); Mancha(33f, -2.5f, 1.1f); Mancha(51f, 3.2f, 1.6f); Mancha(66f, 0.5f, 1f);
            Charco(44f, 0.5f, 2.6f, 1.5f); Charco(70f, -0.8f, 1.8f, 0.9f); Charco(58f, -7f, 2f, 1.2f);
            Calle(78f, 145f, 4.5f, 10.6f, -7f);
            Losa(78f, 145f, -10.6f, -7f, "Tierra", 0.06f);
            Tope(100f, -4.5f, 4.5f);
            PasoCebra(84f, 0f, 9f, true);

            Edificio(new Spec { name = "Bodega", a0 = 2f, a1 = 18f, face = 6f, depth = 10f, floors = 1, floorH = 5f, wall = "Block", tipo = Tipo.Bodega, sign = "bodega" });
            Solido("Bodega_S", 10f, -8.5f, 16f, 3f, 1.2f, "Block");
            MallaCiclonica(Shared("Mobiliario"), new Vector3(2f, 1.2f, -7.1f), new Vector3(18f, 1.2f, -7.1f), 1.3f);
            Edificio(new Spec { name = "Muro_Oeste", a0 = -10.6f, a1 = 10.6f, face = -1f, yaw = -90f, depth = 10f, floors = 1, floorH = 4.5f, wall = "Block", tipo = Tipo.Bodega });
            Edificio(new Spec { name = "Casa_NuevoPunto", a0 = 18.4f, a1 = 25f, face = 10.4f, floors = 1, floorH = 3.2f, color = "Gris", tipo = Tipo.Ruina });
            MallaCiclonica(Shared("Mobiliario"), new Vector3(25f, 0f, 10.4f), new Vector3(62f, 0f, 10.4f), 2.4f);
            Edificio(new Spec { name = "Nave_1", a0 = 25f, a1 = 44f, face = 15f, floors = 1, floorH = 6f, wall = "Lamina", tipo = Tipo.Bodega, solid = false });
            Edificio(new Spec { name = "Nave_2", a0 = 44f, a1 = 62f, face = 15f, floors = 1, floorH = 5.5f, wall = "Block", tipo = Tipo.Bodega, solid = false });
            Losa(25f, 62f, 10.6f, 15f, "Concreto_Piso", 0.02f);
            Reja(Shared("Mobiliario"), new Vector3(-1f, 0f, -10.5f), new Vector3(62f, 0f, -10.5f), 0.6f, 1.4f);
            Losa(-12f, 62f, -16f, -10.6f, "Tierra", 0.03f);
            for (float wx = 0f; wx < 60f; wx += Rf(8f, 12f))
                Car("Chatarra_" + Mathf.RoundToInt(wx), wx, Rf(-15f, -13f), 3.6f, 1.7f, null, Pick("Plata", "Beige", "Vino"));
            var punto = new GameObject("Luz_NuevoPunto");
            punto.transform.position = new Vector3(21.7f, 2.6f, 9.2f);
            var pl = punto.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.range = 6f;
            pl.intensity = 2.5f;
            pl.color = new Color(1f, 0.25f, 0.2f);
            foreach (float lx in new[] { 6f, 20f, 34f, 48f }) Lamp(lx, -6f, new Color(1f, 0.3f, 0.3f));
            foreach (float lx in new[] { 90f, 104f, 118f }) Lamp(lx, 6f);
            for (float fx = 0f; fx < 140f; fx += Rf(11f, 15f)) Fondo("Fondo_N" + Mathf.RoundToInt(fx), fx, Rf(26f, 32f), Rf(8f, 11f), 8f, Pick(9f, 12f, 15f, 18f));

            GameObject player = Player(new Vector3(3f, 1f, 0f));
            CreateCamera(player.transform, null);
            GameObject orlando = Npc("Orlando", new Vector3(1.5f, 1f, 1.5f), "Orlando", true);
            orlando.GetComponent<CompanionFollower>().Configure(true, new Vector3(-1.3f, 0f, 1.3f));

            GameObject puntoMarker = Marker("Nuevo_Punto", 18f, 0f);
            Label3D("NUEVO PUNTO", new Vector3(18f, 3f, 6f), new Color(1f, 0.4f, 0.3f), 0.1f);
            Objective("Objetivo_NuevoPunto", "Sigue a Orlando al nuevo punto", puntoMarker.transform, true);
            Sequence("Intro", true,
                L("Orlando", "Por aquí. El nuevo punto está pasando la bodega."),
                L("Pensamiento", "No me gusta este lugar..."));

            // Redada: el grupo se activa por evento al llegar al nuevo punto.
            var redada = new GameObject("Redada");
            redada.transform.position = new Vector3(32f, 0f, 0f);
            redada.AddComponent<SoundOnEnable>().Configure(SoundKeys.Siren, "", 0.95f);
            GameObject gate = Box("Porton", 62.5f, 0f, 0.6f, 4f, 2.2f, "Puerta");
            gate.GetComponent<Renderer>().sharedMaterial = M("Cortina_Puerta");
            DynamicObstacle(gate); // al forzarlo se desactiva y el NavMesh se abre en tiempo real
            Lote marcoPorton = Shared("Mobiliario");
            foreach (float pz in new[] { -2.1f, 2.1f }) marcoPorton.Box(new Vector3(62.5f, 1.3f, pz), new Vector3(0.3f, 2.6f, 0.25f), "Metal_Oscuro");
            marcoPorton.Box(new Vector3(62.5f, 2.55f, 0f), new Vector3(0.3f, 0.2f, 4.4f), "Metal_Oscuro");
            ObjectiveStep toGate = Objective("Objetivo_Porton", "Llega al portón del callejón y fuerza la cerradura", gate.transform, false);
            NarrativeSequence raid = Sequence("Redada_Inicio", false,
                L("Orlando", "Aquí es. Espérame, voy a ver si..."),
                L("", "¡SIRENAS! Luces rojas y azules por todas partes."),
                L("Policía (megáfono)", "¡NADIE SE MUEVE!"),
                L("Orlando", "¡Redada! ¡Por el callejón, hay que forzar el portón!"),
                L("Tutorial", "Escóndete en contenedores (E). Evita los conos de visión, el foco del helicóptero y no pases pegado a los policías."));
            OnBool(raid.OnFinished, redada.SetActive, true);
            On(raid.OnFinished, toGate.Activate);
            On(Zone("Llegada_Punto", 16f, 0f, 1.5f, 17f, "").OnPlayerEnter, raid.Play);

            var section = new GameObject("Tramo_Sigilo_Redada").AddComponent<StealthSection>();
            On(Zone("Sigilo_Inicio", 22f, 0f, 1.5f, FullDepth, "").OnPlayerEnter, section.Begin);
            int cover = 0;
            foreach (Vector3 c in new[] { V(26f, 4f), V(30f, -5f), V(36f, 1f), V(42f, 5.5f), V(44f, -6f), V(50f, 0f), V(56f, 5f), V(57f, -5f) })
            {
                string n = "Cobertura_" + (counter++);
                if (cover++ % 2 == 0) Car(n, c.x, c.z, 3f, 1.6f, Chance(0.5f) ? Auto.Sedan : Auto.Camioneta);
                else Cobertura(n, c.x, c.z, 3f, 1.6f);
            }
            Container("Contenedor_01", 38f, -8.6f);
            Container("Contenedor_02", 47f, 7.2f);
            Container("Contenedor_03", 59f, 1.5f);
            Pickup("Bateria_07", 40f, -1f);
            GameObject p1 = Police("Policia_R1", new[] { V(28f, -8f), V(28f, 6f) }, true, 2f, 1.2f);
            GameObject p2 = Police("Policia_R2", new[] { V(38f, -3f), V(46f, -3f), V(46f, 3f), V(38f, 3f) }, false, 2f, 1f);
            GameObject p3 = Police("Policia_R3", new[] { V(53f, -8f), V(53f, 6f) }, true, 2.4f, 1f);
            GameObject light = Searchlight("Foco_Helicoptero", new[] { V(26f, -4f), V(40f, 4f), V(56f, -4f) }, 3f);
            foreach (GameObject g in new[] { p1, p2, p3, light }) g.transform.SetParent(redada.transform, true);
            int pi = 0;
            foreach (Vector3 pc in new[] { V(31f, 12.6f), V(48f, 12.8f), V(37f, -13.2f), V(55f, -13f) })
            {
                GameObject car = Car("Patrulla_" + (pi++), pc.x, pc.z, 4.2f, 1.8f, Auto.Patrulla, null, redada.transform);
                Torreta(car.transform, pi * 0.27f);
            }
            redada.SetActive(false);

            // Callejón y portón: edificio de ladrillo (mismo collider) y deshuesadero bajo al sur
            Edificio(new Spec { name = "Callejon_N", a0 = 62f, a1 = 80f, face = 2f, depth = 8f, floors = 2, floorH = 3.2f, wall = "Ladrillo", tipo = Tipo.Ruina, blank0 = 70.3f, blank1 = 73.7f });
            Solido("Callejon_S", 71f, -6f, 18f, 8f, 1.2f, "Block");
            Lote yonke = Shared("Mobiliario");
            MallaCiclonica(yonke, new Vector3(62f, 1.2f, -2.15f), new Vector3(80f, 1.2f, -2.15f), 1.3f);
            for (int k = 0; k < 6; k++)
            {
                Vector3 tp = new Vector3(Rf(63f, 79f), 1.2f, Rf(-9f, -3.5f));
                for (int s = 0; s < Ri(1, 4); s++) yonke.Cyl(tp + Vector3.up * (0.12f + s * 0.22f), 0.75f, 0.22f, "Llanta_Vieja");
            }
            Lote wreck = NewLote("Chatarra_Callejon", new Vector3(67f, 1.2f, -6.5f), 20f);
            CarModel(wreck, Auto.Sedan, 3.6f, 1.7f, "Oxido");
            Lote wreck2 = NewLote("Chatarra_Callejon2", new Vector3(75f, 1.2f, -5.5f), -70f);
            CarModel(wreck2, Auto.Vocho, 3.4f, 1.6f, "Auto_Celeste");
            TagMuro(new Vector3(69.1f, 1f, 1.985f), "brk", 1.2f);
            var lockGate = gate.AddComponent<LockedGate>();
            lockGate.Configure(gate);
            On(lockGate.OnOpened, section.Complete);
            Checkpoint("Checkpoint_Callejon", 66f, 0f, 3.5f);
            Graffiti("Grafiti_Dosis", 72f, 1.9f, "CADA DOSIS TE ALEJA", "¿A dónde me está llevando esto?", "Grafiti_dosis",
                2f, 0.12f, 3.2f, 1.4f);
            ObjectiveStep toHouse = Objective("Objetivo_Casa", "Escapa por el callejón hacia casa de tu novia", null, false);
            On(lockGate.OnOpened, toHouse.Activate);

            // Casa de la novia: revelación y huida
            Edificio(new Spec { name = "Casa_Novia", a0 = 87.5f, a1 = 96.5f, face = 5.5f, depth = 9.5f, floors = 2, color = "Morado", tipo = Tipo.Casa });
            Edificio(new Spec { name = "Casa_N80", a0 = 80f, a1 = 87.5f, face = 10f, floors = 1, color = "Ocre" });
            Edificio(new Spec { name = "Casa_N96", a0 = 96.5f, a1 = 104f, face = 10f, floors = 2, color = "VerdeAgua" });
            Edificio(new Spec { name = "Casa_N104", a0 = 104f, a1 = 112f, face = 10f, floors = 2, color = "Amarillo", tipo = Tipo.Tienda, sign = "cerrajeria" });
            Edificio(new Spec { name = "Casa_N112", a0 = 112f, a1 = 121f, face = 10f, floors = 1, color = "Azul" });
            Edificio(new Spec { name = "Casa_N121", a0 = 121f, a1 = 130f, face = 10f, floors = 2, color = "Rosa", tipo = Tipo.Tienda, sign = "abarrotes", open = true });
            Edificio(new Spec { name = "Casa_N130", a0 = 130f, a1 = 145f, face = 10f, floors = 2, color = "Crema" });
            Edificio(new Spec { name = "Callejon_Fondo", a0 = 62f, a1 = 80f, face = 10.4f, floors = 2, wall = "Ladrillo", tipo = Tipo.Bodega, solid = false });
            Reja(Shared("Mobiliario"), new Vector3(80f, 0f, -10.5f), new Vector3(145f, 0f, -10.5f), 0.5f, 1.3f);
            Losa(80f, 145f, -14f, -10.6f, "Pasto_Suelo", 0.04f);
            HousesRow("Casa_S", 80f, 145f, -14f);
            Label3D("Casa de tu novia", new Vector3(92f, 3.2f, 5.4f), new Color(0.9f, 0.6f, 1f), 0.08f);
            Car("Auto_H1", 100f, -3f, 3.5f, 1.6f);
            Car("Auto_H2", 108f, 4f, 3.5f, 1.6f);
            Car("Auto_H3", 116f, -4f, 3.5f, 1.6f);
            Pickup("Bateria_08", 102f, 6f);
            LevelExit exit = Exit("Salida_Spot", 128f, 0f, 2f, 10f, SceneNames.Spot, false, "");
            ChaserNPC cop = Chaser("Policia_Altercado", new Vector3(84f, 1f, -8f), "Policia", 5.3f, 0f, 60f,
                "El policía te alcanzó.", "", true, true);
            ObjectiveStep run = Objective("Objetivo_Huir", "¡Huye al Spot! (Shift para correr)", exit.transform, false);
            NarrativeSequence reveal = Sequence("Revelacion", false,
                L("Pensamiento", "La casa de mi novia. No contestaba... le voy a tocar."),
                L("", "[Panel de cómic] Por la ventana: ella, abrazada con otra persona."),
                L("Pensamiento", "¿Por eso no contestaba?"),
                L("Orlando", "Wey... lo siento. Yo me voy, aquí ya se puso feo."),
                L("Policía", "¡TÚ! ¡Alto ahí!"),
                L("Tutorial", "¡Corre hasta el Spot! No puedes pelear."));
            OnBool(reveal.OnFinished, orlando.SetActive, false);
            On(reveal.OnFinished, cop.Activate);
            On(reveal.OnFinished, run.Activate);
            Checkpoint("Checkpoint_Casa", 85f, 0f, FullDepth);
            On(Zone("Llegada_Casa", 86.5f, 0f, 1.5f, FullDepth, "").OnPlayerEnter, reveal.Play);
            Save(SceneNames.RutaMal);
        }

        private static void BuildSpot()
        {
            NewScene();
            stepSurface = "pasto";
            Light sun = Lighting(new Color(1f, 0.6f, 0.45f), 0.6f, new Color(0.35f, 0.3f, 0.4f), new Vector3(15f, -20f, 0f));
            Ground(0f, 0f, 30f, 24f, "Pasto_Suelo", visual: false);
            Losa(-40f, 40f, -30f, 10.3f, "Pasto_Suelo", 0f);
            Losa(-1.3f, 1.3f, -12f, 8f, "Cantera_Piso", 0.03f);
            var path = new GameObject("Superficie_Camino");
            path.transform.position = new Vector3(0f, 0f, -2f);
            path.AddComponent<SurfaceArea>().Configure("concreto", new Vector2(2.6f, 20f));
            Bounds(-14f, 14f, -11f, 11f);
            Mirador(0f, 9f, 10f, 2f);
            Banca("Banca_Spot", 0f, 6.8f, 4f, 1f, 180f);
            ArbolSolido("Arbol_1", -8f, 4f, 1.15f);
            ArbolSolido("Arbol_2", 8f, 2f, 1.05f);
            ArbolSolido("Arbol_3", -6f, -5f, 1.2f);
            Lote bordes = Shared("Mobiliario");
            for (float z = -26f; z < 10f; z += Rf(4f, 6f))
            {
                Arbol(bordes, new Vector3(Rf(-22f, -16f), 0f, z), Rf(1f, 1.4f));
                Arbol(bordes, new Vector3(Rf(16f, 22f), 0f, z), Rf(1f, 1.4f));
            }
            for (float x = -14f; x < 14f; x += Rf(5f, 7f)) Arbol(bordes, new Vector3(x, 0f, Rf(-20f, -16f)), Rf(1f, 1.3f));
            for (int k = 0; k < 14; k++)
            {
                Vector3 p = new Vector3(Rf(-13f, 13f), 0f, Rf(-10f, 8f));
                if (Mathf.Abs(p.x) < 2.5f || p.magnitude < 3f) continue;
                Arbusto(bordes, p, Rf(0.6f, 0.9f), Chance(0.6f));
            }
            Lote rocas = Shared("Mobiliario");
            foreach (float rx in new[] { -11f, -5.5f, 6.5f, 12f })
                rocas.Ball(new Vector3(rx, 0.15f, 10.6f), new Vector3(1.4f, 0.6f, 1.1f), "Cantera_Muro");
            CiudadLejana(-42f, 34f, 100f, -70f, 70f);
            Label3D("EL SPOT", new Vector3(0f, 2.5f, 9f), new Color(1f, 0.85f, 0.5f), 0.12f);

            GameObject player = Player(new Vector3(0f, 1f, -8f));
            CreateCamera(player.transform, null);
            GameObject novia = Npc("Novia", new Vector3(-1.5f, 1f, -9.5f), "Novia", true);
            GameObject amigo = Npc("Amigo", new Vector3(1.5f, 1f, -9.5f), "Amigo", true);
            novia.GetComponent<CompanionFollower>().Configure(true, new Vector3(-1.2f, 0f, -1.2f));
            amigo.GetComponent<CompanionFollower>().Configure(true, new Vector3(1.2f, 0f, -1.4f));
            novia.AddComponent<RouteOnly>().Configure(Route.Bien);
            amigo.AddComponent<RouteOnly>().Configure(Route.Bien);

            GameObject spot = Marker("Spot", 0f, 5f);
            Objective("Objetivo_Spot", "Llega al mirador del Spot", spot.transform, true);
            NarrativeSequence good = Sequence("Intro_Bien", true, L("Novia", "Ya casi amanece. Vamos al mirador."));
            good.gameObject.AddComponent<RouteOnly>().Configure(Route.Bien);
            NarrativeSequence bad = Sequence("Intro_Mal", true,
                L("Pensamiento", "El Spot. Nadie más. Solo yo y lo que traigo en la bolsa."));
            bad.gameObject.AddComponent<RouteOnly>().Configure(Route.Mal);

            var ending = new GameObject("EndingController").AddComponent<EndingController>();
            ending.Configure(sun);
            On(Zone("Llegada_Spot", 0f, 5f, 8f, 3f, "").OnPlayerEnter, ending.Begin);
            Save(SceneNames.Spot);
        }

        // =====================================================================
        // FÁBRICA DE OBJETOS
        // =====================================================================

        private static void NewScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            counter = 0;
            stepSurface = "concreto";
            headbandMesh = null;
            ResetKit(++sceneSeed);
        }

        private static void Save(string sceneName)
        {
            FinishScene(sceneName);
            FlushKit(sceneName);
            Scene scene = SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, SceneDir + "/" + sceneName + ".unity");
        }

        private static void Night()
        {
            Lighting(new Color(0.45f, 0.55f, 0.9f), 0.3f, new Color(0.22f, 0.24f, 0.38f), new Vector3(55f, -30f, 0f));
        }

        private static Light Lighting(Color sunColor, float intensity, Color ambient, Vector3 euler)
        {
            var go = new GameObject("Luz_Direccional");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = sunColor;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(euler);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            return light;
        }

        private static Camera CreateCamera(Transform target, Vector3? fixedPosition)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.05f);
            cam.fieldOfView = 55f;
            cam.farClipPlane = 260f;
            go.AddComponent<AudioListener>();
            if (target != null)
            {
                go.transform.position = target.position + CamOffset;
                go.transform.rotation = CamRotation;
                AddCinemachineRig(cam, target);
            }
            else if (fixedPosition.HasValue)
            {
                go.transform.position = fixedPosition.Value;
            }
            return cam;
        }

        /// <summary>
        /// Piso con collider (la parte de arriba en y = 0, como en el beta). El aspecto lo da una losa con textura
        /// (UV en metros) o, si <paramref name="visual"/> es false, las calles y banquetas de la escena.
        /// </summary>
        private static GameObject Ground(float cx, float cz, float sx, float sz, string mat, float lift = 0f, bool visual = true)
        {
            var g = new GameObject("Suelo_" + mat);
            g.transform.position = new Vector3(cx, -0.5f + lift, cz);
            var col = g.AddComponent<BoxCollider>();
            col.size = new Vector3(sx, 1f, sz);
            g.isStatic = true;
            if (visual) Losa(cx - sx * 0.5f, cx + sx * 0.5f, cz - sz * 0.5f, cz + sz * 0.5f, mat, lift);
            return g;
        }

        private static GameObject Box(string name, float cx, float cz, float sx, float sz, float height, string mat)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.position = new Vector3(cx, height * 0.5f, cz);
            g.transform.localScale = new Vector3(sx, height, sz);
            g.GetComponent<Renderer>().sharedMaterial = mats[mat];
            return g;
        }

        private static GameObject Prop(string name, Vector3 center, Vector3 size, string mat)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.position = center;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = mats[mat];
            return g;
        }

        /// <summary>Límites del área de juego: solo colliders (lo que se ve lo pone cada escena: fachadas, rejas, mallas).</summary>
        private static void Bounds(float minX, float maxX, float minZ, float maxZ)
        {
            float cx = (minX + maxX) * 0.5f, cz = (minZ + maxZ) * 0.5f;
            float w = maxX - minX + 2f, d = maxZ - minZ + 2f;
            Wall("Limite_N", cx, maxZ + 0.5f, w, 1f, 3f);
            Wall("Limite_S", cx, minZ - 0.5f, w, 1f, 0.8f);
            Wall("Limite_O", minX - 0.5f, cz, 1f, d, 2f);
            Wall("Limite_E", maxX + 0.5f, cz, 1f, d, 2f);

            static void Wall(string name, float x, float z, float sx, float sz, float h)
            {
                var go = new GameObject(name);
                go.transform.position = new Vector3(x, h * 0.5f, z);
                go.AddComponent<BoxCollider>().size = new Vector3(sx, h, sz);
                go.isStatic = true;
            }
        }

        private static GameObject Player(Vector3 position)
        {
            var root = new GameObject("Jugador") { tag = "Player" };
            root.transform.position = position;
            var col = root.AddComponent<CapsuleCollider>();
            col.height = 2f;
            col.radius = 0.45f;
            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false; // PlayerMovement aplica su propia gravedad para el brinco
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            Transform rig = AnimatedVisual(root.transform, out GameObject visual);
            // Diseño del GDD §4.7 (ver GreyboxSceneBuilder.Personajes.cs); el modelo completo gira hacia donde camina.
            Transform model = BuildCharacter(rig, visual, Protagonista());

            var movement = root.AddComponent<PlayerMovement>();
            movement.Configure(model, visual.transform);
            root.AddComponent<PlayerStealth>().Configure(visual);
            root.AddComponent<PlayerInteractor>();
            root.AddComponent<PlayerRespawn>();
            root.AddComponent<Footsteps>().Configure(stepSurface, 0.5f);
            return root;
        }

        private static GameObject Npc(string name, Vector3 position, string mat, bool companion, bool label = true, float stepVolume = 0.2f)
        {
            var root = new GameObject(name);
            root.transform.position = position;
            var col = root.AddComponent<CapsuleCollider>();
            col.height = 2f;
            col.radius = 0.45f;
            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.isKinematic = !companion;
            Transform rig = AnimatedVisual(root.transform, out GameObject visual);
            BuildCharacter(rig, visual, LookFor(mat));
            // Policías y asaltante sin nombre flotante: se reconocen por su ropa (antes decía "Policia_A").
            if (label) Label3D(name, new Vector3(0f, 1.6f, 0f), Color.white, 0.05f, root.transform);
            if (companion) root.AddComponent<CompanionFollower>();
            root.AddComponent<Footsteps>().Configure(stepSurface, stepVolume);
            return root;
        }

        private static GameObject Police(string name, Vector3[] route, bool pingPong, float speed, float wait)
        {
            Vector3 start = route[0] + Vector3.up;
            GameObject root = Npc(name, start, "Policia", false, false, 0.4f);
            Vector3 dir = (route.Length > 1 ? route[1] - route[0] : Vector3.forward);
            dir.y = 0f;
            root.transform.rotation = Quaternion.LookRotation(dir.normalized);

            var points = new Vector3[route.Length];
            for (int i = 0; i < route.Length; i++) points[i] = route[i] + Vector3.up;
            root.AddComponent<PatrolRoute>().Configure(points, speed, wait, pingPong, true, navMesh: true);

            MeshFilter Overlay(string overlayName)
            {
                var go = new GameObject(overlayName);
                go.transform.SetParent(root.transform, false);
                var filter = go.AddComponent<MeshFilter>();
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = mats["Cono"];
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return filter;
            }

            var cone = root.AddComponent<PoliceVisionCone>();
            cone.Configure(7f, 70f, Overlay("Cono_Vision"), Overlay("Anillo_Cercania"));
            cone.SetCaughtMessage("¡Un policía te vio!");
            GameObject alert = Label3D("!", new Vector3(0f, 2.4f, 0f), new Color(1f, 0.15f, 0.1f), 0.2f, root.transform);
            alert.name = "Alerta";
            cone.SetAlertIndicator(alert);
            return root;
        }

        private static GameObject Searchlight(string name, Vector3[] route, float radius)
        {
            var root = new GameObject(name);
            root.transform.position = route[0] + Vector3.up * 0.06f;
            GameObject disc = Primitive(PrimitiveType.Cylinder, "Circulo", root.transform, Vector3.zero,
                new Vector3(radius * 2f, 0.01f, radius * 2f), "Foco");
            disc.transform.localPosition = Vector3.up * 0.1f;
            disc.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var lightGo = new GameObject("Luz_Foco");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 9f, 0f);
            lightGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 14f;
            spot.spotAngle = 40f;
            spot.intensity = 12f;
            spot.color = new Color(1f, 0.97f, 0.85f);

            var points = new Vector3[route.Length];
            for (int i = 0; i < route.Length; i++) points[i] = route[i] + Vector3.up * 0.06f;
            root.AddComponent<PatrolRoute>().Configure(points, 2.5f, 0.3f, true, false);
            var detector = root.AddComponent<SearchlightDetector>();
            detector.Configure(radius, disc.GetComponent<Renderer>());
            detector.SetCaughtMessage("¡El foco del helicóptero te iluminó!");
            root.AddComponent<SoundOnEnable>().Configure("", SoundKeys.Helicopter, 0.55f);
            return root;
        }

        private static ChaserNPC Chaser(string name, Vector3 position, string mat, float speed, float activation, float leash,
                                        string caught, string thought, bool onlyByEvent, bool reactivate)
        {
            GameObject root = Npc(name, position, mat, false, false, 0.5f);
            var rb = root.GetComponent<Rigidbody>();
            rb.isKinematic = false;
            var chaser = root.AddComponent<ChaserNPC>();
            chaser.Configure(speed, activation, leash, caught, thought, onlyByEvent, reactivate);
            return chaser;
        }

        private static TriggerZone Zone(string name, float cx, float cz, float sx, float sz, string thought)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(cx, 1f, cz);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(sx, 3f, sz);
            var zone = go.AddComponent<TriggerZone>();
            zone.Configure(true, thought);
            return zone;
        }

        private static void Checkpoint(string name, float cx, float cz, float depth)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(cx, 1f, cz);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.5f, 3f, depth);
            GameObject marker = Primitive(PrimitiveType.Cylinder, "Marca", go.transform, new Vector3(0f, -0.88f, 0f),
                new Vector3(1.2f, 0.02f, 1.2f), "Checkpoint");
            go.AddComponent<Checkpoint>().Configure(marker.GetComponent<Renderer>());
        }

        private static LevelExit Exit(string name, float cx, float cz, float sx, float sz, string scene, bool locked, string lockedMsg)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(cx, 1f, cz);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(sx, 3f, sz);
            GameObject marker = Primitive(PrimitiveType.Cube, "Marca", go.transform, new Vector3(0f, -0.88f, 0f),
                new Vector3(sx, 0.04f, sz), "Salida");
            var exit = go.AddComponent<LevelExit>();
            exit.Configure(scene, locked, lockedMsg, marker.GetComponent<Renderer>());
            Label3D("SALIDA", new Vector3(cx, 2f, cz), new Color(0.6f, 1f, 0.6f), 0.07f);
            return exit;
        }

        private static GameObject Marker(string name, float x, float z)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(x, 1f, z);
            return go;
        }

        /// <summary>Contenedor de basura donde se esconde el jugador (mismo collider 2.4 × 1.4 × 1.4 del beta).</summary>
        private static void Container(string name, float x, float z)
        {
            Lote lote = NewLote(name, new Vector3(x, 0f, z));
            var col = lote.root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0f);
            col.size = new Vector3(2.4f, 1.4f, 1.4f);
            lote.root.gameObject.AddComponent<HidingSpot>();
            ContenedorModelo(lote);
        }

        private static ObjectiveStep Objective(string name, string text, Transform target, bool onStart)
        {
            var step = new GameObject(name).AddComponent<ObjectiveStep>();
            step.Configure(text, target, onStart);
            return step;
        }

        private static NarrativeSequence Sequence(string name, bool onStart, params DialogueLine[] lines)
        {
            var seq = new GameObject("Narrativa_" + name).AddComponent<NarrativeSequence>();
            seq.Configure(lines, onStart);
            return seq;
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, string mat)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mats[mat];
            return g;
        }

        private static GameObject Label3D(string text, Vector3 position, Color color, float size, Transform parent = null)
        {
            var go = new GameObject("Texto_" + text);
            if (parent != null) go.transform.SetParent(parent, false);
            if (parent != null) go.transform.localPosition = position;
            else go.transform.position = position;
            go.transform.rotation = CamRotation;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (parent != null) go.AddComponent<Billboard>();
            return go;
        }

        private static DialogueLine L(string speaker, string text) => new DialogueLine(speaker, text);
        private static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

        private static void On(UnityEvent evt, UnityAction action) => UnityEventTools.AddPersistentListener(evt, action);
        private static void OnBool(UnityEvent evt, UnityAction<bool> action, bool value) =>
            UnityEventTools.AddBoolPersistentListener(evt, action, value);

        // =====================================================================
        // MATERIALES Y DATOS
        // =====================================================================

        private static void CreateMaterials()
        {
            mats = new Dictionary<string, Material>();
            Lit("Asfalto", new Color(0.2f, 0.2f, 0.24f));
            Lit("Banqueta", new Color(0.36f, 0.35f, 0.38f));
            Lit("Pasto", new Color(0.16f, 0.32f, 0.17f));
            Lit("Madera", new Color(0.42f, 0.3f, 0.22f));
            Lit("Pared", new Color(0.5f, 0.47f, 0.52f));
            Lit("Edificio", new Color(0.3f, 0.32f, 0.45f));
            Lit("Punto", new Color(0.35f, 0.18f, 0.18f));
            Lit("Puerta", new Color(0.45f, 0.28f, 0.12f));
            Lit("Cama", new Color(0.3f, 0.35f, 0.6f));
            Lit("Escritorio", new Color(0.5f, 0.36f, 0.24f));
            Lit("Celular", new Color(0.1f, 0.9f, 1f), true);
            Lit("Jugador", new Color(0.15f, 0.3f, 0.85f));
            Lit("Negro", new Color(0.05f, 0.05f, 0.06f));
            Lit("Blanco", new Color(0.95f, 0.95f, 0.95f));
            Lit("Policia", new Color(0.82f, 0.86f, 0.95f));
            Lit("Asaltante", new Color(0.85f, 0.15f, 0.12f));
            Lit("Orlando", new Color(0.2f, 0.75f, 0.3f));
            Lit("Novia", new Color(0.6f, 0.3f, 0.8f));
            Lit("Amigo", new Color(0.15f, 0.75f, 0.75f));
            Lit("Contenedor", new Color(0.12f, 0.4f, 0.22f));
            Lit("Auto", new Color(0.55f, 0.55f, 0.62f));
            Lit("Arbol", new Color(0.1f, 0.4f, 0.15f));
            Lit("Grafiti", new Color(0.85f, 0.2f, 0.7f), true);
            Lit("Bateria", new Color(0.2f, 0.85f, 1f), true);
            Lit("Checkpoint", new Color(0.2f, 0.45f, 1f), true);
            Lit("Salida", new Color(0.2f, 0.9f, 0.35f), true);
            Unlit("Cono", Color.white);
            Unlit("Foco", new Color(1f, 1f, 0.75f, 0.3f));
        }

        private static void Lit(string name, Color color, bool emissive = false)
        {
            Material m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * 0.8f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            mats[name] = m;
        }

        private static void Unlit(string name, Color color)
        {
            // Sprites/Default: transparente y respeta colores de vértice (cono dinámico).
            Material m = LoadOrCreate(name, "Sprites/Default");
            m.color = color;
            EditorUtility.SetDirty(m);
            mats[name] = m;
        }

        private static Material LoadOrCreate(string name, string shaderName, string folder = MatDir)
        {
            string path = folder + "/" + name + ".mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("No se encontró el shader " + shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader)
            {
                m.shader = shader;
            }
            return m;
        }

        private static void EnsureConfig()
        {
            const string path = "Assets/Resources/GameConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<GameConfig>(path) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameConfig>(), path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
