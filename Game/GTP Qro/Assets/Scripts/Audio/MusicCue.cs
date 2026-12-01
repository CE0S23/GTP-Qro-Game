using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Puente entre la escena del cuarto y la música (GameMusic vive en el GameManager persistente, así que los
    /// UnityEvent de la escena no pueden apuntarle directo). Tomar audífonos → HeadphonesOn; revisar celular → PhoneChecked.
    /// </summary>
    public sealed class MusicCue : MonoBehaviour
    {
        public void HeadphonesOn()
        {
            if (GameMusic.Instance != null) GameMusic.Instance.NotifyHeadphones();
        }

        public void PhoneChecked()
        {
            if (GameMusic.Instance != null) GameMusic.Instance.NotifyPhoneChecked();
        }
    }
}
