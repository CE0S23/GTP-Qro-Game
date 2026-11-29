using UnityEngine;

namespace GTP
{
    /// <summary>
    /// Balanceo de brazos y piernas de los personajes estilizados (GDD §4.7: caminar, correr y agachado).
    /// Complementa el Blend Tree de <see cref="LocomotionAnimator"/>: el Animator mueve el cuerpo completo
    /// (rebote y estiramiento) y este componente hace el ciclo de pasos con la misma velocidad medida.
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

        private LocomotionAnimator locomotion;
        private float phase;
        private float amount;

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
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || locomotion == null) return;

            float speed = locomotion.MeasuredSpeed;
            // Intensidad del balanceo: 0 quieto, 1 caminando (4 m/s), un poco más corriendo.
            amount = Mathf.MoveTowards(amount, Mathf.Clamp(speed / 4f, 0f, 1.3f), dt * 6f);
            phase += speed * stepsPerMeter * Mathf.PI * dt;
            if (amount < 0.01f) phase = Mathf.MoveTowards(phase % (2f * Mathf.PI), 0f, dt * 4f);

            float swing = Mathf.Sin(phase) * amount;
            Rotate(leftLeg, swing * legAngle);
            Rotate(rightLeg, -swing * legAngle);
            Rotate(leftArm, -swing * armAngle);
            Rotate(rightArm, swing * armAngle);
        }

        private static void Rotate(Transform limb, float angle)
        {
            if (limb != null) limb.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
