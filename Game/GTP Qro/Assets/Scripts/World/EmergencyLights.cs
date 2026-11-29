using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Torreta de patrulla: alterna rojo y azul (luces y focos emisivos) mientras está activa (redada).
    /// Cada patrulla arranca desfasada para que no parpadeen todas al mismo tiempo.
    /// </summary>
    public sealed class EmergencyLights : MonoBehaviour
    {
        [SerializeField] private Light redLight;
        [SerializeField] private Light blueLight;
        [SerializeField] private Renderer redLamp;
        [SerializeField] private Renderer blueLamp;
        [SerializeField, Min(0.05f)] private float period = 0.5f;
        [SerializeField, Min(0f)] private float intensity = 6f;
        [SerializeField] private float phase;

        private static readonly Color Red = new Color(1f, 0.12f, 0.08f);
        private static readonly Color Blue = new Color(0.15f, 0.35f, 1f);
        private static readonly Color Off = new Color(0.08f, 0.08f, 0.1f);

        public void Configure(Light red, Light blue, Renderer redRenderer, Renderer blueRenderer, float startPhase)
        {
            redLight = red;
            blueLight = blue;
            redLamp = redRenderer;
            blueLamp = blueRenderer;
            phase = startPhase;
        }

        private void Update()
        {
            float t = Mathf.Repeat(Time.time / period + phase, 1f);
            bool redOn = t < 0.5f;
            // Doble destello por mitad de ciclo: se lee como torreta y no como foco intermitente.
            float local = Mathf.Repeat(t * 2f, 1f);
            float flash = local < 0.28f || (local > 0.42f && local < 0.7f) ? 1f : 0.15f;
            if (redLight != null) redLight.intensity = redOn ? intensity * flash : 0f;
            if (blueLight != null) blueLight.intensity = redOn ? 0f : intensity * flash;
            RendererColor.Set(redLamp, redOn ? Red * (1f + 2f * flash) : Off);
            RendererColor.Set(blueLamp, redOn ? Off : Blue * (1f + 2f * flash));
        }
    }
}
