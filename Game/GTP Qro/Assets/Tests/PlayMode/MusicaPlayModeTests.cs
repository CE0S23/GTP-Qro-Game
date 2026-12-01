using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTP.Tests
{
    /// <summary>
    /// Música de fondo: arranca solo con audífonos + celular (en cualquier orden), suena bajito, sigue al cambiar de
    /// escena y se apaga al volver al menú.
    /// </summary>
    public sealed class MusicaPlayModeTests
    {
        private static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
            GameUI.Instance.Dialogue.Hide();
            GameManager.Instance.SetState(GameState.Exploracion);
        }

        /// <summary>Por componente y no con GameObject.Find: la interfaz también tiene un objeto llamado "Celular".</summary>
        private static NarrativeInteractable Find(string name)
        {
            foreach (var talk in Object.FindObjectsByType<NarrativeInteractable>(FindObjectsSortMode.None))
                if (talk.name == name) return talk;
            Assert.Fail("No hay un NarrativeInteractable llamado " + name);
            return null;
        }

        [Test]
        public void Playlist_HasFiveTracksInOrder()
        {
            AudioClip[] clips = Resources.LoadAll<AudioClip>(GameMusic.Folder);
            Assert.AreEqual(5, clips.Length, "Resources/Musica debe tener los 5 beats");
            foreach (AudioClip clip in clips)
                Assert.That(clip.length, Is.EqualTo(90f).Within(0.5f), clip.name + " debe durar 1:30");
        }

        [UnityTest]
        public IEnumerator Cuarto_PhoneWithoutHeadphones_StaysSilent()
        {
            yield return Load(SceneNames.Cuarto);
            Find("Celular").OnFirstFinished.Invoke();
            yield return null;
            Assert.IsFalse(GameMusic.Instance.IsPlaying, "Sin audífonos no hay música");
        }

        [UnityTest]
        public IEnumerator Cuarto_HeadphonesThenPhone_StartsFirstTrackQuietly()
        {
            yield return Load(SceneNames.Cuarto);
            Find("Audifonos").OnFirstFinished.Invoke();
            yield return null;
            Assert.IsFalse(GameMusic.Instance.IsPlaying, "Con los audífonos solos todavía no suena");

            Find("Celular").OnFirstFinished.Invoke();
            yield return null;
            Assert.IsTrue(GameMusic.Instance.IsPlaying, "Audífonos + celular: empieza la música");
            StringAssert.StartsWith("01_", GameMusic.Instance.CurrentClip.name);
            Assert.LessOrEqual(GameMusic.Instance.Volume, 0.4f, "La música va de fondo, con poco volumen");

            yield return Load(SceneNames.Barrio);
            Assert.IsTrue(GameMusic.Instance.IsPlaying, "La música sigue al salir del cuarto");

            yield return Load(SceneNames.Menu);
            yield return new WaitForSecondsRealtime(2f);
            Assert.IsFalse(GameMusic.Instance.IsPlaying, "En el menú se apaga");
        }
    }
}
