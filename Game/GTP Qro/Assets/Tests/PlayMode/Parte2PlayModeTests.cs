using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTP.Tests
{
    /// <summary>
    /// Parte 2: pruebas de regresión de los errores corregidos del reporte de pruebas
    /// (Memoria/GDD_GTP/Reporte de Pruebas (SA 1.4).md).
    /// </summary>
    public sealed class Parte2PlayModeTests
    {
        private static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
        }

        private static void SkipDialogue()
        {
            GameUI.Instance.Dialogue.Hide();
            GameManager.Instance.SetState(GameState.Exploracion);
        }

        [TearDown]
        public void ResetSession()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.DebugInvulnerable = false;
            if (PlayerStealth.Current != null && PlayerStealth.Current.IsHidden)
                PlayerStealth.Current.ExitHiding();
            GameManager.Instance.Session.RestoreLevelStart();
        }

        [UnityTest]
        public IEnumerator E03_NewLevel_RefillsLives()
        {
            yield return Load(SceneNames.Cuarto);
            SkipDialogue();
            GameSession session = GameManager.Instance.Session;
            session.LoseLife();
            Assert.AreEqual(session.MaxLives - 1, session.Lives);

            GameManager.Instance.CompleteLevel(SceneNames.Barrio);
            // La salida tiene transición (sello + iris + tarjeta del capítulo): se espera a que termine.
            float limit = Time.realtimeSinceStartup + 10f;
            while (GameManager.Instance.IsLoading && Time.realtimeSinceStartup < limit) yield return null;
            Assert.IsFalse(GameManager.Instance.IsLoading, "La transición debe terminar");
            Assert.AreEqual(SceneNames.Barrio, SceneManager.GetActiveScene().name);
            Assert.AreEqual(session.MaxLives, session.Lives, "Cada nivel empieza con 3 intentos");
        }

        [UnityTest]
        public IEnumerator E04_Chaser_LosesTrackWhenPlayerHides_AndDoesNotReactivateAtOnce()
        {
            yield return Load(SceneNames.Barrio);
            SkipDialogue();
            GameManager.Instance.DebugInvulnerable = true;
            ChaserNPC mugger = GameObject.Find("Asaltante").GetComponent<ChaserNPC>();
            HidingSpot container = GameObject.Find("Contenedor_01").GetComponent<HidingSpot>();
            PlayerStealth player = PlayerStealth.Current;

            player.Movement.Teleport(new Vector3(39.5f, 1f, 0.6f));
            mugger.Activate();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(mugger.IsChasing);

            player.EnterHiding(container);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(mugger.IsChasing, "Escondido en el contenedor, el perseguidor pierde el rastro");

            player.ExitHiding();
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(mugger.IsChasing, "Al salir no debe reactivarse de inmediato (espera antes de volver a perseguir)");
        }

        [UnityTest]
        public IEnumerator E11_HiddenPlayer_CannotBePushed()
        {
            yield return Load(SceneNames.Barrio);
            SkipDialogue();
            PlayerStealth player = PlayerStealth.Current;
            Rigidbody body = player.GetComponent<Rigidbody>();
            RigidbodyConstraints original = body.constraints;
            HidingSpot container = GameObject.Find("Contenedor_01").GetComponent<HidingSpot>();

            player.EnterHiding(container);
            Vector3 before = body.position;
            body.AddForce(Vector3.right * 50f, ForceMode.VelocityChange);
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.Less(Vector3.Distance(before, body.position), 0.01f, "Escondido, nada debe mover al jugador");

            player.ExitHiding();
            Assert.AreEqual(original, body.constraints, "Al salir se restauran las restricciones originales");
        }

        [UnityTest]
        public IEnumerator E10_Companion_DoesNotShieldPlayerFromPolice()
        {
            yield return Load(SceneNames.RutaMal);
            SkipDialogue();
            GameManager.Instance.DebugInvulnerable = true;

            GameObject raid = null;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == "Redada") raid = root;
            Assert.IsNotNull(raid, "No se encontró la Redada");
            raid.SetActive(true);
            foreach (Transform child in raid.transform)
                child.gameObject.SetActive(child.name == "Policia_R1");

            Transform police = raid.transform.Find("Policia_R1");
            police.GetComponent<PatrolRoute>().enabled = false;
            police.SetPositionAndRotation(new Vector3(28f, 1f, -4f), Quaternion.LookRotation(Vector3.forward));

            GameObject orlando = GameObject.Find("Orlando");
            orlando.GetComponent<CompanionFollower>().enabled = false;
            orlando.GetComponent<Rigidbody>().position = new Vector3(28f, 1f, -1.5f);
            orlando.transform.position = new Vector3(28f, 1f, -1.5f);

            PlayerStealth.Current.Movement.Teleport(new Vector3(28f, 1f, 1f));
            Physics.SyncTransforms();
            yield return null;
            yield return null;

            Assert.IsTrue(police.GetComponent<PoliceVisionCone>().SeesPlayer,
                "Orlando entre el policía y el jugador no debe tapar la línea de visión");
        }
    }
}
