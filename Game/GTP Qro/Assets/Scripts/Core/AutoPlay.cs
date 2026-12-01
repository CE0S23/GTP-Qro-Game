using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GTP
{
    /// <summary>
    /// Partida automática completa SIN teletransporte ni invulnerabilidad, para medir la duración real del juego
    /// (SA 1.1: mínimo 5 minutos). Un "jugador" simulado usa solo el teclado (WASD, Shift, C, E, Espacio, 1/2):
    /// camina por el NavMesh hacia los objetivos, lee cada diálogo a ritmo de lectura, lee grafitis, recoge baterías,
    /// espera a que los policías se alejen y se esconde si lo ven. Si lo atrapan, pierde intentos como cualquiera.
    /// Solo existe si el ejecutable se lanza con <c>-gtpJugar</c>; en una partida normal no hace nada.
    /// Uso: <c>"GTP QroCITY stories.exe" -gtpJugar -gtpRuta Bien|Mal -gtpJugarOut C:\carpeta</c>
    /// </summary>
    public sealed class AutoPlay : MonoBehaviour
    {
        private string outDir;
        private Route route = Route.Bien;
        private readonly StringBuilder log = new StringBuilder();
        private float startReal;
        private int shotIndex;

        // Teclado simulado: teclas sostenidas + pulsaciones cortas.
        private readonly HashSet<Key> held = new HashSet<Key>();
        private readonly Dictionary<Key, int> pulses = new Dictionary<Key, int>();

        private bool caught;
        private int caughtCount, gameOvers, stuckEvents;
        private readonly Dictionary<string, int> sceneTimes = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-gtpJugar") < 0) return;
            var go = new GameObject("AutoPlay");
            DontDestroyOnLoad(go);
            var bot = go.AddComponent<AutoPlay>();
            int o = Array.IndexOf(args, "-gtpJugarOut");
            bot.outDir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine(Application.persistentDataPath, "partida");
            int r = Array.IndexOf(args, "-gtpRuta");
            if (r >= 0 && r + 1 < args.Length && args[r + 1].ToLowerInvariant().StartsWith("m")) bot.route = Route.Mal;
        }

        private void Start()
        {
            Directory.CreateDirectory(outDir);
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            GameManager.PlayerRespawned += OnRespawned;
            StartCoroutine(UiHandler());
            StartCoroutine(Run());
        }

        private void OnDestroy() => GameManager.PlayerRespawned -= OnRespawned;

        private void OnRespawned()
        {
            caught = true;
            caughtCount++;
            Log("ATRAPADO (" + caughtCount + ") en " + Scene + " cerca de x=" + PlayerPos.x.ToString("0") + ": intentos " + Gm.Session.Lives);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            var keys = new List<Key>(held);
            var ended = new List<Key>();
            foreach (KeyValuePair<Key, int> p in pulses)
            {
                if (p.Value > 0) keys.Add(p.Key);
                else ended.Add(p.Key);
            }
            foreach (Key k in ended) pulses.Remove(k);
            foreach (Key k in new List<Key>(pulses.Keys)) pulses[k]--;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
        }

        // =====================================================================
        // Flujo general
        // =====================================================================
        private IEnumerator Run()
        {
            bool hadRecord = PlayerPrefs.HasKey(HighScore.Key);
            int previousRecord = PlayerPrefs.GetInt(HighScore.Key, 0);

            yield return new WaitForSecondsRealtime(2.5f); // ver el menú
            Shot("menu");
            Log("Inicio · ruta elegida: " + route);
            startReal = Time.realtimeSinceStartup;
            Gm.StartNewGame(); // = botón "Jugar"

            string lastScene = "";
            float sceneStart = 0f;
            while (!(Gm.State == GameState.Final && GameUI.Instance.Summary != null && SummaryOpen))
            {
                yield return WaitForControl();
                if (Gm.State == GameState.Final) break;
                string scene = Scene;
                if (scene != lastScene)
                {
                    if (lastScene.Length > 0) sceneTimes[lastScene] = Mathf.RoundToInt(Gm.Session.PlayTimeSeconds - sceneStart);
                    sceneStart = Gm.Session.PlayTimeSeconds;
                    lastScene = scene;
                    Log("Escena: " + scene + " · tiempo de partida " + GameSession.FormatTime(Gm.Session.PlayTimeSeconds));
                    Shot(scene + "_inicio");
                }
                caught = false;
                IEnumerator script = SceneScript(scene);
                if (script == null) { Log("ERROR: escena sin guion " + scene); break; }
                yield return script;
                // Si el guion terminó sin cambiar de escena (atrapado / game over), el bucle lo reanuda desde el punto de control.
                yield return null;
                if (Time.realtimeSinceStartup - startReal > 40f * 60f) { Log("ERROR: más de 40 minutos, se aborta"); break; }
            }

            while (!SummaryOpen && Time.realtimeSinceStartup - startReal < 45f * 60f) yield return null;
            sceneTimes[lastScene] = Mathf.RoundToInt(Gm.Session.PlayTimeSeconds - sceneStart);
            yield return new WaitForSecondsRealtime(1.5f);
            Shot("resumen_final");
            float total = Gm.Session.PlayTimeSeconds;
            Log("FIN · ruta " + route + " · tiempo de partida (reloj del juego) " + GameSession.FormatTime(total) +
                " · tiempo real " + GameSession.FormatTime(Time.realtimeSinceStartup - startReal) +
                " · puntaje " + Gm.Session.Score + " · detectado " + Gm.Session.Detections + " · atrapado " + caughtCount +
                " · game over " + gameOvers + " · atorado " + stuckEvents);
            foreach (KeyValuePair<string, int> st in sceneTimes) Log("   " + st.Key + ": " + GameSession.FormatTime(st.Value));
            yield return new WaitForSecondsRealtime(3f); // leer el resumen

            if (hadRecord) PlayerPrefs.SetInt(HighScore.Key, previousRecord);
            else PlayerPrefs.DeleteKey(HighScore.Key);
            PlayerPrefs.Save();
            Application.Quit();
        }

        private IEnumerator SceneScript(string scene)
        {
            switch (scene)
            {
                case SceneNames.Cuarto: return Cuarto();
                case SceneNames.Barrio: return Barrio();
                case SceneNames.Encrucijada: return Encrucijada();
                case SceneNames.RutaBien: return RutaBien();
                case SceneNames.RutaMal: return RutaMal();
                case SceneNames.Spot: return Spot();
                default: return null;
            }
        }

        // =====================================================================
        // Guiones por escena (lo que haría un jugador que juega por primera vez)
        // =====================================================================
        private IEnumerator Cuarto()
        {
            yield return Interact("Tomar audífonos", FindInteractable("Tomar audífonos"));
            yield return Interact("Ver foto", FindByName("Grafiti_Foto"));
            yield return Interact("Revisar celular", FindInteractable("Revisar celular"));
            yield return Exit(new Vector3(8.5f, 1f, 0f));
        }

        private IEnumerator Barrio()
        {
            var steps = new List<Step>
            {
                Step.Read(FindByName("Grafiti_NoEsSalida")),
                Step.Pick(FindByName("Bateria_01")),
                // Asalto: corre hasta perderlo
                Step.Go(new Vector3(27f, 1f, 3f)),
                Step.Run(new Vector3(35f, 1f, 5f)), // el asaltante está junto al contenedor: rodearlo por la otra acera
                Step.Run(new Vector3(50f, 1f, 5f)),
                Step.Run(new Vector3(57f, 1f, 0f)),
                // Sigilo con patrullas: agachado, esperando el momento
                Step.Sneak(new Vector3(64f, 1f, 0f)),
                Step.Sneak(new Vector3(76f, 1f, -2.3f)),
                Step.SneakPick(FindByName("Bateria_02")),
                Step.Sneak(new Vector3(91f, 1f, 2.3f)),
                Step.Sneak(new Vector3(97.5f, 1f, 0f)),
                Step.Read(FindByName("Grafiti_TuVida")),
                Step.Pick(FindByName("Bateria_03")),
                Step.Talk("Tocar la puerta", FindInteractable("Tocar la puerta")),
                Step.Exit(new Vector3(119f, 1f, -5f)),
            };
            yield return RunSteps(steps);
        }

        private IEnumerator Encrucijada()
        {
            yield return Interact("Leer", FindByName("Grafiti_Necesitas"));
            yield return PickUp(FindByName("Bateria_04"));
            yield return Interact("Hablar con Orlando", FindInteractable("Hablar con Orlando"));
            // La decisión la contesta UiHandler; después la escena cambia sola.
            float limit = Time.realtimeSinceStartup + 30f;
            while (Scene == SceneNames.Encrucijada && Time.realtimeSinceStartup < limit) yield return null;
        }

        private IEnumerator RutaBien()
        {
            var steps = new List<Step>
            {
                Step.Read(FindByName("Grafiti_NoEsSalida")),
                Step.Talk("Hablar con tu novia", FindInteractable("Hablar con tu novia")),
                Step.Pick(FindByName("Bateria_05")),
                Step.Read(FindByName("Grafiti_PideAyuda")),
                Step.Talk("Hablar con tu amigo", FindInteractable("Hablar con tu amigo")),
                Step.Pick(FindByName("Bateria_06")),
                Step.Read(FindByName("Grafiti_LosTuyos")),
                Step.Exit(new Vector3(68f, 1f, 0f)),
            };
            yield return RunSteps(steps);
        }

        private IEnumerator RutaMal()
        {
            var steps = new List<Step>
            {
                Step.Go(new Vector3(17f, 1f, 0f)), // llegada al punto: empieza la redada (diálogo)
                Step.Sneak(new Vector3(24f, 1f, 0f)),
                Step.Sneak(new Vector3(33f, 1f, -1f)),
                Step.SneakPick(FindByName("Bateria_07")),
                Step.Sneak(new Vector3(50f, 1f, -2.5f)),
                Step.Sneak(new Vector3(60.5f, 1f, -0.5f)),
                Step.Lock(FindByName("Porton")),
                Step.Read(FindByName("Grafiti_Dosis")),
                Step.Go(new Vector3(87.5f, 1f, 0f)), // casa de la novia: revelación
                Step.Run(new Vector3(129f, 1f, 0f)), // huida al Spot
            };
            yield return RunSteps(steps);
        }

        private IEnumerator Spot()
        {
            yield return GoTo(new Vector3(0f, 1f, 5f), Mode.Walk, 0.8f);
            float limit = Time.realtimeSinceStartup + 120f;
            while (Gm.State != GameState.Final && Time.realtimeSinceStartup < limit) yield return null;
            while (!SummaryOpen && Time.realtimeSinceStartup < limit) yield return null;
        }

        // =====================================================================
        // Pasos con reanudación tras ser atrapado
        // =====================================================================
        private enum Mode { Walk, Run, Sneak }

        private sealed class Step
        {
            public string kind;
            public Vector3 pos;
            public Transform target;
            public string prompt;
            public Mode mode = Mode.Walk;
            public bool done;

            public float X => target != null ? target.position.x : pos.x;
            public static Step Go(Vector3 p) => new Step { kind = "go", pos = p };
            public static Step Run(Vector3 p) => new Step { kind = "go", pos = p, mode = Mode.Run };
            public static Step Sneak(Vector3 p) => new Step { kind = "go", pos = p, mode = Mode.Sneak };
            public static Step Exit(Vector3 p) => new Step { kind = "exit", pos = p };
            public static Step Read(Transform t) => new Step { kind = "talk", target = t, prompt = "Leer" };
            public static Step Talk(string prompt, Transform t) => new Step { kind = "talk", target = t, prompt = prompt };
            public static Step Pick(Transform t) => new Step { kind = "pick", target = t };
            public static Step SneakPick(Transform t) => new Step { kind = "pick", target = t, mode = Mode.Sneak };
            public static Step Lock(Transform t) => new Step { kind = "lock", target = t };
        }

        private IEnumerator RunSteps(List<Step> steps)
        {
            string scene = Scene;
            int attempts = 0;
            while (Scene == scene && attempts < 12)
            {
                attempts++;
                caught = false;
                foreach (Step s in steps)
                {
                    if (Scene != scene) yield break;
                    if (s.done) continue;
                    // Tras reaparecer en un punto de control no se regresa por lo que quedó atrás.
                    if (attempts > 1 && s.kind == "go" && s.X < PlayerPos.x - 1f) continue;
                    yield return DoStep(s);
                    if (caught || Gm.State == GameState.GameOver) break;
                    if (s.kind != "go") s.done = true;
                }
                if (Gm.State == GameState.GameOver)
                {
                    yield return WaitForControl();
                    foreach (Step s in steps) s.done = false; // el nivel se reinició
                }
                else if (!caught) yield break;
                yield return WaitForControl();
            }
        }

        private IEnumerator DoStep(Step s)
        {
            switch (s.kind)
            {
                case "go": yield return GoTo(s.pos, s.mode, 0.7f); break;
                case "exit": yield return Exit(s.pos); break;
                case "talk": yield return Interact(s.prompt, s.target); break;
                case "pick": yield return PickUp(s.target, s.mode); break;
                case "lock":
                    // Si se resbala la ganzúa, se vuelve a intentar (como haría cualquiera).
                    LockedGate gate = s.target != null ? s.target.GetComponent<LockedGate>() : null;
                    for (int i = 0; i < 6 && gate != null && gate.CanInteract && !caught; i++)
                    {
                        if (i > 0) { Log("La ganzúa se resbaló; otro intento"); yield return new WaitForSecondsRealtime(1.5f); }
                        yield return Interact("Forzar cerradura", s.target);
                        yield return WaitForControl();
                    }
                    if (gate != null && gate.CanInteract) Log("PROBLEMA: el portón sigue cerrado");
                    else Log("Portón abierto");
                    break;
            }
        }

        // =====================================================================
        // Acciones básicas
        // =====================================================================
        private IEnumerator Exit(Vector3 exit)
        {
            string scene = Scene;
            yield return GoTo(exit, Mode.Walk, 0.3f);
            float limit = Time.realtimeSinceStartup + 6f;
            while (Scene == scene && !Gm.IsLoading && Time.realtimeSinceStartup < limit)
            {
                yield return GoTo(exit + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)), Mode.Walk, 0.3f);
            }
            if (Scene == scene && !Gm.IsLoading) Log("PROBLEMA: no se pudo salir de " + scene + " por " + exit);
            while (Gm.IsLoading) yield return null;
        }

        private IEnumerator PickUp(Transform pickup, Mode mode = Mode.Walk)
        {
            if (pickup == null || !pickup.gameObject.activeInHierarchy) yield break;
            int before = Gm.Session.PickupsCollected;
            string pickupName = pickup.name;
            yield return GoTo(pickup.position, mode, 0.25f);
            if (caught) yield break;
            if (Gm.Session.PickupsCollected == before) Log("PROBLEMA: no se recogió " + pickupName);
            else Log("Batería recogida " + pickupName + " · batería " + Gm.Session.Battery.ToString("0.0") + "%");
        }

        private IEnumerator Interact(string prompt, Transform target)
        {
            if (target == null) { Log("PROBLEMA: no existe el objeto para '" + prompt + "'"); yield break; }
            string scene = Scene;
            string targetName = target.name;
            for (int tries = 0; tries < 4 && Scene == scene; tries++)
            {
                Vector3 stand = StandPoint(target);
                string wanted = prompt;
                yield return GoTo(stand, Mode.Walk, 0.35f, () => PromptMatches(wanted));
                if (caught || Gm.State == GameState.GameOver) yield break;
                yield return Face(target.position);
                yield return new WaitForSecondsRealtime(0.25f);
                if (target == null) yield break;
                string p = PromptText;
                if (PromptMatches(prompt))
                {
                    Press(Key.E);
                    yield return new WaitForSecondsRealtime(0.3f);
                    yield return WaitForControl();
                    Log("Interacción: " + (p.Length > 0 ? p : prompt) + " (" + targetName + ")");
                    yield break;
                }
                // Probar desde otro lado
                if (target == null) yield break;
                yield return GoTo(target.position + UnityEngine.Random.insideUnitSphere * 1.2f, Mode.Walk, 0.3f);
            }
            if (Scene != scene) yield break;
            Log("PROBLEMA: no apareció el aviso '" + prompt + "' junto a " + targetName + " (aviso: '" + PromptText + "')");
        }

        private static bool PromptMatches(string prompt)
        {
            string p = PromptText;
            return p.Length > 0 && (prompt.Length == 0 || p.Contains(prompt)) && !p.Contains("Esconderse") && !p.Contains("Salir del");
        }

        private IEnumerator Face(Vector3 point)
        {
            // Un toque de tecla hacia el objeto (el personaje voltea; no hace falta para interactuar, pero es lo natural).
            yield return null;
        }

        /// <summary>Punto alcanzable del NavMesh más cercano al objeto (los grafitis están en muros).</summary>
        private static Vector3 StandPoint(Transform target)
        {
            Vector3 p = target.position;
            p.y = 1f;
            for (float r = 0.5f; r <= 3f; r += 0.5f)
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, r, NavMesh.AllAreas))
                    return hit.position;
            return p;
        }

        /// <summary>
        /// Camina hacia el punto siguiendo el NavMesh con WASD. En modo sigilo va agachado, espera si el siguiente
        /// tramo cae en un cono de visión o junto a un policía, y si lo empiezan a ver se esconde o sale corriendo.
        /// </summary>
        private IEnumerator GoTo(Vector3 destination, Mode mode, float tolerance, Func<bool> stopWhen = null)
        {
            int stuckHere = 0;
            string scene = Scene;
            // Si el punto cae dentro de un obstáculo (auto, muro), ir al punto alcanzable más cercano.
            if (NavMesh.SamplePosition(destination, out NavMeshHit reach, 3f, NavMesh.AllAreas))
            {
                Vector3 r = reach.position;
                r.y = destination.y;
                if (Flat(r - destination).magnitude > tolerance) destination = r;
            }
            float start = Time.realtimeSinceStartup;
            float lastProgressTime = start, waitedSince = -1f;
            float bestDistance = float.MaxValue;
            var path = new NavMeshPath();
            int corner = 1;
            float replanAt = 0f;
            Vector3[] corners = null;

            while (Scene == scene && !caught && Gm.State != GameState.GameOver && Gm.State != GameState.Final)
            {
                if (!Gm.CanPlayerAct)
                {
                    ReleaseMove();
                    yield return WaitForControl();
                    if (Scene != scene || caught) break;
                    replanAt = 0f;
                    continue;
                }

                if (stopWhen != null && stopWhen()) break;
                Vector3 pos = PlayerPos;
                Vector3 flatTo = destination - pos;
                flatTo.y = 0f;
                if (flatTo.magnitude <= tolerance) break;

                if (Time.realtimeSinceStartup >= replanAt)
                {
                    replanAt = Time.realtimeSinceStartup + 0.5f;
                    Vector3 from = pos, to = destination;
                    if (NavMesh.SamplePosition(pos, out NavMeshHit a, 2f, NavMesh.AllAreas)) from = a.position;
                    if (NavMesh.SamplePosition(destination, out NavMeshHit b, 3f, NavMesh.AllAreas)) to = b.position;
                    corners = NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) && path.corners.Length > 1
                        ? path.corners
                        : new[] { pos, destination };
                    corner = 1;
                }
                while (corner < corners.Length - 1 && Flat(corners[corner] - pos).magnitude < 0.45f) corner++;
                Vector3 dir = Flat(corners[corner] - pos);
                if (corner == corners.Length - 1) dir = Flat(destination - pos);
                dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero;

                bool run = mode == Mode.Run;
                bool crouch = mode == Mode.Sneak;

                if (mode == Mode.Sneak || ThreatDetector.MaxSuspicion01 > 0f)
                {
                    float suspicion = ThreatDetector.MaxSuspicion01;
                    if (Gm.Session != null && PlayerStealth.Current != null && PlayerStealth.Current.IsHidden)
                    {
                        // Escondido: salir cuando no haya nadie cerca.
                        ReleaseMove();
                        if (Danger(pos, 6.5f) == 0f && Time.realtimeSinceStartup - waitedSince > 2.5f)
                        {
                            Press(Key.E);
                            Log("Sale del contenedor");
                            yield return new WaitForSecondsRealtime(0.4f);
                        }
                        yield return null;
                        continue;
                    }
                    if (suspicion > 0.15f)
                    {
                        // Me están viendo: contenedor cerca → esconderse; si no, correr para salir del cono.
                        HidingSpot spot = NearestHidingSpot(pos, 2.2f);
                        if (spot != null && PromptText.Contains("Esconderse"))
                        {
                            ReleaseMove();
                            Press(Key.E);
                            waitedSince = Time.realtimeSinceStartup;
                            Log("Se esconde en " + spot.name + " (sospecha " + suspicion.ToString("0.00") + ")");
                            yield return new WaitForSecondsRealtime(0.3f);
                            continue;
                        }
                        run = true;
                        crouch = false;
                    }
                    else if (dir != Vector3.zero && Danger(pos + dir * 2.2f, 1.5f) > 0f && Danger(pos, 1.5f) == 0f)
                    {
                        // El siguiente tramo está vigilado: esperar a que el policía o el foco se alejen.
                        if (waitedSince < 0f) waitedSince = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - waitedSince < 20f)
                        {
                            ReleaseMove();
                            SetCrouch(true);
                            lastProgressTime = Time.realtimeSinceStartup;
                            yield return null;
                            continue;
                        }
                    }
                    else waitedSince = -1f;
                }

                SetCrouch(crouch);
                SetMove(dir, run);

                float d = flatTo.magnitude;
                if (d < bestDistance - 0.25f)
                {
                    bestDistance = d;
                    lastProgressTime = Time.realtimeSinceStartup;
                }
                else if (Time.realtimeSinceStartup - lastProgressTime > 2.5f)
                {
                    stuckEvents++;
                    if (++stuckHere > 5) { Log("PROBLEMA: atorado 6 veces yendo a " + Fmt(destination) + " en " + scene); break; }
                    Log("ATORADO en " + scene + " en " + Fmt(pos) + " yendo a " + Fmt(destination));
                    // Rodeo: un paso lateral y recalcular.
                    Vector3 side = Vector3.Cross(Vector3.up, dir == Vector3.zero ? Vector3.forward : dir) * (UnityEngine.Random.value < 0.5f ? 1f : -1f);
                    SetMove(side, false);
                    yield return new WaitForSecondsRealtime(0.5f);
                    replanAt = 0f;
                    lastProgressTime = Time.realtimeSinceStartup;
                    bestDistance = float.MaxValue;
                }
                if (Time.realtimeSinceStartup - start > 90f)
                {
                    Log("PROBLEMA: 90 s sin llegar a " + Fmt(destination) + " en " + scene + " (posición " + Fmt(pos) + ")");
                    break;
                }
                yield return null;
            }
            ReleaseMove();
        }

        /// <summary>0 si el punto está fuera de todo cono, cercanía o foco (con margen); &gt;0 si es peligroso.</summary>
        private static float Danger(Vector3 point, float margin)
        {
            float danger = 0f;
            PlayerStealth player = PlayerStealth.Current;
            float mult = player != null ? player.DetectionRangeMultiplier : 1f;
            foreach (PoliceVisionCone cop in FindObjectsByType<PoliceVisionCone>(FindObjectsSortMode.None))
            {
                Vector3 to = Flat(point - cop.transform.position);
                float dist = to.magnitude;
                if (dist < cop.CurrentProximityRadius + margin) { danger += 1f; continue; }
                if (dist < 7f * mult + margin && Vector3.Angle(cop.transform.forward, to) < 35f + 20f) danger += 1f;
            }
            foreach (SearchlightDetector light in FindObjectsByType<SearchlightDetector>(FindObjectsSortMode.None))
                if (Flat(point - light.transform.position).magnitude < 3f + margin) danger += 1f;
            return danger;
        }

        private static HidingSpot NearestHidingSpot(Vector3 pos, float radius)
        {
            HidingSpot best = null;
            float bestD = radius;
            foreach (HidingSpot h in FindObjectsByType<HidingSpot>(FindObjectsSortMode.None))
            {
                float d = Flat(h.transform.position - pos).magnitude;
                if (d < bestD) { bestD = d; best = h; }
            }
            return best;
        }

        // =====================================================================
        // UI: diálogos, decisión, minijuegos, Game Over
        // =====================================================================
        private IEnumerator UiHandler()
        {
            while (true)
            {
                GameUI ui = GameUI.Instance;
                if (ui == null || Gm == null) { yield return null; continue; }

                if (ui.Dialogue.IsOpen && !Gm.IsLoading)
                {
                    // Leer como una persona: esperar a que termine de escribirse y darle tiempo de lectura.
                    string text = DialogueText(ui.Dialogue);
                    float limit = Time.realtimeSinceStartup + 10f;
                    while (ui.Dialogue.IsTyping && Time.realtimeSinceStartup < limit) yield return null;
                    yield return new WaitForSecondsRealtime(0.8f + text.Length / 18f);
                    if (ui.Dialogue.IsOpen && DialogueText(ui.Dialogue) == text)
                    {
                        Press(Key.E);
                        yield return new WaitForSecondsRealtime(0.15f);
                    }
                    continue;
                }

                if (DecisionOpen)
                {
                    yield return new WaitForSecondsRealtime(4f); // pensar la decisión
                    Shot("decision");
                    Press(route == Route.Bien ? Key.Digit2 : Key.Digit1); // 1 = Seguir buscando, 2 = Ir con mi novia y mi amigo
                    Log("Decisión: " + (route == Route.Bien ? "2 · Ir con mi novia y mi amigo" : "1 · Seguir buscando"));
                    yield return new WaitForSecondsRealtime(1f);
                    continue;
                }

                if (ui.Minigame.IsOpen)
                {
                    yield return Minigame(ui.Minigame);
                    continue;
                }

                if (Gm.State == GameState.GameOver && GameOverOpen)
                {
                    gameOvers++;
                    Log("GAME OVER (" + gameOvers + ") en " + Scene + " · se reintenta el nivel");
                    Shot("game_over_" + gameOvers);
                    yield return new WaitForSecondsRealtime(2.5f);
                    Press(Key.Enter); // "Reintentar nivel" está seleccionado
                    yield return new WaitForSecondsRealtime(1.5f);
                    if (Gm.State == GameState.GameOver) Gm.RetryLevel();
                    while (Gm.IsLoading || Gm.State == GameState.GameOver) yield return null;
                    continue;
                }
                yield return null;
            }
        }

        private IEnumerator Minigame(MinigameManager mg)
        {
            yield return new WaitForSecondsRealtime(1.2f); // leer instrucciones
            FieldInfo modeField = Field(mg, "mode");
            string mode = modeField != null ? modeField.GetValue(mg).ToString() : "";
            Log("Minijuego: " + mode);
            Shot("minijuego_" + mode);
            float limit = Time.realtimeSinceStartup + 60f;
            while (mg.IsOpen && Time.realtimeSinceStartup < limit)
            {
                if (mode.Contains("Lock"))
                {
                    float needle = (float)Field(mg, "needlePos").GetValue(mg);
                    float center = (float)Field(mg, "zoneCenter").GetValue(mg);
                    float width = (float)Field(mg, "zoneWidth").GetValue(mg);
                    float speed = (float)Field(mg, "needleSpeed").GetValue(mg);
                    // Reacción humana (~0.1 s): presiona cuando la aguja va a entrar al centro de la zona.
                    float predicted = needle + speed * 0.035f;
                    if (Mathf.Abs(predicted - center) < width * 0.3f)
                    {
                        Press(Key.Space);
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                    yield return null;
                }
                else
                {
                    Press(Key.Space);
                    yield return new WaitForSecondsRealtime(0.16f); // ~6 pulsaciones por segundo
                }
            }
            yield return new WaitForSecondsRealtime(0.5f);
        }

        // =====================================================================
        // Utilidades
        // =====================================================================
        private static GameManager Gm => GameManager.Instance;
        private static string Scene => SceneManager.GetActiveScene().name;
        private static Vector3 PlayerPos => PlayerStealth.Current != null ? PlayerStealth.Current.transform.position : Vector3.zero;
        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        private static string Fmt(Vector3 v) => "(" + v.x.ToString("0.0") + ", " + v.z.ToString("0.0") + ")";

        private IEnumerator WaitForControl()
        {
            float limit = Time.realtimeSinceStartup + 120f;
            yield return null; // nunca regresar en el mismo frame (evita ciclos sin espera)
            while (Time.realtimeSinceStartup < limit)
            {
                if (Gm.State == GameState.Final) yield break;
                if (Gm.CanPlayerAct && !Gm.IsLoading && !GameUI.Instance.Dialogue.IsOpen && PlayerStealth.Current != null) yield break;
                yield return null;
            }
            Log("PROBLEMA: 2 minutos sin control del jugador (estado " + Gm.State + ")");
        }

        private void SetMove(Vector3 dir, bool run)
        {
            held.Remove(Key.W); held.Remove(Key.A); held.Remove(Key.S); held.Remove(Key.D); held.Remove(Key.LeftShift);
            if (dir == Vector3.zero) return;
            // 8 direcciones, como con el teclado.
            if (dir.z > 0.38f) held.Add(Key.W);
            if (dir.z < -0.38f) held.Add(Key.S);
            if (dir.x > 0.38f) held.Add(Key.D);
            if (dir.x < -0.38f) held.Add(Key.A);
            if (run) held.Add(Key.LeftShift);
        }

        private void ReleaseMove() => SetMove(Vector3.zero, false);

        private void SetCrouch(bool crouch)
        {
            PlayerStealth p = PlayerStealth.Current;
            if (p == null || p.Movement == null || p.Movement.IsCrouching == crouch || pulses.ContainsKey(Key.C)) return;
            Press(Key.C);
        }

        private void Press(Key key) => pulses[key] = 3;

        private static Transform FindByName(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.transform : null;
        }

        private static Transform FindInteractable(string prompt)
        {
            foreach (NarrativeInteractable n in FindObjectsByType<NarrativeInteractable>(FindObjectsSortMode.None))
                if (n.Prompt == prompt) return n.transform;
            return null;
        }

        private static FieldInfo Field(object o, string name) =>
            o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static string PromptText
        {
            get
            {
                PhoneUIController hud = GameUI.Instance != null ? GameUI.Instance.Hud : null;
                if (hud == null) return "";
                var t = Field(hud, "promptText")?.GetValue(hud) as Text;
                return t != null ? t.text : "";
            }
        }

        private static string DialogueText(DialogueBox box)
        {
            PropertyInfo p = box.GetType().GetProperty("CurrentText", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            try { return p != null ? (p.GetValue(box) as string ?? "") : ""; }
            catch (TargetInvocationException) { return ""; }
        }

        private static bool PanelOpen(Component panel)
        {
            if (panel == null) return false;
            var root = Field(panel, "root")?.GetValue(panel) as GameObject;
            return root != null && root.activeInHierarchy;
        }

        private static bool SummaryOpen => PanelOpen(GameUI.Instance.Summary);
        private static bool GameOverOpen => PanelOpen(GameUI.Instance.GameOver);
        private static bool DecisionOpen => PanelOpen(GameUI.Instance.Decision);

        private void Shot(string name)
        {
            shotIndex++;
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, shotIndex.ToString("00") + "_" + name + ".png"));
        }

        private void Log(string message)
        {
            string line = "[" + GameSession.FormatTime(Gm != null && Gm.Session != null ? Gm.Session.PlayTimeSeconds : 0f) + "] " + message;
            Debug.Log("[GTP-Jugar] " + line);
            log.AppendLine(line);
            try { File.WriteAllText(Path.Combine(outDir, "bitacora_partida.txt"), log.ToString()); }
            catch (IOException) { }
        }
    }
}
