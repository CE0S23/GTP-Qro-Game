using UnityEngine;
using UnityEngine.UI;

namespace GTP
{
    /// <summary>Resumen final con desglose de puntaje y récord. Vuelve al menú.</summary>
    public sealed class SummaryPanel : MonoBehaviour
    {
        private GameObject root;
        private Text body;
        private Button menuButton;

        public static SummaryPanel Build(Transform canvas)
        {
            var panel = canvas.gameObject.AddComponent<SummaryPanel>();
            // Error E-15: con 0.82 de opacidad, los textos 3D del mundo ("EL SPOT", nombres) se leían encimados
            // sobre el resumen. Más opaco: la escena se intuye detrás pero ya no compite con el texto.
            Image bg = UIFactory.Panel(canvas, "Fondo", new Color(0f, 0f, 0f, 0.94f), Vector2.zero, Vector2.one);
            panel.root = bg.gameObject;
            panel.body = UIFactory.Label(bg.transform, "Texto", "", 36, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-800f, -120f), new Vector2(800f, 420f));
            UIFactory.Label(bg.transform, "Creditos",
                "GTP QroCITY stories · UTEQ · César Osvaldo Ramírez Pérez · Orlando Rubio Cabrera · Mauricio Gabriel Vázquez",
                22, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-900f, 30f), new Vector2(900f, 80f));
            panel.menuButton = UIFactory.Button(bg.transform, "Menu", "Volver al menú", new Vector2(0f, -250f), new Vector2(480f, 100f),
                () => GameManager.Instance.GoToMenu());
            UIMotion.Add(bg.gameObject, 0.6f, 1f, Vector2.zero, 0f, 0f);
            UIMotion.Add(panel.body.gameObject, 0.7f, 0.94f, new Vector2(0f, -40f), 0.25f, 0f);
            UIMotion.Add(panel.menuButton.gameObject, 0.4f, 0.8f, new Vector2(0f, -30f), 0.8f);
            panel.root.SetActive(false);
            return panel;
        }

        public void Show(string text)
        {
            body.text = text;
            root.SetActive(true);
            UIFactory.Select(menuButton); // error E-19: también con teclado (Enter)
        }

        public void Hide()
        {
            UIFactory.ClearSelectionInside(root.transform);
            root.SetActive(false);
        }
    }
}
