using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GTP
{
    /// <summary>
    /// Transición entre escenas: un iris (círculo que se cierra sobre el personaje), una tarjeta de capítulo con el
    /// nombre del escenario mientras carga en segundo plano y el iris que se vuelve a abrir en la escena nueva.
    /// Al completar un nivel ("salida") primero aparece el sello "NIVEL COMPLETADO" y el personaje sigue caminando
    /// mientras el iris se cierra. Todo en tiempo real: funciona con el juego en pausa, en Game Over o en una decisión.
    /// </summary>
    public sealed class SceneTransition : MonoBehaviour
    {
        public static SceneTransition Instance { get; private set; }

        /// <summary>Hay una transición en curso (cerrando, cargando o abriendo).</summary>
        public static bool IsBusy => Instance != null && Instance.busy;
        /// <summary>La pantalla está cubierta (el jugador no debe moverse ni avanzar diálogos que no ve).</summary>
        public static bool BlocksInput => Instance != null && Instance.busy && Instance.phase != Phase.Opening;

        private enum Phase { Idle, Closing, Loading, Opening }

        private const float CloseSeconds = 0.5f;
        private const float CelebrateCloseSeconds = 1.0f;
        private const float OpenSeconds = 0.75f;
        private const float MinCardSeconds = 1.15f;
        private const float TitleY = 45f; // centro del título respecto al centro de la tarjeta

        private RectTransform canvasRect, hole;
        private Image top, bottom, left, right;
        private CanvasGroup card, banner;
        private Text cardTitle, cardSubtitle, bannerTitle, bannerPoints;
        private RectTransform cardLine, bannerRect;

        private bool busy;
        private Phase phase = Phase.Idle;
        private string targetScene;
        private float holeRadius; // 0..1 (1 = cubre toda la pantalla)
        private Vector2 holeCenter;

        public static SceneTransition Build(Transform canvas)
        {
            var t = canvas.gameObject.AddComponent<SceneTransition>();
            Instance = t;
            t.canvasRect = (RectTransform)canvas;

            // Iris: un "agujero" circular (textura generada) rodeado por cuatro paneles negros.
            t.hole = UIFactory.Rect(canvas, "Iris", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var holeImage = t.hole.gameObject.AddComponent<RawImage>();
            holeImage.texture = IrisTexture();
            holeImage.raycastTarget = false;
            t.top = Cover(canvas, "Arriba");
            t.bottom = Cover(canvas, "Abajo");
            t.left = Cover(canvas, "Izquierda");
            t.right = Cover(canvas, "Derecha");

            // Tarjeta de capítulo
            RectTransform cardRect = UIFactory.Rect(canvas, "Tarjeta", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-900f, -140f), new Vector2(900f, 140f));
            t.card = cardRect.gameObject.AddComponent<CanvasGroup>();
            t.card.blocksRaycasts = false;
            // Acomodo vertical: título arriba, línea en medio, subtítulo abajo (sin encimarse).
            t.cardTitle = UIFactory.Label(cardRect, "Titulo", "", 84, TextAnchor.MiddleCenter, new Color(1f, 0.8f, 0.3f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -10f), new Vector2(0f, 100f));
            t.cardTitle.fontStyle = FontStyle.Bold;
            Image line = UIFactory.Panel(cardRect, "Linea", new Color(1f, 0.8f, 0.3f, 0.8f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            line.raycastTarget = false;
            t.cardLine = line.rectTransform;
            t.cardLine.sizeDelta = new Vector2(0f, 3f);
            t.cardLine.anchoredPosition = new Vector2(0f, -28f);
            t.cardSubtitle = UIFactory.Label(cardRect, "Subtitulo", "", 32, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.8f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -95f), new Vector2(0f, -45f));
            t.cardSubtitle.fontStyle = FontStyle.Italic;
            t.card.alpha = 0f;

            // Sello de nivel completado
            Image strip = UIFactory.Panel(canvas, "NivelCompletado", new Color(0.02f, 0.02f, 0.05f, 0.85f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 60f), new Vector2(0f, 230f));
            strip.raycastTarget = false;
            t.bannerRect = strip.rectTransform;
            t.banner = strip.gameObject.AddComponent<CanvasGroup>();
            t.banner.blocksRaycasts = false;
            t.bannerTitle = UIFactory.Label(strip.transform, "Titulo", "NIVEL COMPLETADO", 76, TextAnchor.MiddleCenter,
                new Color(0.45f, 1f, 0.55f), Vector2.zero, Vector2.one, new Vector2(0f, 40f), Vector2.zero);
            t.bannerTitle.fontStyle = FontStyle.Bold;
            t.bannerPoints = UIFactory.Label(strip.transform, "Puntos", "", 32, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0f, 8f), new Vector2(0f, -110f));
            t.banner.alpha = 0f;

            t.SetIris(1f, Vector2.zero);
            return t;
        }

        /// <summary>Carga una escena con transición. Si ya hay una en curso, cambia el destino o la encadena.</summary>
        public void Go(string sceneName, bool celebrate)
        {
            if (busy && phase == Phase.Closing)
            {
                targetScene = sceneName; // todavía no se cargó: solo cambia el destino
                return;
            }
            if (busy)
            {
                StartCoroutine(Chain(sceneName));
                return;
            }
            targetScene = sceneName;
            StartCoroutine(Run(celebrate));
        }

        private IEnumerator Chain(string sceneName)
        {
            while (busy) yield return null;
            Go(sceneName, false);
        }

        private IEnumerator Run(bool celebrate)
        {
            busy = true;
            phase = Phase.Closing;

            // 1. Cierre: con sello y el personaje caminando hacia la salida, o un cierre rápido.
            if (celebrate)
            {
                PlayerStealth player = PlayerStealth.Current;
                if (player != null) player.Movement.AutoWalk(CelebrateCloseSeconds + 0.2f);
                StartCoroutine(Banner());
                yield return Wait(0.3f);
                yield return Iris(1f, 0f, CelebrateCloseSeconds, true);
            }
            else
            {
                yield return Iris(1f, 0f, CloseSeconds, true);
            }

            // 2. Pantalla negra: se limpian los paneles y se muestra la tarjeta del capítulo mientras carga.
            phase = Phase.Loading;
            GameUI.Instance?.HideAllOverlays();
            GameUI.Instance?.Hud.SetObjective("", null);
            banner.alpha = 0f;
            string sceneName = targetScene;
            ChapterInfo(sceneName, out string title, out string subtitle);
            bool showCard = !string.IsNullOrEmpty(title);
            float cardStart = Time.unscaledTime;
            Coroutine cardIn = showCard ? StartCoroutine(CardIn(title, subtitle)) : null;

            Time.timeScale = 1f;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;
            if (op == null) SceneManager.LoadScene(sceneName); // nombre inválido en el Build: no quedarse en negro

            if (showCard)
            {
                while (Time.unscaledTime - cardStart < MinCardSeconds) yield return null;
                if (cardIn != null) StopCoroutine(cardIn);
            }
            yield return null; // la cámara de la escena nueva se coloca sobre el jugador
            yield return null;

            // 3. Apertura en la escena nueva, centrada en el jugador.
            phase = Phase.Opening;
            if (showCard) StartCoroutine(FadeGroup(card, card.alpha, 0f, 0.3f));
            yield return Iris(0f, 1f, OpenSeconds, false);
            card.alpha = 0f;
            phase = Phase.Idle;
            busy = false;
        }

        private IEnumerator Banner()
        {
            int points = GameManager.Instance != null ? GameManager.Instance.Config.levelCompletePoints : 0;
            bannerPoints.text = points > 0 ? "+" + points + " puntos" : "";
            const float stamp = 0.32f;
            for (float t = 0f; t < stamp; t += Time.unscaledDeltaTime)
            {
                float k = t / stamp;
                banner.alpha = Ease.OutCubic(k * 1.5f);
                bannerTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, Ease.OutBack(k, 2.2f));
                bannerRect.localScale = new Vector3(1f, Mathf.Lerp(0.2f, 1f, Ease.OutCubic(k)), 1f);
                yield return null;
            }
            bannerTitle.rectTransform.localScale = Vector3.one;
            bannerRect.localScale = Vector3.one;
            banner.alpha = 1f;
        }

        private IEnumerator CardIn(string title, string subtitle)
        {
            cardTitle.text = title;
            cardSubtitle.text = subtitle;
            const float seconds = 0.6f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = Ease.OutCubic(t / seconds);
                card.alpha = k;
                cardTitle.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-18f, 0f, k) + TitleY);
                cardLine.sizeDelta = new Vector2(Mathf.Lerp(0f, 620f, k), 3f);
                yield return null;
            }
            card.alpha = 1f;
            cardTitle.rectTransform.anchoredPosition = new Vector2(0f, TitleY);
            cardLine.sizeDelta = new Vector2(620f, 3f);
        }

        private IEnumerator Iris(float from, float to, float seconds, bool closing)
        {
            for (float t = 0f; t < seconds; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / seconds;
                float eased = closing ? Ease.InOutCubic(k) : Ease.OutCubic(k);
                SetIris(Mathf.Lerp(from, to, eased), PlayerScreenPoint());
                yield return null;
            }
            SetIris(to, PlayerScreenPoint());
        }

        private static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        /// <summary>Centro del iris en coordenadas del lienzo: la cabeza del jugador, o el centro de la pantalla.</summary>
        private Vector2 PlayerScreenPoint()
        {
            PlayerStealth player = PlayerStealth.Current;
            Camera cam = Camera.main;
            if (player == null || cam == null) return holeCenter * 0.9f; // se desliza suave hacia el centro
            Vector3 screen = cam.WorldToScreenPoint(player.transform.position + Vector3.up * 0.5f);
            if (screen.z <= 0f) return Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            Vector2 half = canvasRect.rect.size * 0.5f;
            return new Vector2(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y, -half.y, half.y));
        }

        private void SetIris(float radius01, Vector2 center)
        {
            holeRadius = radius01;
            holeCenter = center;
            Vector2 size = canvasRect.rect.size;
            if (size.x <= 0f) size = new Vector2(1920f, 1080f);
            Vector2 half = size * 0.5f;

            // Radio que cubre la esquina más lejana desde el centro del iris (más el borde suave de la textura).
            float far = Mathf.Max(
                (center - new Vector2(-half.x, -half.y)).magnitude, (center - new Vector2(half.x, -half.y)).magnitude,
                (center - new Vector2(-half.x, half.y)).magnitude, (center - new Vector2(half.x, half.y)).magnitude);
            float diameter = radius01 >= 0.999f ? (far + 80f) * 2.4f : Mathf.Max(0f, radius01 * (far + 80f) * 2.2f);
            bool open = radius01 >= 0.999f;
            hole.gameObject.SetActive(!open);
            hole.anchoredPosition = center;
            hole.sizeDelta = new Vector2(diameter, diameter);

            // Paneles negros alrededor del agujero (coordenadas del lienzo, origen al centro).
            float r = diameter * 0.5f;
            float xMin = center.x - r, xMax = center.x + r, yMin = center.y - r, yMax = center.y + r;
            Place(top, -half.x, yMax, half.x, half.y + 2f, !open);
            Place(bottom, -half.x, -half.y - 2f, half.x, yMin, !open);
            Place(left, -half.x - 2f, yMin, xMin, yMax, !open);
            Place(right, xMax, yMin, half.x + 2f, yMax, !open);
        }

        private static void Place(Image panel, float x0, float y0, float x1, float y1, bool visible)
        {
            bool show = visible && x1 > x0 && y1 > y0;
            panel.gameObject.SetActive(show);
            if (!show) return;
            RectTransform rt = panel.rectTransform;
            rt.anchoredPosition = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
            rt.sizeDelta = new Vector2(x1 - x0, y1 - y0);
        }

        private static Image Cover(Transform canvas, string name)
        {
            Image image = UIFactory.Panel(canvas, name, Color.black, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            image.raycastTarget = true; // mientras cubre la pantalla, no se puede hacer clic en botones de atrás
            image.gameObject.SetActive(false);
            return image;
        }

        /// <summary>Textura del iris: negro afuera del círculo, transparente adentro, con borde suave.</summary>
        private static Texture2D IrisTexture()
        {
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Iris" };
            var pixels = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c; // 0 centro, 1 borde
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1f, d));
                pixels[y * n + x] = new Color32(0, 0, 0, (byte)(a * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>Nombre del capítulo que se muestra al cargar cada escenario.</summary>
        public static void ChapterInfo(string sceneName, out string title, out string subtitle)
        {
            switch (sceneName)
            {
                case SceneNames.Cuarto: title = "El Cuarto"; subtitle = "Una noche cualquiera... o eso parecía"; break;
                case SceneNames.Barrio: title = "El Barrio"; subtitle = "De noche, la calle tiene ojos"; break;
                case SceneNames.Encrucijada: title = "La Encrucijada"; subtitle = "Una decisión. Sin vuelta atrás."; break;
                case SceneNames.RutaBien: title = "Ruta del Bien"; subtitle = "No tienes que ir solo"; break;
                case SceneNames.RutaMal: title = "Ruta del Mal"; subtitle = "El camino fácil nunca lo es"; break;
                case SceneNames.Spot: title = "El Spot"; subtitle = "Ya casi amanece"; break;
                default: title = ""; subtitle = ""; break;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
