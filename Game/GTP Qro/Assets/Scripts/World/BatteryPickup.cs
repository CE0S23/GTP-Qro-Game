using UnityEngine;

namespace GTP
{
    /// <summary>Batería portátil: recarga el celular y suma puntos. Se recoge por colisión (trigger).</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BatteryPickup : MonoBehaviour
    {
        [SerializeField] private float spinSpeed = 90f;
        [Tooltip("Modelo que flota arriba y abajo (la batería portátil); el trigger se queda quieto.")]
        [SerializeField] private Transform bobTarget;
        [SerializeField, Min(0f)] private float bobHeight = 0.12f;

        private Vector3 bobBase;
        private float bobOffset;

        public void Configure(Transform model) => bobTarget = model;

        private string Id => gameObject.scene.name + "/" + name;

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.Session.IsCollected(Id))
                gameObject.SetActive(false);
            if (bobTarget != null) bobBase = bobTarget.localPosition;
            bobOffset = (transform.position.x + transform.position.z) * 0.37f;
        }

        private void Update()
        {
            if (bobTarget == null)
            {
                transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
                return;
            }
            bobTarget.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            bobTarget.localPosition = bobBase + Vector3.up * (Mathf.Sin(Time.time * 2.4f + bobOffset) * bobHeight);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerStealth>() == null) return;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.Session.TryCollect(Id))
            {
                gm.Session.RegisterPickup();
                gm.Session.AddBattery(gm.Config.batteryPickupAmount);
                gm.Session.AddScore(gm.Config.pickupPoints);
                GameEvents.PickupCollected.Raise(transform.position);
                GameUI.Instance?.Hud.ShowToast("+" + gm.Config.batteryPickupAmount.ToString("0") + "% batería");
            }
            gameObject.SetActive(false);
        }
    }
}
