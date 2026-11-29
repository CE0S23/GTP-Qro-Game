using NUnit.Framework;

namespace GTP.Tests
{
    /// <summary>Parte 2 (pruebas y correcciones): reglas de la sesión corregidas tras el reporte de pruebas.</summary>
    public sealed class Parte2EditModeTests
    {
        [Test]
        public void RestoreLevelStart_WithAlmostEmptyBattery_GivesMinimumToRetry()
        {
            // E-01: el nivel empezó con 0.5 % y el jugador se quedó sin batería.
            var s = new GameSession(3, 12f);
            s.DrainBattery(11.5f);
            s.MarkLevelStart();
            s.DrainBattery(1f);
            Assert.AreEqual(0f, s.Battery, 0.001f);

            s.RestoreLevelStart();
            Assert.AreEqual(GameSession.MinRetryBattery, s.Battery, 0.001f,
                "Reintentar con casi 0 % llevaba a otro Game Over seguro");
        }

        [Test]
        public void RestoreLevelStart_WithEnoughBattery_KeepsLevelStartValue()
        {
            var s = new GameSession(3, 12f);
            s.DrainBattery(2f);
            s.MarkLevelStart();
            s.DrainBattery(6f);
            s.RestoreLevelStart();
            Assert.AreEqual(10f, s.Battery, 0.001f);
        }

        [Test]
        public void RefillLives_RestoresMaxLives_AndNotifiesOnlyWhenChanged()
        {
            // E-03: 3 intentos por nivel.
            var s = new GameSession(3, 12f);
            int notifications = 0;
            s.LivesChanged += _ => notifications++;

            s.RefillLives();
            Assert.AreEqual(0, notifications, "Con intentos completos no hay nada que notificar");

            s.LoseLife();
            s.LoseLife();
            notifications = 0;
            s.RefillLives();
            Assert.AreEqual(3, s.Lives);
            Assert.AreEqual(1, notifications);
            Assert.AreEqual(2, s.Detections, "Rellenar intentos no borra las detecciones del resumen final");
        }

        [Test]
        public void PlayTime_Accumulates_SurvivesRetry_AndFormatsAsMinutes()
        {
            var s = new GameSession(3, 12f);
            s.AddPlayTime(200f);
            s.AddPlayTime(-5f);
            s.MarkLevelStart();
            s.AddPlayTime(125.6f);
            s.RestoreLevelStart();
            Assert.AreEqual(325.6f, s.PlayTimeSeconds, 0.001f, "Reintentar también es tiempo jugado");
            Assert.AreEqual("5:25", GameSession.FormatTime(s.PlayTimeSeconds));
            Assert.AreEqual("0:07", GameSession.FormatTime(7.9f));
        }
    }
}
