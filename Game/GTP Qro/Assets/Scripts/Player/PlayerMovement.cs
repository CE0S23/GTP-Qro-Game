using UnityEngine;
using UnityEngine.InputSystem;

namespace GTP
{
    /// <summary>
    /// Movimiento en ocho direcciones sobre X/Z para la cámara cenital. Acciones: caminar (WASD/flechas),
    /// correr (Shift), agacharse (C, alterna) y brincar (Espacio). Solo maneja física y desplazamiento.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [DisallowMultipleComponent]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 4f;
        [Tooltip("Hijo visual que gira hacia la dirección de movimiento (el Rigidbody no rota).")]
        [SerializeField] private Transform facingPivot;
        [SerializeField] private Transform crouchVisual;
        [Tooltip("Altura del brinco en metros. Menor a 0.8 para no saltar las bardas bajas del límite del mapa.")]
        [SerializeField, Range(0.1f, 0.75f)] private float jumpHeight = 0.6f;
        [Tooltip("Gravedad propia del jugador (m/s²). Más alta = brinco más rápido y menos flotado.")]
        [SerializeField, Min(1f)] private float gravity = 25f;

        private Rigidbody body;
        private Vector2 moveInput;
        private float runMultiplier = 1.6f;
        private float crouchMultiplier = 0.5f;
        private float groundY;
        private float groundCheckDistance = 1.08f;
        private bool jumpRequested;
        private bool couldActLastFrame;
        private float autoWalkUntil;

        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsMoving => moveInput != Vector2.zero;
        /// <summary>Rapidez horizontal real (0 si camina contra una pared aunque se pulsen teclas).</summary>
        public float CurrentSpeed => body != null ? new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z).magnitude : 0f;
        public Vector3 Facing { get; private set; } = Vector3.forward;
        public bool IsGrounded { get; private set; } = true;
        /// <summary>El personaje camina solo (animación de salida del nivel).</summary>
        public bool IsAutoWalking => Time.unscaledTime < autoWalkUntil;

        public void Configure(Transform facing, Transform crouchTarget)
        {
            facingPivot = facing;
            crouchVisual = crouchTarget;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            // Se libera el eje Y para poder brincar; la gravedad la aplica este script (ver FixedUpdate)
            // y nunca baja del nivel del suelo inicial, así no se cae del mapa.
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            groundY = transform.position.y;
            if (TryGetComponent(out CapsuleCollider capsule))
                groundCheckDistance = capsule.height * 0.5f + 0.08f;
        }

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;
            moveSpeed = gm.Config.walkSpeed;
            runMultiplier = gm.Config.runMultiplier;
            crouchMultiplier = gm.Config.crouchMultiplier;
        }

        /// <summary>Al cruzar una salida, el personaje sigue caminando hacia donde mira mientras se cierra el iris.</summary>
        public void AutoWalk(float seconds)
        {
            autoWalkUntil = Time.unscaledTime + seconds;
            if (IsCrouching) SetCrouching(false);
        }

        private void Update()
        {
            moveInput = Vector2.zero;
            IsRunning = false;

            if (IsAutoWalking)
            {
                moveInput = new Vector2(Facing.x, Facing.z).normalized;
                if (facingPivot != null)
                    facingPivot.rotation = Quaternion.LookRotation(Facing, Vector3.up);
                couldActLastFrame = false;
                return;
            }

            Keyboard keyboard = Keyboard.current;
            bool canAct = keyboard != null && (GameManager.Instance == null || GameManager.Instance.CanPlayerAct);
            // Espacio también avanza diálogos: no brincar en el mismo cuadro en que se cerró uno.
            bool canJump = canAct && couldActLastFrame;
            couldActLastFrame = canAct;
            if (!canAct)
                return;

            float horizontal = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                             - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
            float vertical = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                           - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);

            // Ocho direcciones; se normaliza para que en diagonal no vaya más rápido.
            moveInput = new Vector2(horizontal, vertical);
            if (moveInput.sqrMagnitude > 1f)
                moveInput.Normalize();

            if (canJump && keyboard.spaceKey.wasPressedThisFrame && IsGrounded)
            {
                jumpRequested = true;
                if (IsCrouching) SetCrouching(false);
            }

            if (keyboard.cKey.wasPressedThisFrame)
                SetCrouching(!IsCrouching);

            IsRunning = moveInput != Vector2.zero && keyboard.shiftKey.isPressed;
            if (IsRunning && IsCrouching)
                SetCrouching(false);

            if (moveInput != Vector2.zero)
            {
                Facing = new Vector3(moveInput.x, 0f, moveInput.y);
                if (facingPivot != null)
                    facingPivot.rotation = Quaternion.LookRotation(Facing, Vector3.up);
            }
        }

        private void FixedUpdate()
        {
            float speed = moveSpeed * (IsRunning ? runMultiplier : 1f) * (IsCrouching ? crouchMultiplier : 1f);
            Vector3 position = body.position;
            // Solo cuenta como "en el suelo" si no va subiendo (si no, el brinco se cancelaría al despegar).
            IsGrounded = body.linearVelocity.y <= 0.01f &&
                         (position.y <= groundY + 0.02f ||
                          Physics.Raycast(position, Vector3.down, groundCheckDistance, ~0, QueryTriggerInteraction.Ignore));

            float verticalSpeed = body.linearVelocity.y;
            if (jumpRequested && IsGrounded)
            {
                verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
                IsGrounded = false;
            }
            else if (IsGrounded)
                verticalSpeed = Mathf.Min(verticalSpeed, 0f);
            else
                verticalSpeed -= gravity * Time.fixedDeltaTime;
            jumpRequested = false;

            // Piso de seguridad: nunca por debajo del suelo inicial.
            if (position.y + verticalSpeed * Time.fixedDeltaTime < groundY && verticalSpeed < 0f)
            {
                body.position = new Vector3(position.x, groundY, position.z);
                verticalSpeed = 0f;
            }

            // Velocidad en unidades/segundo; el motor físico ya aplica el paso de tiempo.
            Vector3 horizontalVelocity = new Vector3(moveInput.x, 0f, moveInput.y) * speed;
            body.linearVelocity = new Vector3(horizontalVelocity.x, verticalSpeed, horizontalVelocity.z);
        }

        public void SetCrouching(bool crouching)
        {
            IsCrouching = crouching;
            if (crouchVisual != null)
                crouchVisual.localScale = new Vector3(1f, crouching ? 0.6f : 1f, 1f);
        }

        /// <summary>Coloca al jugador en un punto (reaparición en checkpoint).</summary>
        public void Teleport(Vector3 position)
        {
            autoWalkUntil = 0f;
            moveInput = Vector2.zero;
            jumpRequested = false;
            body.linearVelocity = Vector3.zero;
            body.position = position;
            transform.position = position;
            SetCrouching(false);
        }

        private void OnDisable()
        {
            moveInput = Vector2.zero;
            jumpRequested = false;
            if (body != null)
                body.linearVelocity = Vector3.zero;
        }
    }
}
