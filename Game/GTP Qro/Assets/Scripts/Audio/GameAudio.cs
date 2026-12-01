using System.Collections.Generic;
using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Claves de los efectos de sonido. El archivo se llama igual que la clave; si hay varias versiones se numeran
    /// (paso_concreto_1, paso_concreto_2...) y se elige una al azar sin repetir la anterior.
    /// </summary>
    public static class SoundKeys
    {
        public const string StepPrefix = "paso_";            // paso_concreto, paso_pasto, paso_madera
        public const string RunPrefix = "correr_";           // correr_concreto... (opcional: si falta se usa paso_ más fuerte)
        public const string Jump = "brinco";
        public const string Land = "aterrizaje";
        public const string Interact = "interactuar";
        public const string HideIn = "contenedor_entrar";
        public const string HideOut = "contenedor_salir";
        public const string Pickup = "bateria";
        public const string Graffiti = "grafiti";
        public const string Checkpoint = "checkpoint";
        public const string StealthPerfect = "sigilo_perfecto";
        public const string Caught = "atrapado";
        public const string PoliceAlert = "policia_alerta";
        public const string PoliceRadio = "policia_radio";
        public const string Chase = "persecucion";
        public const string LockpickClick = "ganzua_clic";
        public const string LockpickFail = "ganzua_fallo";
        public const string LockpickWin = "ganzua_exito";
        public const string Gate = "porton";
        public const string Lighter = "encendedor";
        public const string Siren = "sirena";
        public const string Helicopter = "helicoptero";
        public const string PhoneBuzz = "celular_vibra";
        public const string PhoneUnlock = "celular_desbloquear";
        public const string Knock = "tocar_puerta";
        public const string Headphones = "audifonos";
        public const string Dialogue = "dialogo";
        public const string UiClick = "ui_click";
        public const string GameOver = "game_over";
        public const string LevelComplete = "nivel_completado";
        public const string LockedExit = "salida_bloqueada";
    }

    /// <summary>
    /// Efectos de sonido del juego (la música va aparte, en GameMusic). Carga los clips de dos carpetas de Resources:
    /// <c>Resources/Sonidos</c> (los del equipo: tienen prioridad) y <c>Resources/SFX_Provisionales</c>
    /// (generados por Tools/generar_sonidos.py para que el juego suene mientras tanto). Para reemplazar un sonido
    /// basta con poner en Resources/Sonidos un archivo (.wav, .ogg o .mp3) con el nombre de la clave.
    /// Escucha los canales de eventos (AU 2.1) igual que FeedbackFX, así los sistemas no conocen al audio.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        public const string Folder = "Sonidos";
        public const string FallbackFolder = "SFX_Provisionales";

        public static GameAudio Instance { get; private set; }

        private readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
        private readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();
        private AudioSource[] pool2D, pool3D;
        private int next2D, next3D;
        private float masterVolume = 0.9f;

        public int ClipCount => clips.Count;

        private void Awake()
        {
            Instance = this;
            if (GameManager.Instance != null) masterVolume = GameManager.Instance.Config.sfxVolume;
            LoadClips();
            pool2D = CreatePool("Sonidos_2D", 10, 0f);
            pool3D = CreatePool("Sonidos_3D", 16, 0.7f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            GameEvents.PlayerCaught.Raised += OnCaught;
            GameEvents.PickupCollected.Raised += OnPickup;
            GameEvents.GraffitiRead.Raised += OnGraffiti;
            GameEvents.CheckpointReached.Raised += OnCheckpoint;
            GameEvents.StealthPerfect.Raised += OnStealth;
            GameEvents.MinigameWon.Raised += OnMinigame;
            GameEvents.LevelCompleted.Raised += OnLevel;
        }

        private void OnDisable()
        {
            GameEvents.PlayerCaught.Raised -= OnCaught;
            GameEvents.PickupCollected.Raised -= OnPickup;
            GameEvents.GraffitiRead.Raised -= OnGraffiti;
            GameEvents.CheckpointReached.Raised -= OnCheckpoint;
            GameEvents.StealthPerfect.Raised -= OnStealth;
            GameEvents.MinigameWon.Raised -= OnMinigame;
            GameEvents.LevelCompleted.Raised -= OnLevel;
        }

        private void OnCaught(Vector3 p) => Play(SoundKeys.Caught);
        private void OnPickup(Vector3 p) => PlayAt(SoundKeys.Pickup, p);
        private void OnGraffiti(Vector3 p) => PlayAt(SoundKeys.Graffiti, p);
        private void OnCheckpoint(Vector3 p) => Play(SoundKeys.Checkpoint, 0.7f);
        private void OnStealth(Vector3 p) => Play(SoundKeys.StealthPerfect, 0.8f);
        private void OnLevel(Vector3 p) => Play(SoundKeys.LevelComplete, 0.8f);

        private void OnMinigame(Vector3 p)
        {
            Play(SoundKeys.LockpickWin);
            PlayAt(SoundKeys.Gate, p);
        }

        // ------------------------------------------------------------------ carga
        private void LoadClips()
        {
            Register(Resources.LoadAll<AudioClip>(FallbackFolder));
            // Los del equipo reemplazan por completo a los provisionales de la misma clave.
            var own = new Dictionary<string, List<AudioClip>>();
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>(Folder))
            {
                if (clip == null) continue;
                string key = KeyOf(clip.name);
                if (!own.TryGetValue(key, out List<AudioClip> list)) own[key] = list = new List<AudioClip>();
                if (!list.Contains(clip)) list.Add(clip);
            }
            foreach (var pair in own) clips[pair.Key] = pair.Value.ToArray();
        }

        private void Register(AudioClip[] loaded)
        {
            var grouped = new Dictionary<string, List<AudioClip>>();
            foreach (AudioClip clip in loaded)
            {
                if (clip == null) continue;
                string key = KeyOf(clip.name);
                if (!grouped.TryGetValue(key, out List<AudioClip> list)) grouped[key] = list = new List<AudioClip>();
                list.Add(clip);
            }
            foreach (var pair in grouped) clips[pair.Key] = pair.Value.ToArray();
        }

        /// <summary>"paso_concreto_2" → "paso_concreto"; "brinco" → "brinco".</summary>
        public static string KeyOf(string fileName)
        {
            string name = fileName.Trim().ToLowerInvariant();
            int underscore = name.LastIndexOf('_');
            if (underscore > 0 && underscore < name.Length - 1)
            {
                bool digits = true;
                for (int i = underscore + 1; i < name.Length; i++)
                    if (!char.IsDigit(name[i])) { digits = false; break; }
                if (digits) return name.Substring(0, underscore);
            }
            return name;
        }

        private AudioSource[] CreatePool(string name, int size, float spatial)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            var pool = new AudioSource[size];
            for (int i = 0; i < size; i++)
            {
                var source = new GameObject("Fuente_" + i).AddComponent<AudioSource>();
                source.transform.SetParent(root, false);
                source.playOnAwake = false;
                source.spatialBlend = spatial;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 14f;   // la cámara está a ~17 m del jugador
                source.maxDistance = 48f;
                source.dopplerLevel = 0f;
                pool[i] = source;
            }
            return pool;
        }

        public bool HasClip(string key) => key != null && clips.ContainsKey(key);

        private AudioClip Pick(string key)
        {
            if (key == null || !clips.TryGetValue(key, out AudioClip[] variants) || variants.Length == 0) return null;
            if (variants.Length == 1) return variants[0];
            lastVariant.TryGetValue(key, out int last);
            int index = Random.Range(0, variants.Length - 1);
            if (index >= last) index++;
            lastVariant[key] = index;
            return variants[index];
        }

        private AudioSource Emit(AudioSource[] pool, ref int cursor, string key, Vector3? position, float volume, float pitchJitter)
        {
            AudioClip clip = Pick(key);
            if (clip == null) return null;
            AudioSource source = pool[cursor];
            cursor = (cursor + 1) % pool.Length;
            if (position.HasValue) source.transform.position = position.Value;
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume * masterVolume);
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            source.Play();
            return source;
        }

        // ------------------------------------------------------------------ API
        /// <summary>Sonido sin posición (interfaz, avisos).</summary>
        public static void Play(string key, float volume = 1f, float pitchJitter = 0.04f)
        {
            if (Instance == null) return;
            Instance.Emit(Instance.pool2D, ref Instance.next2D, key, null, volume, pitchJitter);
        }

        /// <summary>Sonido en un punto del mundo (pasos, policías, objetos).</summary>
        public static void PlayAt(string key, Vector3 position, float volume = 1f, float pitchJitter = 0.06f)
        {
            if (Instance == null) return;
            Instance.Emit(Instance.pool3D, ref Instance.next3D, key, position, volume, pitchJitter);
        }

        public static bool Has(string key) => Instance != null && Instance.HasClip(key);

        /// <summary>Crea una fuente en bucle pegada a <paramref name="parent"/> (helicóptero). Devuelve null si no hay clip.</summary>
        public static AudioSource CreateLoop(string key, Transform parent, float volume)
        {
            if (Instance == null) return null;
            AudioClip clip = Instance.Pick(key);
            if (clip == null) return null;
            var source = new GameObject("Bucle_" + key).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.clip = clip;
            source.loop = true;
            source.volume = Mathf.Clamp01(volume * Instance.masterVolume);
            source.spatialBlend = 0.7f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 14f;
            source.maxDistance = 55f;
            source.dopplerLevel = 0f;
            source.Play();
            return source;
        }
    }
}
