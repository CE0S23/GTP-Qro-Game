using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GTP
{
    /// <summary>
    /// Música de fondo (beats del equipo) a volumen bajo. Arranca cuando el jugador ya tomó los audífonos y revisó el
    /// celular en el cuarto (el orden da igual: suena en cuanto se cumplen las dos cosas). Luego sigue entre escenas,
    /// pista tras pista, y al terminar la última vuelve a la primera.
    /// Las pistas viven en <c>Resources/Musica</c> y se tocan en orden de nombre (01_..., 02_...). Cada archivo ya trae
    /// su fade de entrada y de salida (1:30 por pista); aquí solo se hace un fade corto al detenerla.
    /// Se detiene al volver al menú o al empezar de nuevo en el cuarto. Volumen: GameConfig.musicVolume.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameMusic : MonoBehaviour
    {
        public const string Folder = "Musica";
        private const float StopFadeSeconds = 1.5f;

        public static GameMusic Instance { get; private set; }

        private AudioClip[] playlist = Array.Empty<AudioClip>();
        private AudioSource source;
        private int index = -1;
        private float volume = 0.25f;
        private float trackEndsAt;
        private bool playing, stopping;

        public bool HasHeadphones { get; private set; }
        public bool PhoneChecked { get; private set; }
        /// <summary>Hay música sonando (no cuenta el fade de salida al detenerla).</summary>
        public bool IsPlaying => playing && !stopping;
        public int TrackCount => playlist.Length;
        public AudioClip CurrentClip => IsPlaying ? source.clip : null;
        public float Volume => source != null ? source.volume : 0f;

        private void Awake()
        {
            Instance = this;
            if (GameManager.Instance != null) volume = GameManager.Instance.Config.musicVolume;

            playlist = Resources.LoadAll<AudioClip>(Folder);
            Array.Sort(playlist, (a, b) => string.CompareOrdinal(a.name, b.name));

            source = new GameObject("Musica").AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.priority = 0; // nunca la desplaza un efecto
            source.volume = volume;
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Menú o partida nueva: los audífonos vuelven a la cama, así que la música se apaga hasta repetir el ritual.
            if (scene.name == SceneNames.Menu || scene.name == SceneNames.Cuarto)
                ResetCues();
        }

        private void Update()
        {
            if (!playing) return;

            if (stopping)
            {
                source.volume = Mathf.MoveTowards(source.volume, 0f, volume / StopFadeSeconds * Time.unscaledDeltaTime);
                if (source.volume <= 0f)
                {
                    source.Stop();
                    stopping = false;
                    playing = false;
                }
                return;
            }

            // Se pasa a la siguiente cuando la pista terminó (el tiempo evita saltar pistas si no hay dispositivo de audio).
            if (!source.isPlaying && Time.unscaledTime >= trackEndsAt)
                PlayNext();
        }

        // ------------------------------------------------------------------ disparadores (MusicCue en el cuarto)
        public void NotifyHeadphones()
        {
            HasHeadphones = true;
            TryStart();
        }

        public void NotifyPhoneChecked()
        {
            PhoneChecked = true;
            TryStart();
        }

        private void TryStart()
        {
            if (!HasHeadphones || !PhoneChecked || playlist.Length == 0) return;
            if (IsPlaying) return;
            index = -1;
            PlayNext();
        }

        private void PlayNext()
        {
            index = (index + 1) % playlist.Length;
            AudioClip clip = playlist[index];
            source.Stop();
            source.clip = clip;
            source.volume = volume;
            source.Play();
            trackEndsAt = Time.unscaledTime + clip.length;
            stopping = false;
            playing = true;
        }

        /// <summary>Olvida audífonos y celular y apaga la música con un fade corto.</summary>
        public void ResetCues()
        {
            HasHeadphones = false;
            PhoneChecked = false;
            if (playing) stopping = true;
        }
    }
}
