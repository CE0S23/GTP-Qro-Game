using System.Collections.Generic;
using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Base de toda amenaza que detecta por exposición: acumula sospecha (0..1) mientras percibe al jugador y,
    /// al llenarse, le quita un intento. Cada subclase define CÓMO percibe (cono y cercanía del policía, foco...)
    /// y CUÁNTO tarda en detectarlo en cada situación (<see cref="SecondsToDetect"/>): de cerca casi al instante,
    /// lejos un poco más. Antes era un tiempo fijo de 2 s para todo y los policías tardaban demasiado.
    /// </summary>
    public abstract class ThreatDetector : MonoBehaviour
    {
        private static readonly List<ThreatDetector> active = new List<ThreatDetector>();

        /// <summary>Sospecha máxima (0..1) de todas las amenazas activas, para la UI.</summary>
        public static float MaxSuspicion01
        {
            get
            {
                float max = 0f;
                for (int i = 0; i < active.Count; i++)
                    max = Mathf.Max(max, active[i].Suspicion01);
                return max;
            }
        }

        [SerializeField] protected string caughtMessage = "Te detectaron.";
        [SerializeField] private GameObject alertIndicator;

        private float detectionTime = 1.2f;
        private float decayPerSecond = 0.45f;
        private float suspicion;

        public bool SeesPlayer { get; private set; }
        public float Suspicion01 => suspicion;
        /// <summary>Segundos de exposición que usa esta amenaza si la subclase no define otra cosa (config).</summary>
        protected float BaseDetectionTime => detectionTime;
        protected GameObject AlertIndicator => alertIndicator;

        public void SetAlertIndicator(GameObject indicator) => alertIndicator = indicator;
        public void SetCaughtMessage(string message) => caughtMessage = message;

        protected virtual void OnEnable()
        {
            active.Add(this);
            GameManager.PlayerRespawned += ResetSuspicion;
        }

        protected virtual void OnDisable()
        {
            active.Remove(this);
            GameManager.PlayerRespawned -= ResetSuspicion;
            SeesPlayer = false;
            suspicion = 0f;
        }

        protected virtual void Start()
        {
            if (GameManager.Instance != null)
            {
                detectionTime = GameManager.Instance.Config.detectionTime;
                decayPerSecond = GameManager.Instance.Config.suspicionDecayPerSecond;
            }
            if (alertIndicator != null) alertIndicator.SetActive(false);
        }

        protected virtual void Update()
        {
            PlayerStealth player = PlayerStealth.Current;
            GameManager gm = GameManager.Instance;
            bool playing = gm == null || gm.State == GameState.Exploracion;

            bool saw = SeesPlayer;
            SeesPlayer = playing && player != null && player.IsDetectable && CanSee(player);

            if (SeesPlayer)
            {
                if (!saw && suspicion <= 0f) OnNoticed(player);
                suspicion += Time.deltaTime / Mathf.Max(0.05f, SecondsToDetect(player));
            }
            else if (playing)
            {
                suspicion = Mathf.Max(0f, suspicion - decayPerSecond * Time.deltaTime);
            }

            bool showIndicator = IndicatorVisible;
            if (alertIndicator != null && alertIndicator.activeSelf != showIndicator)
                alertIndicator.SetActive(showIndicator);

            if (suspicion >= 1f)
            {
                suspicion = 0f;
                gm?.ReportPlayerCaught(CaughtMessage);
            }
        }

        /// <summary>Devuelve true si la amenaza percibe al jugador este frame.</summary>
        protected abstract bool CanSee(PlayerStealth player);

        /// <summary>Segundos de exposición continua para detectarlo en la situación actual (solo se llama si lo percibe).</summary>
        protected virtual float SecondsToDetect(PlayerStealth player) => detectionTime;

        /// <summary>Mensaje del intento perdido (puede depender de cómo se le detectó).</summary>
        protected virtual string CaughtMessage => caughtMessage;

        /// <summary>Se acaba de dar cuenta del jugador (la sospecha estaba en 0).</summary>
        protected virtual void OnNoticed(PlayerStealth player) { }

        protected virtual bool IndicatorVisible => suspicion > 0f;

        protected virtual void ResetSuspicion()
        {
            suspicion = 0f;
            SeesPlayer = false;
        }

        private static readonly RaycastHit[] rayHits = new RaycastHit[16];

        /// <summary>Línea de visión sin obstáculos sólidos (ignora triggers).</summary>
        protected static bool HasLineOfSight(Vector3 from, PlayerStealth player)
        {
            Vector3 to = player.EyePoint;
            Vector3 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.01f) return true;
            return BlockingDistance(from, dir / dist, dist) >= dist;
        }

        /// <summary>
        /// Distancia al primer obstáculo que tapa la vista en esa dirección (o <paramref name="maxDistance"/> si no hay).
        /// Las personas (jugador, compañeros, otros policías o perseguidores) no tapan la vista:
        /// error E-10, Orlando servía de escudo y el jugador no era detectado detrás de él.
        /// </summary>
        protected static float BlockingDistance(Vector3 origin, Vector3 direction, float maxDistance)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, rayHits, maxDistance, ~0, QueryTriggerInteraction.Ignore);
            float nearest = maxDistance;
            for (int i = 0; i < count; i++)
            {
                if (rayHits[i].distance >= nearest || IsCharacter(rayHits[i].collider)) continue;
                nearest = rayHits[i].distance;
            }
            return nearest;
        }

        private static bool IsCharacter(Collider collider) =>
            collider.GetComponentInParent<PlayerStealth>() != null ||
            collider.GetComponentInParent<CompanionFollower>() != null ||
            collider.GetComponentInParent<ChaserNPC>() != null ||
            collider.GetComponentInParent<ThreatDetector>() != null;
    }
}
