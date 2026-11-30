using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTP.Tests
{
    /// <summary>
    /// Transiciones entre escenas (iris + tarjeta + sello de salida), diálogo con máquina de escribir y saltar,
    /// y la pose de carrera de los personajes.
    /// </summary>
    public sealed class TransicionesPlayModeTests
    {
        private Keyboard keyboard;

        private static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
            GameUI.Instance.Dialogue.Hide();
            GameManager.Instance.SetState(GameState.Exploracion);
        }

        private static IEnumerator WaitForTransition()
        {
            float limit = Time.realtimeSinceStartup + 10f;
            while (GameManager.Instance.IsLoading && Time.realtimeSinceStartup < limit) yield return null;
            Assert.IsFalse(GameManager.Instance.IsLoading, "La transición debe terminar");
        }

        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorBehavior;

        [SetUp]
        public void AddKeyboard()
        {
            // En modo batch el editor no tiene foco: sin esto el Input System descarta las teclas simuladas.
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
        }

        [TearDown]
        public void Cleanup()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            keyboard = null;
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorBehavior;
            if (GameManager.Instance == null) return;
            GameManager.Instance.DebugInvulnerable = false;
            GameUI.Instance.Dialogue.Hide();
            GameManager.Instance.Session.RestoreLevelStart();
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Hold(float seconds, params Key[] keys)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompleteLevel_ClosesIris_WalksOut_AndOpensInNextScene()
        {
            yield return Load(SceneNames.Cuarto);
            GameManager gm = GameManager.Instance;
            int lives = gm.Session.Lives;
            int score = gm.Session.Score;

            gm.CompleteLevel(SceneNames.Barrio);
            gm.CompleteLevel(SceneNames.Barrio); // doble disparo (dos colliders): solo cuenta una vez
            yield return null;
            Assert.IsTrue(gm.IsLoading, "Debe empezar la transición");
            Assert.IsTrue(PlayerStealth.Current.Movement.IsAutoWalking, "El personaje sale caminando");
            Assert.IsFalse(gm.CanPlayerAct, "Durante el cierre no se controla al personaje");
            gm.ReportPlayerCaught("prueba");
            Assert.AreEqual(lives, gm.Session.Lives, "Durante la transición no te pueden atrapar");
            Assert.AreEqual(score + gm.Config.levelCompletePoints, gm.Session.Score, "Los puntos del nivel se dan una sola vez");
            Assert.AreEqual(SceneNames.Cuarto, SceneManager.GetActiveScene().name, "Todavía no carga: primero se cierra el iris");

            yield return WaitForTransition();
            Assert.AreEqual(SceneNames.Barrio, SceneManager.GetActiveScene().name);
            Assert.IsFalse(SceneTransition.BlocksInput);
        }

        [UnityTest]
        public IEnumerator Retry_FromGameOver_UsesTransition_AndHidesPanelWhenBlack()
        {
            yield return Load(SceneNames.Barrio);
            GameManager gm = GameManager.Instance;
            gm.TriggerGameOver("prueba");
            gm.RetryLevel();
            yield return null;
            Assert.IsTrue(gm.IsLoading);
            yield return WaitForTransition();
            Assert.AreEqual(SceneNames.Barrio, SceneManager.GetActiveScene().name);
            Assert.AreNotEqual(GameState.GameOver, gm.State, "Al reintentar ya no se está en Game Over");
        }

        [Test]
        public void EveryPlayableScene_HasAChapterCard()
        {
            foreach (string scene in new[] { SceneNames.Cuarto, SceneNames.Barrio, SceneNames.Encrucijada,
                         SceneNames.RutaBien, SceneNames.RutaMal, SceneNames.Spot })
            {
                SceneTransition.ChapterInfo(scene, out string title, out string subtitle);
                Assert.IsNotEmpty(title, scene);
                Assert.IsNotEmpty(subtitle, scene);
            }
            SceneTransition.ChapterInfo(SceneNames.Menu, out string menuTitle, out _);
            Assert.IsEmpty(menuTitle, "Al menú se vuelve sin tarjeta");
        }

        [UnityTest]
        public IEnumerator Dialogue_FirstPressCompletesLine_SecondAdvances_TabSkipsAll()
        {
            yield return Load(SceneNames.Barrio);
            DialogueBox box = GameUI.Instance.Dialogue;
            bool done = false;
            box.Play(new[]
            {
                new DialogueLine("A", "Una línea bastante larga para que tarde en escribirse letra por letra."),
                new DialogueLine("B", "Segunda línea."),
                new DialogueLine("A", "Tercera línea.")
            }, () => done = true);
            yield return null;
            yield return null;
            Assert.IsTrue(box.IsTyping, "El texto se escribe letra por letra");

            yield return Press(Key.E);
            Assert.IsFalse(box.IsTyping, "El primer toque completa la línea");
            Assert.IsTrue(box.IsOpen);

            yield return Press(Key.E);
            Assert.IsTrue(box.IsOpen, "El segundo toque pasa a la segunda línea, no cierra");
            Assert.IsTrue(box.IsTyping, "La segunda línea empieza a escribirse");

            yield return Hold(0.8f, Key.Tab);
            Assert.IsFalse(box.IsOpen, "Mantener TAB salta toda la conversación");
            Assert.IsTrue(done, "Saltar también ejecuta lo que sigue al diálogo");
            Assert.AreEqual(GameState.Exploracion, GameManager.Instance.State);
        }

        [UnityTest]
        public IEnumerator Running_LeansForward_AndPumpsArms_WalkingDoesNot()
        {
            yield return Load(SceneNames.Barrio);
            GameManager.Instance.DebugInvulnerable = true;
            PlayerStealth.Current.Movement.Teleport(new Vector3(40f, 1f, -2.5f));
            CharacterLimbs limbs = PlayerStealth.Current.GetComponentInChildren<CharacterLimbs>();
            Assert.IsNotNull(limbs);
            Transform arm = PlayerStealth.Current.transform.Find("Visual/Rig/Modelo/Brazo_L");
            Transform hand = arm.Find("Mano");
            float handRestY = hand.localPosition.y;

            yield return Hold(0.9f, Key.LeftShift, Key.D);
            // (Hold suelta las teclas al final; la pose se mide antes de que se relaje.)
            Assert.Greater(limbs.RunBlend, 0.6f, "Corriendo se usa la pose de carrera");
            Assert.Greater(limbs.CurrentLean, 7f, "Corriendo el torso se inclina hacia adelante");
            Assert.Greater(hand.localPosition.y, handRestY + 0.05f, "Corriendo el codo se dobla (la mano sube)");

            yield return Hold(1.2f, Key.D);
            Assert.Less(limbs.RunBlend, 0.3f, "Caminando no se usa la pose de carrera");
            Assert.Less(limbs.CurrentLean, 5f, "Caminando el cuerpo va derecho");
        }
    }
}
