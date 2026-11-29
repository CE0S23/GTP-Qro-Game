using UnityEngine;
using UnityEngine.Events;

namespace GTP
{
    /// <summary>Cerradura (GDD §4.8): se fuerza con el minijuego de ganzúa para abrir el paso.</summary>
    public sealed class LockedGate : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject barrier;
        [SerializeField] private UnityEvent onOpened = new UnityEvent();

        private bool open;

        public string Prompt => "Forzar cerradura";
        public bool CanInteract => !open;
        public UnityEvent OnOpened => onOpened;

        public void Configure(GameObject blockingObject) => barrier = blockingObject;

        public void Interact(PlayerInteractor interactor)
        {
            if (open) return;
            GameUI.Instance.Minigame.StartLockpick(success =>
            {
                if (!success)
                {
                    // Error E-17: al abandonar con Esc también decía que la ganzúa se había resbalado.
                    string thought = GameUI.Instance.Minigame.LastWasAbandoned
                        ? "Mejor lo intento en un momento."
                        : "Se resbaló la ganzúa... otra vez.";
                    GameUI.Instance.Hud.ShowThought(thought, 2f);
                    return;
                }

                open = true;
                GameManager gm = GameManager.Instance;
                if (gm != null) gm.Session.AddScore(gm.Config.minigamePoints);
                if (barrier != null) barrier.SetActive(false);
                GameEvents.MinigameWon.Raise(transform.position);
                GameUI.Instance.Hud.ShowThought("¡Abierta! Al callejón.", 2f);
                onOpened.Invoke();
            });
        }
    }
}
