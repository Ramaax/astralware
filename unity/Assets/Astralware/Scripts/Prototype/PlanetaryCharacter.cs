#nullable enable

using Astralware.Core.Mathematics;
using Astralware.Core.Movement;
using UnityEngine;

namespace Astralware.Game.Prototype
{
    /// <summary>
    /// Personaje en primera persona sobre un planeta esférico, sin red (prueba 1a).
    /// La simulación la hace <see cref="PlanetaryMotor"/> (biblioteca de reglas), la misma que usa el servidor
    /// en la prueba 1b; aquí corre en FixedUpdate y la imagen se interpola entre pasos.
    /// La entrada llega por <see cref="SetInput"/>.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class PlanetaryCharacter : MonoBehaviour
    {
        [SerializeField] private PlanetBody? planet;
        [SerializeField] private Transform? cameraPivot;
        [SerializeField] private float lookSensitivity = 0.1f;

        private readonly MotorSettings _settings = new MotorSettings();
        private UnityMotorWorld? _world;
        private MotorState _previous;
        private MotorState _current;
        private bool _started;
        private Vector3d _look;
        private float _pitch;
        private Vector2 _move;
        private bool _run;
        private bool _crouch;
        private bool _jumpRequested;

        /// <summary>Si está apoyado en el suelo.</summary>
        public bool IsGrounded => _current.Grounded;

        /// <summary>Si está agachado.</summary>
        public bool IsCrouching => _current.Crouching;

        /// <summary>Planeta sobre el que se mueve.</summary>
        public PlanetBody? Planet => planet;

        /// <summary>Configura referencias (fábrica de escena y tests).</summary>
        public void Configure(PlanetBody planetBody, Transform pivot)
        {
            planet = planetBody;
            cameraPivot = pivot;
        }

        /// <summary>
        /// Entrada del jugador. <paramref name="jumpPressed"/> pide un salto en el siguiente paso; mientras la tecla
        /// siga apretada se vuelve a pedir y salta otra vez al tocar el suelo (DECISIONS #010).
        /// </summary>
        public void SetInput(Vector2 move, Vector2 lookDelta, bool run, bool crouch, bool jumpPressed)
        {
            _move = Vector2.ClampMagnitude(move, 1f);
            _run = run;
            _crouch = crouch;
            _jumpRequested |= jumpPressed;
            ApplyLook(lookDelta);
        }

        private void Start()
        {
            if (planet == null)
            {
                return;
            }

            _world = new UnityMotorWorld(planet.transform, GetComponent<CapsuleCollider>(), _settings);
            var local = (transform.position - planet.transform.position).ToDouble();
            _current = MotorState.At(local, transform.forward.ToDouble());
            _previous = _current;
            _look = _current.Forward;
            _started = true;
        }

        private void FixedUpdate()
        {
            if (!_started || _world == null)
            {
                return;
            }

            var input = new MotorInput(_move.x, _move.y, _look, _run, _crouch, _jumpRequested);
            _previous = _current;
            _current = PlanetaryMotor.Step(_current, input, _settings, _world, Time.fixedDeltaTime);
            _jumpRequested = false;

            // La posición de la escena sigue a la simulación aunque no haya un Update entre dos pasos.
            transform.position = ScenePosition(_current.Position);
        }

        private void Update()
        {
            if (!_started || planet == null)
            {
                return;
            }

            // Interpolación entre los dos últimos pasos para que la imagen sea fluida a cualquier FPS.
            var alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            var local = Lerp(_previous.Position, _current.Position, alpha);
            transform.position = ScenePosition(local);
            UpdateRotation(local.Normalized);

            if (cameraPivot != null)
            {
                var height = _current.Crouching ? _settings.CrouchHeight : _settings.StandingHeight;
                cameraPivot.localPosition = new Vector3(0f, (float)height - 0.15f, 0f);
            }
        }

        private void ApplyLook(Vector2 delta)
        {
            if (delta == Vector2.zero || !_started)
            {
                return;
            }

            var up = _current.Up;
            var yaw = Quaternion.AngleAxis(delta.x * lookSensitivity, up.ToUnity());
            _look = (yaw * _look.ToUnity()).ToDouble();
            _pitch = Mathf.Clamp(_pitch - delta.y * lookSensitivity, -85f, 85f);
            UpdateRotation(up);
        }

        private void UpdateRotation(Vector3d up)
        {
            var forward = Vector3d.ProjectOnPlane(_look, up);
            if (forward.SqrMagnitude < 1e-12)
            {
                forward = _current.Forward;
            }

            _look = forward.Normalized;
            transform.rotation = Quaternion.LookRotation(_look.ToUnity(), up.ToUnity());
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private Vector3 ScenePosition(Vector3d local) => planet!.transform.position + local.ToUnity();

        private static Vector3d Lerp(Vector3d a, Vector3d b, double t) => a + (b - a) * t;
    }
}
