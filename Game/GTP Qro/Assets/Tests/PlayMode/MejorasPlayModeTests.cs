using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTP.Tests
{
    /// <summary>
    /// Mejoras de diseño, policías y sonido: detección por cercanía (aunque no estés en el cono), detección más rápida
    /// de cerca, búsqueda tras perder al jugador, pasos con sonido y audífonos del cuarto.
    /// En el Barrio, Policia_A patrulla en x = 72; aquí se detiene su ronda y se coloca mirando al norte (+Z).
    /// </summary>
    public sealed class MejorasPlayModeTests
    {
        private static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
            GameUI.Instance.Dialogue.Hide();
            GameManager.Instance.SetState(GameState.Exploracion);
        }

        [TearDown]
        public void ResetSession()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.DebugInvulnerable = false;
            if (PlayerStealth.Current != null)
            {
                if (PlayerStealth.Current.IsHidden) PlayerStealth.Current.ExitHiding();
                PlayerStealth.Current.Movement.SetCrouching(false);
            }
            GameManager.Instance.Session.RestoreLevelStart();
        }

        /// <summary>Policía A quieto en (72, z) mirando al norte; el otro policía se apaga para no interferir.</summary>
        private static PoliceVisionCone PlaceCop(float z)
        {
            GameObject.Find("Policia_B").SetActive(false);
            GameObject cop = GameObject.Find("Policia_A");
            cop.GetComponent<PatrolRoute>().enabled = false;
            var body = cop.GetComponent<Rigidbody>();
            body.position = new Vector3(72f, 1f, z);
            // El Rigidbody interpola: sin esto, hasta el siguiente paso de física el transform regresaba a la pose
            // de patrulla y, a veces, el policía "veía" al jugador (pruebas intermitentes, ~3 de cada 25).
            body.rotation = Quaternion.LookRotation(Vector3.forward);
            body.interpolation = RigidbodyInterpolation.None;
            cop.transform.SetPositionAndRotation(new Vector3(72f, 1f, z), Quaternion.LookRotation(Vector3.forward));
            Physics.SyncTransforms();
            return cop.GetComponent<PoliceVisionCone>();
        }

        private static void PutPlayer(float x, float z)
        {
            PlayerStealth.Current.Movement.Teleport(new Vector3(x, 1f, z));
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator Police_DetectsPlayer_PassingRightBehindHim_OutsideTheCone()
        {
            yield return Load(SceneNames.Barrio);
            GameManager.Instance.DebugInvulnerable = true;
            PoliceVisionCone cop = PlaceCop(-2f);
            PutPlayer(72f, -3.8f); // 1.8 m a su espalda: fuera del cono, dentro del radio de cercanía
            yield return null;
            yield return null;
            Assert.IsTrue(cop.SeesPlayer, "Pasar pegado a la espalda de un policía debe detectarse");
        }

        [UnityTest]
        public IEnumerator Police_IgnoresPlayer_BehindHim_AtSafeDistance()
        {
            yield return Load(SceneNames.Barrio);
            GameManager.Instance.DebugInvulnerable = true;
            PoliceVisionCone cop = PlaceCop(-2f);
            PutPlayer(72f, -6f); // 4 m a su espalda
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsFalse(cop.SeesPlayer, "A 4 m por la espalda (fuera del cono y del radio) no debe verlo");
            Assert.AreEqual(0f, cop.Suspicion01, 0.0001f);
        }

        [UnityTest]
        public IEnumerator Crouching_ShrinksProximityRadius_SoYouCanSneakBehind()
        {
            yield return Load(SceneNames.Barrio);
            GameManager.Instance.DebugInvulnerable = true;
            PoliceVisionCone cop = PlaceCop(-2f);
            PutPlayer(72f, -4.1f); // 2.1 m detrás
            PlayerStealth.Current.Movement.SetCrouching(true); // (Teleport quita el agachado)
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(cop.SeesPlayer, "Agachado a 2.1 m por la espalda puedes pasar");
            float crouched = cop.CurrentProximityRadius;

            PlayerStealth.Current.Movement.SetCrouching(false);
            yield return null;
            yield return null;
            Assert.Greater(cop.CurrentProximityRadius, crouched, "De pie el radio de cercanía es mayor");
            Assert.IsTrue(cop.SeesPlayer, "Caminando, a 2.1 m por la espalda te percibe");
        }

        [UnityTest]
        public IEnumerator CloseDetection_CatchesFast_FarDetection_TakesLonger()
        {
            yield return Load(SceneNames.Barrio);
            GameManager gm = GameManager.Instance;
            int lives = gm.Session.Lives;
            yield return new WaitForSeconds(1.1f); // invulnerabilidad al cargar la escena
            PoliceVisionCone cop = PlaceCop(-2f);
            PutPlayer(72f, -1f); // 1 m enfrente: prácticamente pegado
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(lives - 1, gm.Session.Lives, "Pegado a un policía te atrapa casi al instante (antes tardaba 2 s)");

            yield return Load(SceneNames.Barrio);
            lives = gm.Session.Lives;
            yield return new WaitForSeconds(1.1f);
            cop = PlaceCop(-2f);
            PutPlayer(72f, 4f); // 6 m enfrente, cerca del borde del cono
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(lives, gm.Session.Lives, "Lejos, la detección no es instantánea");
            Assert.Greater(cop.Suspicion01, 0f, "Pero ya está sospechando");
            Assert.AreEqual(PoliceVisionCone.Mode.Alerta, cop.CurrentMode);
        }

        [UnityTest]
        public IEnumerator Police_LosesPlayer_SearchesLastPosition_ThenReturnsToPatrol()
        {
            yield return Load(SceneNames.Barrio);
            GameManager.Instance.DebugInvulnerable = true;
            PoliceVisionCone cop = PlaceCop(-2f);
            PutPlayer(72f, 3f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(PoliceVisionCone.Mode.Alerta, cop.CurrentMode);

            PutPlayer(60f, 0f); // fuera de su vista
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(PoliceVisionCone.Mode.Busqueda, cop.CurrentMode, "Al perderte va a buscarte");

            float limit = Time.time + 10f;
            while (cop.CurrentMode != PoliceVisionCone.Mode.Patrulla && Time.time < limit) yield return null;
            Assert.AreEqual(PoliceVisionCone.Mode.Patrulla, cop.CurrentMode, "Después de buscar regresa a su ronda");
            Vector3 p = cop.transform.position;
            Assert.Greater(p.z, -1.5f, "Fue hacia donde te vio por última vez (al norte de su posición)");
        }

        [UnityTest]
        public IEnumerator Audio_LoadsSounds_AndPlayerFootstepsPlay()
        {
            yield return Load(SceneNames.Barrio);
            Assert.IsNotNull(GameAudio.Instance, "GameManager debe crear GameAudio");
            Assert.Greater(GameAudio.Instance.ClipCount, 20, "Faltan los sonidos provisionales (Resources/SFX_Provisionales)");
            Assert.IsTrue(GameAudio.Has("paso_concreto"));
            Assert.IsTrue(GameAudio.Has(SoundKeys.PoliceAlert));

            var steps = PlayerStealth.Current.GetComponent<Footsteps>();
            Assert.IsNotNull(steps);
            int before = steps.StepsPlayed;
            Rigidbody body = PlayerStealth.Current.GetComponent<Rigidbody>();
            for (int i = 0; i < 60; i++)
            {
                body.MovePosition(body.position + Vector3.right * 4f * Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }
            yield return null;
            Assert.Greater(steps.StepsPlayed, before, "Caminar debe sonar a pasos");
        }

        [Test]
        public void SoundKey_StripsVariantNumber()
        {
            Assert.AreEqual("paso_concreto", GameAudio.KeyOf("paso_concreto_3"));
            Assert.AreEqual("brinco", GameAudio.KeyOf("Brinco"));
            Assert.AreEqual("policia_alerta", GameAudio.KeyOf("policia_alerta"));
        }

        [UnityTest]
        public IEnumerator Cuarto_TakingHeadphones_PutsThemOnThePlayer()
        {
            yield return Load(SceneNames.Cuarto);
            Transform worn = PlayerStealth.Current.transform.Find("Visual/Rig/Modelo/Audifonos");
            Assert.IsNotNull(worn, "El personaje debe tener el grupo Audifonos");
            Assert.IsFalse(worn.gameObject.activeSelf, "Empiezan en la cama, no en el cuello");

            GameObject prop = GameObject.Find("Audifonos");
            var talk = prop.GetComponent<NarrativeInteractable>();
            talk.OnFirstFinished.Invoke();
            yield return null;
            Assert.IsTrue(worn.gameObject.activeSelf, "Al tomarlos aparecen en el cuello");
            Assert.IsFalse(prop.activeSelf, "Y ya no están en la cama");
        }
    }
}
