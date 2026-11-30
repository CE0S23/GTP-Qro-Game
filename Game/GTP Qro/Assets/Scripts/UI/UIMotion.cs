using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Animación de entrada de un panel de UI (aparece con desvanecido, escala y desplazamiento).
    /// Usa tiempo real (<see cref="Time.unscaledDeltaTime"/>) porque casi todos los paneles se abren con el juego
    /// en pausa (timeScale 0). Se reproduce sola cada vez que el objeto se activa: los paneles siguen usando
    /// SetActive(true/false) y no cambia su lógica (IsOpen, pruebas, teclado).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIMotion : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float duration = 0.25f;
        [SerializeField, Min(0f)] private float delay;
        [SerializeField] private float startScale = 0.92f;
        [SerializeField] private Vector2 startOffset = Vector2.zero;
        [Tooltip("Rebote al final (OutBack). 0 = sin rebote.")]
        [SerializeField, Min(0f)] private float overshoot = 1.2f;

        private RectTransform rect;
        private CanvasGroup group;
        private Vector2 basePosition;
        private bool hasBase;
        private float elapsed;

        public bool IsPlaying => elapsed < delay + duration;

        /// <summary>Agrega (o reconfigura) la animación de entrada de un elemento.</summary>
        public static UIMotion Add(GameObject target, float seconds, float fromScale, Vector2 fromOffset,
                                   float delaySeconds = 0f, float bounce = 1.2f)
        {
            UIMotion motion = target.GetComponent<UIMotion>();
            if (motion == null) motion = target.AddComponent<UIMotion>();
            motion.duration = Mathf.Max(0.01f, seconds);
            motion.startScale = fromScale;
            motion.startOffset = fromOffset;
            motion.delay = delaySeconds;
            motion.overshoot = bounce;
            return motion;
        }

        private void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            if (!hasBase)
            {
                basePosition = rect.anchoredPosition;
                hasBase = true;
            }
            Restart();
        }

        private void OnDisable()
        {
            // Deja el elemento en su estado final para que nunca se quede a medias si se reactiva por código.
            Apply(1f);
        }

        /// <summary>Vuelve a reproducir la entrada (p. ej., un diálogo que cambia de línea).</summary>
        public void Restart()
        {
            elapsed = 0f;
            Apply(0f);
        }

        private void Update()
        {
            if (!IsPlaying) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Apply(Mathf.Clamp01((elapsed - delay) / duration));
        }

        private void Apply(float t)
        {
            if (rect == null) return;
            float eased = overshoot > 0f ? Ease.OutBack(t, overshoot) : Ease.OutCubic(t);
            rect.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, eased);
            rect.anchoredPosition = basePosition + startOffset * (1f - Ease.OutCubic(t));
            if (group != null) group.alpha = Ease.OutCubic(Mathf.Clamp01(t * 1.6f));
        }
    }

    /// <summary>Curvas de suavizado (0..1 → 0..1) compartidas por las animaciones de UI y transiciones.</summary>
    public static class Ease
    {
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return t * t * t + 1f;
        }

        public static float InCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        public static float InOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        public static float OutBack(float t, float s = 1.70158f)
        {
            t = Mathf.Clamp01(t) - 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }
    }
}
