using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace GTP
{
    /// <summary>
    /// Recorrido automático de capturas para el manual de usuario, el diseño de empaque y la página de la tienda
    /// (Parte 2: SA 1.2, 1.3 y 1.5). Solo existe si el ejecutable se lanza con <c>-gtpCapturas</c>; en una partida
    /// normal no hace nada. Recorre todas las escenas y los dos finales usando el flujo real del juego
    /// (los diálogos y minijuegos avanzan simulando teclas con el Input System) y guarda un PNG por momento.
    /// Uso: <c>"GTP QroCITY stories.exe" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -gtpCapturas -gtpCapturasOut C:\carpeta</c>
    /// </summary>
    public sealed class CaptureTour : MonoBehaviour
    {
        private string outDir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-gtpCapturas") < 0) return;
            var go = new GameObject("CaptureTour");
            DontDestroyOnLoad(go);
            var tour = go.AddComponent<CaptureTour>();
            int outIndex = System.Array.IndexOf(args, "-gtpCapturasOut");
            tour.outDir = outIndex >= 0 && outIndex + 1 < args.Length
                ? args[outIndex + 1]
                : Path.Combine(Application.persistentDataPath, "capturas");
        }

        private void Start()
        {
            Directory.CreateDirectory(outDir);
            Application.runInBackground = true;
            // La ventana lanzada por script puede no tener el foco: sin esto el Input System descarta las teclas simuladas.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            GameManager gm = GameManager.Instance;
            bool hadRecord = PlayerPrefs.HasKey(HighScore.Key);
            int previousRecord = PlayerPrefs.GetInt(HighScore.Key, 0);

            // Menú
            yield return Wait(1.5f);
            yield return Shot("01_menu");

            // Cuarto: diálogo de inicio (plano cercano de Cinemachine) y exploración con el HUD del celular
            gm.StartNewGame();
            yield return Wait(1.6f);
            yield return Shot("02_cuarto_dialogo");
            SkipDialogue();
            gm.DebugInvulnerable = true;
            Teleport(new Vector3(3.4f, 1f, 2.2f));
            yield return Wait(1.4f);
            yield return Shot("03_cuarto_celular");

            // Barrio: asalto y sigilo con patrullas
            yield return LoadLevel(SceneNames.Barrio);
            gm.DebugInvulnerable = true;
            Teleport(new Vector3(37.5f, 1f, -1f));
            yield return Wait(0.9f);
            yield return Shot("04_barrio_asalto");
            Teleport(new Vector3(69f, 1f, -2.5f));
            yield return Wait(1.4f);
            yield return Shot("05_barrio_sigilo");

            // Encrucijada: decisión
            yield return LoadLevel(SceneNames.Encrucijada);
            Teleport(new Vector3(0f, 1f, 2.6f));
            yield return Wait(0.8f);
            FindAnyObjectByType<BranchingManager>()?.OpenDecision();
            yield return Wait(1.4f);
            yield return Shot("06_encrucijada_decision");
            GameUI.Instance.Decision.Hide();
            gm.SetState(GameState.Exploracion);

            // Ruta del Bien: el parque con la novia y el amigo
            yield return LoadLevel(SceneNames.RutaBien);
            Teleport(new Vector3(18.5f, 1f, 3.6f));
            yield return Wait(1.2f);
            yield return Shot("07_rutabien_novia");
            foreach (CompanionFollower follower in FindObjectsByType<CompanionFollower>(FindObjectsSortMode.None))
                follower.StartFollowing();
            Teleport(new Vector3(46f, 1f, -1f));
            yield return Wait(2.5f);
            yield return Shot("08_rutabien_juntos");

            // Ruta del Mal: redada, ganzúa, revelación
            yield return LoadLevel(SceneNames.RutaMal);
            gm.DebugInvulnerable = true;
            ActivateRaid();
            Teleport(new Vector3(33f, 1f, -2.5f));
            yield return Wait(1.6f);
            yield return Shot("09_rutamal_redada");
            GameUI.Instance.Minigame.StartLockpick(null);
            yield return Wait(0.9f);
            yield return Shot("10_rutamal_ganzua");
            GameUI.Instance.Minigame.Hide();
            gm.SetState(GameState.Exploracion);
            Teleport(new Vector3(84f, 1f, 0f));
            yield return Wait(0.8f);
            NarrativeSequence reveal = FindByName<NarrativeSequence>("Narrativa_Revelacion");
            if (reveal != null) reveal.Play();
            yield return Wait(0.3f);
            yield return Press(Key.E);
            yield return Wait(1.2f);
            yield return Shot("11_rutamal_revelacion");
            SkipDialogue();

            // Game Over (pantalla real; motivo de la batería agotada)
            gm.DebugInvulnerable = false;
            gm.TriggerGameOver("Tu celular se apagó. Sin mapa ni forma de pedir ayuda, la noche te gana.");
            yield return Wait(0.8f);
            yield return Shot("12_game_over");

            // Final del Bien
            yield return Ending(Route.Bien);
            // Final del Mal
            yield return Ending(Route.Mal);

            if (hadRecord) PlayerPrefs.SetInt(HighScore.Key, previousRecord);
            else PlayerPrefs.DeleteKey(HighScore.Key);
            PlayerPrefs.Save();
            Debug.Log("[GTP] CaptureTour terminado: " + outDir);
            Application.Quit();
        }

        private IEnumerator Ending(Route route)
        {
            GameManager gm = GameManager.Instance;
            gm.StartNewGame();
            yield return Wait(0.5f);
            gm.Session.TryChooseRoute(route);
            yield return LoadLevel(SceneNames.Spot);
            Teleport(new Vector3(0f, 1f, 2f));
            yield return Wait(0.5f);
            FindAnyObjectByType<EndingController>().Begin();
            yield return Wait(1.4f);

            if (route == Route.Bien)
            {
                yield return Shot("13_final_bien_dialogo");
                for (int i = 0; i < 4; i++) yield return Press(Key.E);
                yield return Wait(1.6f);
                yield return Shot("14_final_bien_amanecer");
                yield return Wait(1.5f);
                yield return Shot("15_final_bien_resumen");
            }
            else
            {
                for (int i = 0; i < 2; i++) yield return Press(Key.E);
                yield return Wait(0.6f);
                for (int i = 0; i < 4; i++) yield return Press(Key.Space);
                yield return Shot("16_final_mal_encendedor");
                for (int i = 0; i < 14; i++) yield return Press(Key.Space);
                yield return Wait(2.2f);
                yield return Shot("17_final_mal_efecto");
                yield return Wait(5f);
                yield return Shot("18_final_mal_amanecer");
                for (int i = 0; i < 3; i++) yield return Press(Key.E);
                yield return Wait(0.8f);
                yield return Shot("19_final_mal_resumen");
            }
            GameUI.Instance.HideAllOverlays();
        }

        // ---------------- Utilidades ----------------
        private static IEnumerator LoadLevel(string scene)
        {
            GameManager.Instance.LoadLevel(scene);
            yield return null;
            yield return null;
            SkipDialogue();
            GameManager.Instance.DebugInvulnerable = true;
            yield return null;
        }

        private static void SkipDialogue()
        {
            GameUI.Instance.Dialogue.Hide();
            if (GameManager.Instance.State == GameState.Narrativa)
                GameManager.Instance.SetState(GameState.Exploracion);
        }

        private static void Teleport(Vector3 position)
        {
            if (PlayerStealth.Current != null) PlayerStealth.Current.Movement.Teleport(position);
        }

        private static void ActivateRaid()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == "Redada") root.SetActive(true);
        }

        private static T FindByName<T>(string objectName) where T : Component
        {
            foreach (T candidate in FindObjectsByType<T>(FindObjectsSortMode.None))
                if (candidate.name == objectName) return candidate;
            return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        /// <summary>Simula pulsar y soltar una tecla (el juego la recibe como si fuera el jugador).</summary>
        private static IEnumerator Press(Key key)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) yield break;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private IEnumerator Shot(string fileName)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, fileName + ".png"));
            yield return null;
        }
    }
}
