using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Balanceo de brazos y piernas de los personajes estilizados (GDD §4.7: caminar, correr y agachado).
    /// Complementa el Blend Tree de <see cref="LocomotionAnimator"/>: el Animator mueve el cuerpo completo
    /// (rebote y estiramiento) y este componente hace el ciclo de pasos con la misma velocidad medida.
    /// Cada forma de moverse se ve distinta:
    /// - Caminar: brazos colgando que se balancean poco, cuerpo derecho.
    /// - Correr: el torso se inclina hacia adelante, los codos se doblan (las manos suben al pecho) y los brazos
    ///   bombean con fuerza y un poco abiertos; zancada más larga y piernas que suben más.
    /// - Agachado: cuerpo encorvado, brazos al frente y pasos cortos y cautelosos.
    /// Con el juego en pausa o en diálogo (timeScale 0) se queda quieto.
    /// </summary>
    public sealed class CharacterLimbs : MonoBehaviour
    {
        [SerializeField] private Transform leftLeg, rightLeg, leftArm, rightArm;
        [Tooltip("Ángulo máximo de las piernas al caminar (grados).")]
        [SerializeField, Range(0f, 60f)] private float legAngle = 30f;
        [SerializeField, Range(0f, 60f)] private float armAngle = 24f;
        [Tooltip("Pasos por metro recorrido (frecuencia del ciclo).")]
        [SerializeField, Min(0.1f)] private float stepsPerMeter = 0.85f;

        [Header("Correr")]
        [SerializeField, Range(0f, 80f)] private float runLegAngle = 50f;
        [SerializeField, Range(0f, 90f)] private float runArmAngle = 58f;
        [Tooltip("Inclinación del torso hacia adelante al correr (grados).")]
        [SerializeField, Range(0f, 30f)] private float runLean = 13f;
        [Tooltip("Rapidez desde la que empieza a verse la carrera y en la que ya es completa (m/s).")]
        [SerializeField] private Vector2 runSpeedRange = new Vector2(4.4f, 6f);

        [Header("Agachado")]
        [SerializeField, Range(0f, 40f)] private float crouchLean = 20f;

        private LocomotionAnimator locomotion;
        private PlayerMovement playerMovement;
        private Transform model;
        private Transform leftHand, rightHand, leftSleeve, rightSleeve;
        private Vector3 handRestL, handRestR, sleeveRestPosL, sleeveRestPosR, sleeveRestScaleL, sleeveRestScaleR;
        private float phase;
        private float amount;
        private float run;    // 0 caminando … 1 corriendo (suavizado)
        private float crouch; // 0 de pie … 1 agachado (suavizado)
        private float lean;

        /// <summary>0..1: qué tanto se está viendo la pose de carrera (para pruebas y efectos).</summary>
        public float RunBlend => run;
        public float CurrentLean => lean;

        public void Configure(Transform legL, Transform legR, Transform armL, Transform armR)
        {
            leftLeg = legL;
            rightLeg = legR;
            leftArm = armL;
            rightArm = armR;
        }

        private void Awake()
        {
            locomotion = GetComponent<LocomotionAnimator>();
            playerMovement = GetComponentInParent<PlayerMovement>();
            model = leftArm != null ? leftArm.parent : null;
            CacheArm(leftArm, out leftHand, out leftSleeve, out handRestL, out sleeveRestPosL, out sleeveRestScaleL);
            CacheArm(rightArm, out rightHand, out rightSleeve, out handRestR, out sleeveRestPosR, out sleeveRestScaleR);
        }

        private static void CacheArm(Transform arm, out Transform hand, out Transform sleeve, out Vector3 handRest,
                                     out Vector3 sleevePos, out Vector3 sleeveScale)
        {
            hand = arm != null ? arm.Find("Mano") : null;
            sleeve = arm != null ? arm.Find("Manga") : null;
            handRest = hand != null ? hand.localPosition : Vector3.zero;
            sleevePos = sleeve != null ? sleeve.localPosition : Vector3.zero;
            sleeveScale = sleeve != null ? sleeve.localScale : Vector3.one;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || locomotion == null) return;

            float speed = locomotion.MeasuredSpeed;
            bool crouching = playerMovement != null && playerMovement.IsCrouching;
            float runTarget = Mathf.InverseLerp(runSpeedRange.x, runSpeedRange.y, speed);
            if (playerMovement != null && !playerMovement.IsRunning) runTarget = Mathf.Min(runTarget, 0.25f);
            run = Mathf.MoveTowards(run, runTarget, dt * 5f);
            crouch = Mathf.MoveTowards(crouch, crouching ? 1f : 0f, dt * 6f);

            // Intensidad del balanceo: 0 quieto, 1 caminando (4 m/s), un poco más corriendo.
            float moving = Mathf.Clamp(speed / 4f, 0f, 1.3f);
            if (crouching) moving = Mathf.Clamp01(speed / 2f);
            amount = Mathf.MoveTowards(amount, moving, dt * 6f);

            // Corriendo la zancada es más larga (menos pasos por metro); agachado son pasos cortos.
            float perMeter = stepsPerMeter * Mathf.Lerp(1f, 0.82f, run) * Mathf.Lerp(1f, 1.35f, crouch);
            phase += speed * perMeter * Mathf.PI * dt;
            if (amount < 0.01f) phase = Mathf.MoveTowards(phase % (2f * Mathf.PI), 0f, dt * 4f);

            float swing = Mathf.Sin(phase) * amount;
            float legs = Mathf.Lerp(legAngle, runLegAngle, run) * Mathf.Lerp(1f, 0.6f, crouch);
            float arms = Mathf.Lerp(armAngle, runArmAngle, run) * Mathf.Lerp(1f, 0.35f, crouch);
            // Ángulo negativo = hacia adelante (el modelo mira a +Z). Corriendo los brazos van adelantados;
            // agachado, al frente como para mantener el equilibrio.
            float armBias = -18f * run * amount - 30f * crouch;
            float armSpread = 10f * run + 6f * crouch;

            // La pierna que va adelante se levanta más al correr (rodilla alta): asimetría en el swing.
            Rotate(leftLeg, LegSwing(swing, legs), 0f);
            Rotate(rightLeg, LegSwing(-swing, legs), 0f);
            Rotate(leftArm, armBias - swing * arms, -armSpread);
            Rotate(rightArm, armBias + swing * arms, armSpread);

            // Codo doblado: la mano sube y se adelanta, la manga se acorta (se lee como antebrazo hacia arriba).
            float bend = Mathf.Max(run * Mathf.Clamp01(amount), crouch * 0.6f);
            Bend(leftHand, leftSleeve, handRestL, sleeveRestPosL, sleeveRestScaleL, bend);
            Bend(rightHand, rightSleeve, handRestR, sleeveRestPosR, sleeveRestScaleR, bend);

            // Inclinación del torso hacia donde mira, más un pequeño cabeceo al ritmo de la zancada.
            float targetLean = runLean * run * Mathf.Clamp01(amount) + crouchLean * crouch
                               + Mathf.Abs(Mathf.Sin(phase)) * 3f * run * amount;
            lean = Mathf.MoveTowards(lean, targetLean, dt * 90f);
            ApplyLean();
        }

        private static float LegSwing(float swing, float angle) =>
            swing < 0f ? swing * angle * 1.15f : swing * angle * 0.85f;

        private void ApplyLean()
        {
            if (model == null) return;
            // Se conserva el giro (yaw) que le da el movimiento o el NPC y solo se agrega la inclinación.
            Vector3 forward = model.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) return;
            model.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up) * Quaternion.Euler(lean, 0f, 0f);
        }

        private static void Bend(Transform hand, Transform sleeve, Vector3 handRest, Vector3 sleevePos, Vector3 sleeveScale, float k)
        {
            if (hand != null)
                hand.localPosition = handRest + new Vector3(0f, 0.17f, 0.16f) * k;
            if (sleeve != null)
            {
                sleeve.localPosition = sleevePos + new Vector3(0f, 0.07f, 0.06f) * k;
                sleeve.localScale = new Vector3(sleeveScale.x, sleeveScale.y * (1f - 0.3f * k), sleeveScale.z);
            }
        }

        private static void Rotate(Transform limb, float angle, float roll)
        {
            if (limb != null) limb.localRotation = Quaternion.Euler(angle, 0f, roll);
        }
    }
}
