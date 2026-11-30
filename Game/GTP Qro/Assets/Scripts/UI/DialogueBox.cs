using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GTP
{
    /// <summary>
    /// Caja de diálogo / pensamientos. Pausa la tensión mientras está abierta (estado Narrativa).
    /// La caja entra deslizándose, el texto se escribe letra por letra (E / Espacio / clic lo completa y,
    /// ya completo, pasa a la siguiente línea) y manteniendo TAB se salta toda la conversación.
    /// </summary>
    public sealed class DialogueBox : MonoBehaviour
    {
        private const float CharsPerSecond = 52f;
        private const float HoldToSkipSeconds = 0.6f;

        private GameObject root;
        private Text speakerText, bodyText, continueText, skipText;
        private RectTransform skipFill;
        private UIMotion boxMotion, speakerMotion;
        private DialogueLine[] lines;
        private int index;
        private Action onComplete;
        private bool keepState;
        private int openedFrame;
        private float typed;      // caracteres visibles de la línea actual
        private float skipHeld;   // segundos con TAB presionado
        private string lastSpeaker;

        public bool IsOpen => root.activeSelf;
        /// <summary>La línea actual todavía se está escribiendo.</summary>
        public bool IsTyping => IsOpen && lines != null && typed < CurrentText.Length;
        private string CurrentText => lines[index].text ?? "";

        public static DialogueBox Build(Transform canvas)
        {
            var box = canvas.gameObject.AddComponent<DialogueBox>();
            Image panel = UIFactory.Panel(canvas, "Caja", new Color(0.03f, 0.03f, 0.07f, 0.93f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-760f, 30f), new Vector2(760f, 290f));
            box.root = panel.gameObject;
            // Borde superior de color: le da cuerpo a la caja.
            UIFactory.Panel(panel.transform, "Borde", new Color(1f, 0.8f, 0.3f, 0.85f), new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -4f), Vector2.zero).raycastTarget = false;
            box.speakerText = UIFactory.Label(panel.transform, "Hablante", "", 32, TextAnchor.UpperLeft, new Color(1f, 0.8f, 0.3f),
                Vector2.zero, Vector2.one, new Vector2(36f, 20f), new Vector2(-36f, -18f));
            box.speakerText.fontStyle = FontStyle.Bold;
            box.bodyText = UIFactory.Label(panel.transform, "Texto", "", 34, TextAnchor.UpperLeft, Color.white,
                Vector2.zero, Vector2.one, new Vector2(36f, 20f), new Vector2(-36f, -66f));
            box.continueText = UIFactory.Label(panel.transform, "Continuar", "E / Espacio / clic  ▼", 20, TextAnchor.LowerRight,
                new Color(1f, 1f, 1f, 0.5f), Vector2.zero, Vector2.one, new Vector2(36f, 14f), new Vector2(-36f, -14f));

            // Saltar: "Mantén TAB para saltar" con una barra que se llena.
            box.skipText = UIFactory.Label(panel.transform, "Saltar", "Mantén TAB para saltar", 20, TextAnchor.LowerLeft,
                new Color(1f, 1f, 1f, 0.4f), Vector2.zero, Vector2.one, new Vector2(36f, 14f), new Vector2(-36f, -14f));
            Image skipBg = UIFactory.Panel(panel.transform, "SaltarFondo", new Color(1f, 1f, 1f, 0.12f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(36f, 8f), new Vector2(256f, 12f));
            skipBg.raycastTarget = false;
            Image fill = UIFactory.Panel(skipBg.transform, "Nivel", new Color(1f, 0.8f, 0.3f), Vector2.zero, new Vector2(0f, 1f));
            fill.raycastTarget = false;
            box.skipFill = fill.rectTransform;

            box.boxMotion = UIMotion.Add(box.root, 0.28f, 0.96f, new Vector2(0f, -60f), 0f, 0f);
            box.speakerMotion = UIMotion.Add(box.speakerText.gameObject, 0.22f, 0.85f, new Vector2(-24f, 0f), 0f, 1.6f);
            box.root.SetActive(false);
            return box;
        }

        /// <param name="keepState">true: no cambia el estado de juego (se usa durante el Final).</param>
        public void Play(DialogueLine[] dialogue, Action completed, bool keepState = false)
        {
            if (dialogue == null || dialogue.Length == 0)
            {
                completed?.Invoke();
                return;
            }

            lines = dialogue;
            index = 0;
            onComplete = completed;
            this.keepState = keepState;
            openedFrame = Time.frameCount;
            skipHeld = 0f;
            lastSpeaker = null;
            bool wasOpen = root.activeSelf;
            root.SetActive(true);
            if (wasOpen) boxMotion.Restart();
            // Error E-16: un pensamiento previo quedaba oculto detrás de la caja y se perdía a medias.
            GameUI.Instance?.Hud.ClearThought();
            ShowLine();
            if (!keepState) GameManager.Instance?.SetState(GameState.Narrativa);
        }

        public void Hide()
        {
            root.SetActive(false);
            onComplete = null;
        }

        private void ShowLine()
        {
            DialogueLine line = lines[index];
            speakerText.text = line.speaker;
            if (line.speaker != lastSpeaker) speakerMotion.Restart(); // el nombre "salta" cuando cambia quien habla
            lastSpeaker = line.speaker;
            typed = 0f;
            bodyText.text = "";
        }

        private void Update()
        {
            if (!root.activeSelf || lines == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // Mientras la pantalla está cubierta por la transición, el texto espera y no se aceptan teclas.
            if (SceneTransition.BlocksInput) return;

            string full = CurrentText;
            if (typed < full.Length)
            {
                typed = Mathf.Min(full.Length, typed + CharsPerSecond * dt);
                bodyText.text = full.Substring(0, Mathf.FloorToInt(typed));
            }

            bool typing = typed < full.Length;
            // ▼ parpadea cuando ya se puede continuar.
            float blink = typing ? 0.15f : 0.35f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
            continueText.color = new Color(1f, 1f, 1f, blink);

            if (Time.frameCount == openedFrame) return;

            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;

            // Saltar toda la conversación manteniendo TAB.
            bool holdingSkip = k != null && k.tabKey.isPressed;
            skipHeld = holdingSkip ? skipHeld + dt : Mathf.MoveTowards(skipHeld, 0f, dt * 3f);
            skipFill.anchorMax = new Vector2(Mathf.Clamp01(skipHeld / HoldToSkipSeconds), 1f);
            skipText.color = new Color(1f, 1f, 1f, holdingSkip ? 0.85f : 0.4f);
            if (skipHeld >= HoldToSkipSeconds)
            {
                GameAudio.Play(SoundKeys.Dialogue, 0.35f);
                Finish();
                return;
            }

            bool advance = (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                           || (m != null && m.leftButton.wasPressedThisFrame);
            if (!advance) return;

            if (typing)
            {
                // Primer toque: completa la línea de golpe.
                typed = full.Length;
                bodyText.text = full;
                return;
            }

            index++;
            GameAudio.Play(SoundKeys.Dialogue, 0.35f);
            if (index < lines.Length)
            {
                ShowLine();
                return;
            }
            Finish();
        }

        private void Finish()
        {
            Action callback = onComplete;
            Hide();
            if (!keepState && GameManager.Instance != null && GameManager.Instance.State == GameState.Narrativa)
                GameManager.Instance.SetState(GameState.Exploracion);
            callback?.Invoke();
        }
    }
}
