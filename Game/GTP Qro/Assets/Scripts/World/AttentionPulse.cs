using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Llama la atención sobre un objeto: una luz que pulsa y, opcionalmente, un sonido cada cierto tiempo
    /// (el celular del cuarto vibra con notificaciones hasta que lo revisas).
    /// </summary>
    public sealed class AttentionPulse : MonoBehaviour
    {
        [SerializeField] private Light pulseLight;
        [SerializeField, Min(0f)] private float minIntensity = 0.3f;
        [SerializeField, Min(0f)] private float maxIntensity = 1.6f;
        [SerializeField, Min(0.1f)] private float period = 1.6f;
        [SerializeField] private string soundKey = "";
        [SerializeField, Min(0.5f)] private float soundEvery = 4f;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 0.6f;

        private float nextSound;

        public void Configure(Light light, float min, float max, float seconds, string sound, float every)
        {
            pulseLight = light;
            minIntensity = min;
            maxIntensity = max;
            period = seconds;
            soundKey = sound;
            soundEvery = every;
        }

        private void OnEnable() => nextSound = Time.time + 1.5f;

        private void Update()
        {
            if (pulseLight != null)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / period);
                pulseLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, k * k);
            }

            if (string.IsNullOrEmpty(soundKey) || Time.time < nextSound) return;
            nextSound = Time.time + soundEvery;
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.State == GameState.Exploracion)
                GameAudio.PlayAt(soundKey, transform.position, soundVolume, 0f);
        }
    }
}
