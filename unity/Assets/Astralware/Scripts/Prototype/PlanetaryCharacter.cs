#nullable enable

using UnityEngine;

namespace Astralware.Game.Prototype
{
    /// <summary>
    /// Personaje en primera persona sobre un planeta esférico: caminar, correr, saltar y agacharse (GDD §6).
    /// Las velocidades son valores de prueba. El control en el aire no está definido en el GDD:
    /// en el aire se conserva la velocidad horizontal sin control adicional.
    /// Etapa 1a: prueba técnica sin red. La entrada llega por <see cref="SetInput"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class PlanetaryCharacter : MonoBehaviour
    {
        [SerializeField] private PlanetBody? planet;
        [SerializeField] private Transform? cameraPivot;

        [Header("Valores de prueba")]
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float runSpeed = 7.5f;
        [SerializeField] private float crouchSpeed = 2f;
        [SerializeField] private float jumpSpeed = 5f;
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.1f;
        [SerializeField] private float lookSensitivity = 0.1f;

        private Rigidbody? _body;
        private CapsuleCollider? _capsule;
        private Vector2 _move;
        private Vector2 _look;
        private bool _run;
        private bool _crouch;
        private bool _jumpRequested;
        private float _pitch;

        /// <summary>Si está apoyado en el suelo.</summary>
        public bool IsGrounded { get; private set; }

        /// <summary>Si está agachado.</summary>
        public bool IsCrouching => _crouch;

        /// <summary>Planeta sobre el que se mueve.</summary>
        public PlanetBody? Planet => planet;

        /// <summary>Configura referencias (fábrica de escena y tests).</summary>
        public void Configure(PlanetBody planetBody, Transform pivot)
        {
            planet = planetBody;
            cameraPivot = pivot;
        }

        /// <summary>
        /// Entrada del jugador para el siguiente paso de simulación. <paramref name="jumpPressed"/> es
        /// "salto pedido": mantener la tecla vuelve a saltar en cuanto toca el suelo (DECISIONS #010).
        /// </summary>
        public void SetInput(Vector2 move, Vector2 lookDelta, bool run, bool crouch, bool jumpPressed)
        {
            _move = Vector2.ClampMagnitude(move, 1f);
            _look += lookDelta;
            _run = run;
            _crouch = crouch;
            _jumpRequested |= jumpPressed;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _capsule = GetComponent<CapsuleCollider>();
            _body.useGravity = false;
            _body.freezeRotation = true;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void Update()
        {
            ApplyLook();
        }

        private void FixedUpdate()
        {
            if (planet == null || _body == null || _capsule == null)
            {
                return;
            }

            var up = planet.UpAt(_body.position);
            AlignToSurface(up);
            UpdateCrouch();
            IsGrounded = CheckGround(up, out var groundOffset);

            var velocity = _body.linearVelocity;
            var vertical = Vector3.Dot(velocity, up);
            var horizontal = velocity - up * vertical;

            if (IsGrounded)
            {
                var speed = _crouch ? crouchSpeed : _run ? runSpeed : walkSpeed;
                var forward = Vector3.ProjectOnPlane(transform.forward, up).normalized;
                var right = Vector3.Cross(up, forward);
                horizontal = (forward * _move.y + right * _move.x) * speed;

                if (_jumpRequested && !_crouch)
                {
                    vertical = jumpSpeed - planet.Gravity * Time.fixedDeltaTime;
                }
                else
                {
                    // Apoyado: se ajusta la altura al suelo medido en vez de depender de la
                    // resolución de contactos, que dejaba al personaje hundido varios centímetros.
                    vertical = 0f;
                    _body.position += up * groundOffset;
                }
            }
            else
            {
                vertical -= planet.Gravity * Time.fixedDeltaTime;
            }

            _body.linearVelocity = horizontal + up * vertical;
            _jumpRequested = false;
        }

        private void ApplyLook()
        {
            if (_look == Vector2.zero)
            {
                return;
            }

            transform.Rotate(0f, _look.x * lookSensitivity, 0f, Space.Self);
            _pitch = Mathf.Clamp(_pitch - _look.y * lookSensitivity, -85f, 85f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            _look = Vector2.zero;
        }

        private void AlignToSurface(Vector3 up)
        {
            var target = Quaternion.FromToRotation(transform.up, up) * transform.rotation;
            _body!.MoveRotation(target);
        }

        private void UpdateCrouch()
        {
            var height = _crouch ? crouchHeight : standingHeight;
            _capsule!.height = height;
            _capsule.center = new Vector3(0f, height * 0.5f, 0f);
            if (cameraPivot != null)
            {
                cameraPivot.localPosition = new Vector3(0f, height - 0.15f, 0f);
            }
        }

        /// <summary>
        /// Busca suelo bajo los pies. <paramref name="offset"/> es cuánto hay que mover al personaje
        /// sobre la vertical para dejar los pies justo en la superficie (positivo si está hundido).
        /// </summary>
        private bool CheckGround(Vector3 up, out float offset)
        {
            // El lanzamiento arranca bien arriba, dentro de la propia cápsula: si al caer el personaje
            // se hunde unos centímetros en la malla, la esfera inicial no queda solapada con el suelo
            // (un SphereCast ignora lo que ya solapa al empezar). La propia cápsula se descarta.
            offset = 0f;
            var radius = _capsule!.radius * 0.9f;
            var origin = _body!.position + up * (radius + GroundProbeLift);
            var count = Physics.SphereCastNonAlloc(origin, radius, -up, _groundHits,
                GroundProbeLift + GroundTolerance, ~0, QueryTriggerInteraction.Ignore);
            var nearest = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit.collider == _capsule || hit.distance <= 0f)
                {
                    continue;
                }

                nearest = Mathf.Min(nearest, hit.distance);
            }

            if (nearest == float.MaxValue)
            {
                return false;
            }

            // Si el personaje sube (salto), no se lo pega al suelo.
            if (Vector3.Dot(_body.linearVelocity, up) > 0.5f)
            {
                return false;
            }

            offset = GroundProbeLift - nearest;
            return true;
        }

        private const float GroundProbeLift = 0.5f;
        private const float GroundTolerance = 0.1f;
        private readonly RaycastHit[] _groundHits = new RaycastHit[8];
    }
}
