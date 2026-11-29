using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Pasos según la distancia recorrida (no por tiempo): caminar, correr y agachado suenan con distinta cadencia
    /// y volumen. En el jugador también suenan el brinco y el aterrizaje. En los NPC (policías, perseguidores)
    /// los pasos son más bajos y sirven de pista para el sigilo: los oyes acercarse.
    /// </summary>
    public sealed class Footsteps : MonoBehaviour
    {
        [SerializeField] private string defaultSurface = "concreto";
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;
        [Tooltip("Metros por paso caminando; corriendo y agachado se ajusta.")]
        [SerializeField, Min(0.3f)] private float stride = 1.55f;

        private PlayerMovement movement;
        private Vector3 lastPosition;
        private float travelled;
        private bool wasGrounded = true;

        public void Configure(string surface, float stepVolume)
        {
            defaultSurface = surface;
            volume = stepVolume;
        }

        public int StepsPlayed { get; private set; }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            lastPosition = transform.position;
        }

        private void OnEnable() => lastPosition = transform.position;

        private void Update()
        {
            Vector3 position = transform.position;
            Vector3 delta = position - lastPosition;
            lastPosition = position;
            delta.y = 0f;
            if (Time.deltaTime <= 0f) return;

            GameManager gm = GameManager.Instance;
            bool playing = gm == null || gm.State == GameState.Exploracion || gm.State == GameState.Final;
            if (!playing) { travelled = 0f; return; }

            float distance = delta.magnitude;
            // Teletransporte (reaparición): no cuenta como caminar.
            if (distance > 3f) { travelled = 0f; return; }

            bool running = movement != null && movement.IsRunning;
            bool crouching = movement != null && movement.IsCrouching;
            bool grounded = movement == null || movement.IsGrounded;

            if (movement != null)
            {
                if (wasGrounded && !grounded && movement.CurrentSpeed >= 0f && transform.position.y > 1.02f)
                    GameAudio.PlayAt(SoundKeys.Jump, position, volume * 0.8f);
                else if (!wasGrounded && grounded)
                    GameAudio.PlayAt(SoundKeys.Land, position, volume);
                wasGrounded = grounded;
            }
            if (!grounded) return;

            travelled += distance;
            float step = running ? stride * 1.35f : crouching ? stride * 0.75f : stride;
            if (travelled < step) return;
            travelled = 0f;

            string surface = SurfaceArea.SurfaceAt(position, defaultSurface);
            string key = SoundKeys.StepPrefix + surface;
            float v = volume;
            if (running)
            {
                string runKey = SoundKeys.RunPrefix + surface;
                if (GameAudio.Has(runKey)) key = runKey;
                else v *= 1.35f;
            }
            else if (crouching) v *= 0.4f;
            if (!GameAudio.Has(key)) key = SoundKeys.StepPrefix + "concreto";
            GameAudio.PlayAt(key, position, v, running ? 0.1f : 0.07f);
            StepsPlayed++;
        }
    }
}
