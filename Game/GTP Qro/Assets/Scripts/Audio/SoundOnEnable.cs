using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Sonido al activarse el objeto (sirenas de la redada) y, opcionalmente, un bucle mientras siga activo
    /// (helicóptero sobre el foco).
    /// </summary>
    public sealed class SoundOnEnable : MonoBehaviour
    {
        [SerializeField] private string oneShot = "";
        [SerializeField] private string loop = "";
        [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

        private AudioSource loopSource;

        public void Configure(string shot, string loopKey, float soundVolume)
        {
            oneShot = shot;
            loop = loopKey;
            volume = soundVolume;
        }

        private void OnEnable()
        {
            if (!string.IsNullOrEmpty(oneShot)) GameAudio.PlayAt(oneShot, transform.position, volume, 0f);
            if (!string.IsNullOrEmpty(loop))
            {
                if (loopSource == null) loopSource = GameAudio.CreateLoop(loop, transform, volume);
                else loopSource.Play();
            }
        }

        private void OnDisable()
        {
            if (loopSource != null) loopSource.Stop();
        }
    }
}
