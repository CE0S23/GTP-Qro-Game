using UnityEngine;
using UnityEngine.UI;

namespace GTP
{
    /// <summary>Menú principal (Escena_Menu): jugar, ver controles, salir y récord.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private GameObject controlsPanel;

        private void Start()
        {
            Canvas canvas = UIFactory.CreateCanvas(transform, "MenuCanvas", 5);
            Transform r = canvas.transform;
            UIFactory.Panel(r, "Fondo", new Color(0.04f, 0.05f, 0.12f, 0.6f), Vector2.zero, Vector2.one);
            Text title = UIFactory.Label(r, "Titulo", "GTP QroCITY stories", 96, TextAnchor.MiddleCenter, new Color(1f, 0.8f, 0.3f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-900f, 240f), new Vector2(900f, 380f));
            Text subtitle = UIFactory.Label(r, "Subtitulo", "Una noche. Una decisión. Dos finales.", 36, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-900f, 170f), new Vector2(900f, 240f));

            Button play = UIFactory.Button(r, "Jugar", "Jugar", new Vector2(0f, 40f), new Vector2(480f, 100f),
                () => GameManager.Instance.StartNewGame());
            Button controlsButton = UIFactory.Button(r, "Controles", "Controles", new Vector2(0f, -80f), new Vector2(480f, 100f),
                () => controlsPanel.SetActive(!controlsPanel.activeSelf));
            Button quit = UIFactory.Button(r, "Salir", "Salir", new Vector2(0f, -200f), new Vector2(480f, 100f), Quit);

            // Entrada del menú: título que cae con rebote, subtítulo y botones escalonados.
            UIMotion.Add(title.gameObject, 0.7f, 1.25f, new Vector2(0f, 60f), 0.1f, 1.4f);
            UIMotion.Add(subtitle.gameObject, 0.5f, 1f, new Vector2(0f, -20f), 0.45f, 0f);
            UIMotion.Add(play.gameObject, 0.4f, 0.8f, new Vector2(0f, -40f), 0.6f);
            UIMotion.Add(controlsButton.gameObject, 0.4f, 0.8f, new Vector2(0f, -40f), 0.7f);
            UIMotion.Add(quit.gameObject, 0.4f, 0.8f, new Vector2(0f, -40f), 0.8f);

            int best = PlayerPrefs.GetInt(HighScore.Key, 0);
            UIFactory.Label(r, "Record", "Récord: " + best, 30, TextAnchor.MiddleCenter, new Color(0.6f, 1f, 0.6f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-400f, 90f), new Vector2(400f, 140f));
            UIFactory.Label(r, "Aviso", "Videojuego académico con mensaje contra el uso de drogas · UTEQ", 22, TextAnchor.MiddleCenter,
                new Color(1f, 1f, 1f, 0.55f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-800f, 30f), new Vector2(800f, 70f));

            Image controls = UIFactory.Panel(r, "PanelControles", new Color(0.02f, 0.02f, 0.05f, 0.96f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-620f, -330f), new Vector2(620f, 330f));
            controlsPanel = controls.gameObject;
            UIMotion.Add(controlsPanel, 0.25f, 0.9f, Vector2.zero, 0f);
            UIFactory.Label(controls.transform, "Texto",
                "CONTROLES\n\n" +
                "WASD / Flechas: moverse\n" +
                "Shift: correr (te ven desde más lejos)\n" +
                "C: agacharse (te ven desde más cerca)\n" +
                "E: interactuar · leer grafitis · esconderse en contenedores\n" +
                // Error E-20: el panel no explicaba cómo avanzar diálogos ni cómo elegir en la decisión.
                "Espacio: acción en minijuegos · E / Espacio / clic: avanzar diálogos\n" +
                "Mantener TAB: saltar la conversación\n" +
                "1 / 2 o clic: elegir en la decisión · Esc: pausa\n\n" +
                "Tienes 3 intentos por nivel y un celular con poca batería.\n" +
                "Si un policía te ve, pasas pegado a él o te alcanzan, pierdes un intento.",
                30, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, new Vector2(30f, 110f), new Vector2(-30f, -30f));
            UIFactory.Button(controls.transform, "Cerrar", "Cerrar", new Vector2(0f, -260f), new Vector2(300f, 80f),
                () => controlsPanel.SetActive(false));
            controlsPanel.SetActive(false);

            play.Select();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
