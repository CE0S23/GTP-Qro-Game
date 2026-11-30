using UnityEngine;
using UnityEngine.UI;

namespace GTP
{
    /// <summary>Menú de pausa (Esc): continuar, reiniciar nivel o volver al menú.</summary>
    public sealed class PausePanel : MonoBehaviour
    {
        private GameObject root;
        private Button firstButton;

        public static PausePanel Build(Transform canvas)
        {
            var panel = canvas.gameObject.AddComponent<PausePanel>();
            Image bg = UIFactory.Panel(canvas, "Fondo", new Color(0f, 0f, 0f, 0.7f), Vector2.zero, Vector2.one);
            panel.root = bg.gameObject;
            Text title = UIFactory.Label(bg.transform, "Titulo", "PAUSA", 80, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-400f, 160f), new Vector2(400f, 280f));
            panel.firstButton = UIFactory.Button(bg.transform, "Continuar", "Continuar (Esc)", new Vector2(0f, 40f), new Vector2(480f, 90f),
                () => GameManager.Instance.Resume());
            Button restart = UIFactory.Button(bg.transform, "Reiniciar", "Reiniciar nivel", new Vector2(0f, -70f), new Vector2(480f, 90f),
                () => GameManager.Instance.RetryLevel());
            Button menu = UIFactory.Button(bg.transform, "Menu", "Menú principal", new Vector2(0f, -180f), new Vector2(480f, 90f),
                () => GameManager.Instance.GoToMenu());
            // Entrada rápida (es una pausa: no debe hacer esperar).
            UIMotion.Add(bg.gameObject, 0.18f, 1f, Vector2.zero, 0f, 0f);
            UIMotion.Add(title.gameObject, 0.25f, 1.3f, Vector2.zero, 0f, 1.8f);
            UIMotion.Add(panel.firstButton.gameObject, 0.22f, 0.9f, new Vector2(-60f, 0f), 0.03f);
            UIMotion.Add(restart.gameObject, 0.22f, 0.9f, new Vector2(-60f, 0f), 0.07f);
            UIMotion.Add(menu.gameObject, 0.22f, 0.9f, new Vector2(-60f, 0f), 0.11f);
            panel.root.SetActive(false);
            return panel;
        }

        public void Show()
        {
            root.SetActive(true);
            // Error E-19: los botones solo se podían usar con el mouse; ahora también con flechas + Enter.
            UIFactory.Select(firstButton);
        }

        public void Hide()
        {
            UIFactory.ClearSelectionInside(root.transform);
            root.SetActive(false);
        }
    }
}
