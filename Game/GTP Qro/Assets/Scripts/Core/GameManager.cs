using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GTP
{
    /// <summary>
    /// Punto de coordinación global (Singleton persistente). Coordina estados, carga de escenas,
    /// pausa, intentos y Game Over. No contiene lógica de jugador, NPC, UI ni narrativa:
    /// cada sistema conserva su propia responsabilidad y se comunica por eventos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>El jugador perdió un intento y debe volver al punto de control.</summary>
        public static event Action PlayerRespawned;
        public event Action<GameState> StateChanged;

        public GameConfig Config { get; private set; }
        public GameSession Session { get; private set; }
        public GameState State { get; private set; } = GameState.Menu;
        public int LastStateChangeFrame { get; private set; } = -1;
        // Durante una transición de escena nadie puede atraparte (la pantalla está cubierta o abriéndose).
        public bool IsInvulnerable => DebugInvulnerable || Time.time < invulnerableUntil || SceneTransition.IsBusy;
        /// <summary>Hay un cambio de escena en curso (iris cerrándose, cargando o abriéndose).</summary>
        public bool IsLoading => SceneTransition.IsBusy;
        /// <summary>Solo para la sonda de rendimiento (PerfProbe) y pruebas: el jugador no pierde intentos.</summary>
        public bool DebugInvulnerable { get; set; }
        public bool CanPlayerAct => State == GameState.Exploracion && Time.frameCount != LastStateChangeFrame && !SceneTransition.BlocksInput;

        private float invulnerableUntil;
        private GameState stateBeforePause;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var root = new GameObject("GameManager");
            root.AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Config = GameConfig.LoadOrDefault();
            NewSession();
            GameUI.Create(transform, Session);
            gameObject.AddComponent<FeedbackFX>();
            gameObject.AddComponent<GameAudio>(); // efectos de sonido
            gameObject.AddComponent<GameMusic>(); // beats de fondo (empiezan con audífonos + celular)
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Cursor.visible = true;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        private bool sceneHandled;

        private void Start()
        {
            // Respaldo: permite dar Play directamente en cualquier escena aunque sceneLoaded no se haya recibido.
            if (!sceneHandled)
                OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && Time.frameCount != LastStateChangeFrame && !SceneTransition.IsBusy)
            {
                if (State == GameState.Exploracion) Pause();
                else if (State == GameState.Pausa) Resume();
            }

            if (State == GameState.Exploracion)
                Session.DrainBattery(Config.batteryDrainPerMinute / 60f * Time.deltaTime);

            // Duración de la partida (diálogos, minijuegos y Game Over cuentan; menú y pausa no).
            if (State != GameState.Menu && State != GameState.Pausa)
                Session.AddPlayTime(Time.unscaledDeltaTime);
        }

        // ---------------- Sesión ----------------
        private void NewSession()
        {
            if (Session != null)
                Session.BatteryDepleted -= OnBatteryDepleted;
            Session = new GameSession(Config.startLives, Config.startBattery);
            Session.BatteryDepleted += OnBatteryDepleted;
            GameUI.Instance?.BindSession(Session);
        }

        private void OnBatteryDepleted()
        {
            TriggerGameOver("Tu celular se apagó. Sin mapa ni forma de pedir ayuda, la noche te gana.");
        }

        // ---------------- Estados ----------------
        public void SetState(GameState newState)
        {
            if (State == newState) return;
            State = newState;
            LastStateChangeFrame = Time.frameCount;
            Time.timeScale = newState == GameState.Exploracion || newState == GameState.Menu || newState == GameState.Final ? 1f : 0f;
            // El cursor solo estorba al explorar (error E-21); en menús, diálogos y decisiones se necesita.
            Cursor.visible = newState != GameState.Exploracion;
            StateChanged?.Invoke(newState);
        }

        public void Pause()
        {
            stateBeforePause = State;
            SetState(GameState.Pausa);
            GameUI.Instance.Pause.Show();
        }

        public void Resume()
        {
            GameUI.Instance.Pause.Hide();
            SetState(stateBeforePause == GameState.Pausa ? GameState.Exploracion : stateBeforePause);
        }

        // ---------------- Intentos / Game Over ----------------
        /// <summary>Una amenaza atrapó o detectó al jugador (cono, foco, asaltante, persecución).</summary>
        public void ReportPlayerCaught(string reason)
        {
            if (State != GameState.Exploracion || IsInvulnerable) return;

            Session.AddScore(-Config.detectionPenalty);
            // Canal SO: efectos (sacudida de cámara, partículas, viñeta) escuchan sin conocer al GameManager.
            GameEvents.PlayerCaught.Raise(PlayerStealth.Current != null ? PlayerStealth.Current.transform.position : Vector3.zero);
            bool hasLivesLeft = Session.LoseLife();
            if (!hasLivesLeft)
            {
                TriggerGameOver(reason);
                return;
            }

            invulnerableUntil = Time.time + Config.invulnerabilityAfterRespawn;
            GameUI.Instance.Hud.ShowThought(reason + "  (-1 intento)", 3f);
            PlayerRespawned?.Invoke();
        }

        public void TriggerGameOver(string reason)
        {
            if (State == GameState.GameOver || State == GameState.Final) return;
            SetState(GameState.GameOver);
            GameAudio.Play(SoundKeys.GameOver);
            GameUI.Instance.GameOver.Show(reason, Session.Score);
        }

        // ---------------- Escenas ----------------
        public void StartNewGame()
        {
            NewSession();
            LoadLevel(SceneNames.Cuarto);
        }

        public void RetryLevel()
        {
            Session.RestoreLevelStart();
            LoadLevel(SceneManager.GetActiveScene().name, markLevelStart: false);
        }

        public void GoToMenu()
        {
            GameUI.Instance.HideAllOverlays();
            LoadLevel(SceneNames.Menu);
        }

        public void CompleteLevel(string nextScene)
        {
            if (SceneTransition.IsBusy) return; // ya se está saliendo del nivel
            Session.AddScore(Config.levelCompletePoints);
            LoadLevel(nextScene, celebrate: true);
        }

        private bool pendingMarkLevelStart = true;

        /// <param name="celebrate">true al completar un nivel: sello "NIVEL COMPLETADO" y el personaje sale caminando.</param>
        public void LoadLevel(string sceneName, bool markLevelStart = true, bool celebrate = false)
        {
            pendingMarkLevelStart = markLevelStart;
            if (SceneTransition.Instance != null)
            {
                // Iris + tarjeta de capítulo; los paneles se ocultan cuando la pantalla ya está negra.
                SceneTransition.Instance.Go(sceneName, celebrate);
                return;
            }
            GameUI.Instance.HideAllOverlays();
            GameUI.Instance.Hud.SetObjective("", null);
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            sceneHandled = true;
            bool isMenu = scene.name == SceneNames.Menu || FindAnyObjectByType<PlayerMovement>() == null;
            GameUI.Instance.Hud.SetVisible(!isMenu);

            if (isMenu)
            {
                SetState(GameState.Menu);
                return;
            }

            // Play directo en una escena de ruta (pruebas en el editor): la ruta se deduce de la escena
            // para que el Spot muestre el final correcto (error E-14).
            if (scene.name == SceneNames.RutaMal) Session.TryChooseRoute(Route.Mal);
            else if (scene.name == SceneNames.RutaBien) Session.TryChooseRoute(Route.Bien);

            if (pendingMarkLevelStart)
            {
                // Regla del juego: 3 intentos por nivel (error E-03: antes se arrastraban los perdidos).
                Session.RefillLives();
                Session.MarkLevelStart();
            }
            pendingMarkLevelStart = true;

            invulnerableUntil = Time.time + 1f;
            SetState(GameState.Exploracion);
            LastStateChangeFrame = Time.frameCount;
        }
    }
}
