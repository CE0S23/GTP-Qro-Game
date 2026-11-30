using UnityEngine;
using UnityEngine.UI;

namespace GTP
{
    /// <summary>Game Over (sin intentos o batería en 0 %): reintentar el nivel o salir al menú.</summary>
    public sealed class GameOverPanel : MonoBehaviour
    {
        private GameObject root;
        private Text reasonText;
        private Button firstButton;

        public static GameOverPanel Build(Transform canvas)
        {
            var panel = canvas.gameObject.AddComponent<GameOverPanel>();
            Image bg = UIFactory.Panel(canvas, "Fondo", new Color(0.15f, 0f, 0f, 0.88f), Vector2.zero, Vector2.one);
            panel.root = bg.gameObject;
            Text title = UIFactory.Label(bg.transform, "Titulo", "GAME OVER", 96, TextAnchor.MiddleCenter, new Color(1f, 0.3f, 0.25f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-600f, 200f), new Vector2(600f, 330f));
            panel.reasonText = UIFactory.Label(bg.transform, "Motivo", "", 34, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-750f, 40f), new Vector2(750f, 190f));
            panel.firstButton = UIFactory.Button(bg.transform, "Reintentar", "Reintentar nivel", new Vector2(-270f, -120f), new Vector2(480f, 100f),
                () => GameManager.Instance.RetryLevel());
            Button menu = UIFactory.Button(bg.transform, "Menu", "Menú principal", new Vector2(270f, -120f), new Vector2(480f, 100f),
                () => GameManager.Instance.GoToMenu());
            // Entrada: el fondo rojo cae, el título se estampa con rebote y luego aparecen motivo y botones.
            UIMotion.Add(bg.gameObject, 0.45f, 1f, Vector2.zero, 0f, 0f);
            UIMotion.Add(title.gameObject, 0.5f, 2.2f, Vector2.zero, 0.15f, 2.4f);
            UIMotion.Add(panel.reasonText.gameObject, 0.4f, 1f, new Vector2(0f, -30f), 0.45f, 0f);
            UIMotion.Add(panel.firstButton.gameObject, 0.35f, 0.8f, new Vector2(0f, -40f), 0.65f);
            UIMotion.Add(menu.gameObject, 0.35f, 0.8f, new Vector2(0f, -40f), 0.75f);
            panel.root.SetActive(false);
            return panel;
        }

        public void Show(string reason, int score)
        {
            reasonText.text = reason + "\n\nPuntaje: " + score;
            root.SetActive(true);
            UIFactory.Select(firstButton); // error E-19: también con teclado (flechas + Enter)
        }

        public void Hide()
        {
            UIFactory.ClearSelectionInside(root.transform);
            root.SetActive(false);
        }
    }
}
