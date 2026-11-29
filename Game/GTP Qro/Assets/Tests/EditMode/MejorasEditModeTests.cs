using NUnit.Framework;
using UnityEngine;

namespace GTP.Tests
{
    /// <summary>Balance de la percepción de los policías (GameConfig) y claves de sonido.</summary>
    public sealed class MejorasEditModeTests
    {
        [Test]
        public void PoliceConfig_DetectsFasterUpClose_AndFasterThanBefore()
        {
            GameConfig c = GameConfig.LoadOrDefault();
            Assert.Less(c.policeTouchDetectionTime, c.policeNearDetectionTime, "Pegado debe ser lo más rápido");
            Assert.Less(c.policeNearDetectionTime, c.policeFarDetectionTime, "De cerca más rápido que lejos");
            Assert.Less(c.policeFarDetectionTime, 2f, "Antes tardaban 2 s en cualquier caso: ahora menos");
            Assert.Less(c.policeTouchRadius, c.policeProximityRadius);
            Assert.Greater(c.policeProximityRadius * c.crouchDetectionMultiplier, c.policeTouchRadius * 0.9f,
                "Agachado el radio se reduce, pero no por debajo del contacto");
            Assert.Less(c.policeInvestigateSpeed, c.walkSpeed, "El policía que investiga no debe alcanzarte caminando");
        }

        [Test]
        public void SoundKeys_AreUnique()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (System.Reflection.FieldInfo f in typeof(SoundKeys).GetFields())
            {
                var value = (string)f.GetValue(null);
                Assert.IsTrue(seen.Add(value), "Clave repetida: " + value);
                Assert.AreEqual(value.ToLowerInvariant(), value, "Las claves van en minúsculas: " + value);
            }
        }
    }
}
