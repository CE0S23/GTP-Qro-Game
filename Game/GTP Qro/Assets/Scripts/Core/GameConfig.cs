using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Contenedor de datos de balance (ScriptableObject). Ningún valor de balance vive en la escena:
    /// se edita en Assets/Resources/GameConfig.asset sin tocar código.
    /// </summary>
    [CreateAssetMenu(menuName = "GTP/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Intentos (vidas) y batería")]
        [Min(1)] public int startLives = 3;
        [Range(1f, 100f)] public float startBattery = 12f;
        [Tooltip("Porcentaje de batería que se consume por minuto en exploración.")]
        [Min(0f)] public float batteryDrainPerMinute = 1.2f;
        [Min(0f)] public float batteryPickupAmount = 3f;

        [Header("Jugador")]
        [Min(0f)] public float walkSpeed = 4f;
        [Min(1f)] public float runMultiplier = 1.6f;
        [Range(0.1f, 1f)] public float crouchMultiplier = 0.5f;
        [Range(0.1f, 1f)] public float crouchDetectionMultiplier = 0.6f;
        [Min(1f)] public float runDetectionMultiplier = 1.25f;

        [Header("Sigilo")]
        [Tooltip("Segundos de exposición continua para que te detecte el foco del helicóptero (antes 2 s para todo).")]
        [Min(0.1f)] public float detectionTime = 1.2f;
        [Min(0f)] public float invulnerabilityAfterRespawn = 2f;

        [Header("Policías: percepción y captura")]
        [Tooltip("Segundos para que un policía te detecte en el borde de su cono de visión (lejos).")]
        [Min(0.1f)] public float policeFarDetectionTime = 1.1f;
        [Tooltip("Segundos para detectarte de cerca (dentro del radio de cercanía o al inicio del cono).")]
        [Min(0.05f)] public float policeNearDetectionTime = 0.35f;
        [Tooltip("Radio (m) en el que un policía te percibe aunque estés fuera de su cono (caminando). " +
                 "Se multiplica por el factor de agacharse (0.6) o de correr (1.25).")]
        [Min(0.5f)] public float policeProximityRadius = 2.6f;
        [Tooltip("Pegado al policía (m): te detecta casi al instante aunque vayas agachado.")]
        [Min(0.3f)] public float policeTouchRadius = 1.4f;
        [Tooltip("Segundos de detección cuando estás pegado al policía.")]
        [Min(0.05f)] public float policeTouchDetectionTime = 0.15f;
        [Tooltip("Velocidad (m/s) con la que el policía se acerca a ti mientras sospecha.")]
        [Min(0f)] public float policeInvestigateSpeed = 3.2f;
        [Tooltip("Segundos que busca donde te vio por última vez antes de volver a su ronda.")]
        [Min(0f)] public float policeSearchTime = 3f;
        [Tooltip("Sospecha que se pierde por segundo cuando ya no te ve (1 = de llena a vacía en 1 s).")]
        [Min(0.05f)] public float suspicionDecayPerSecond = 0.45f;

        [Header("Sonido")]
        [Range(0f, 1f)] public float sfxVolume = 0.9f;
        [Tooltip("Volumen de la música de fondo (Resources/Musica). Bajo para que no tape los efectos ni los diálogos.")]
        [Range(0f, 1f)] public float musicVolume = 0.25f;

        [Header("Puntaje")]
        public int graffitiPoints = 100;
        public int pickupPoints = 50;
        public int stealthBonusPoints = 200;
        public int levelCompletePoints = 100;
        public int minigamePoints = 150;
        public int detectionPenalty = 50;
        public int endBonusPerBatteryPercent = 20;
        public int endBonusPerLife = 100;

        public static GameConfig LoadOrDefault()
        {
            GameConfig config = Resources.Load<GameConfig>("GameConfig");
            return config != null ? config : CreateInstance<GameConfig>();
        }
    }
}
