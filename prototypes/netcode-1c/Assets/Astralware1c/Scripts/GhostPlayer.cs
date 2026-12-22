#nullable enable

using Astralware.Core.Mathematics;
using Astralware.Core.Movement;
using Unity.NetCode;
using Unity.Netcode;
using UnityEngine;

namespace Astralware.Netcode1c
{
    /// <summary>Entrada de un tick (cliente → servidor).</summary>
    public struct PlayerInput1c : IInputComponentData
    {
        /// <summary>Movimiento: x lateral, y frontal.</summary>
        public Vector2 Move;
        /// <summary>Dirección de la mirada, local al planeta.</summary>
        public Vector3 Look;
        /// <summary>Correr.</summary>
        public bool Run;
        /// <summary>Agacharse.</summary>
        public bool Crouch;
        /// <summary>Salto mantenido.</summary>
        public bool Jump;
    }

    /// <summary>
    /// Jugador de la prueba 1c con GhostObjects de Unity Netcode. Mismo motor que 1a y 1b (<see cref="PlanetaryMotor"/>).
    /// La posición es el transform replicado del GhostObject; el resto del estado va en GhostFields, que Unity Netcode
    /// restaura y vuelve a simular al reconciliar.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public partial class GhostPlayer : GhostBehaviour
    {
        private GhostInput<PlayerInput1c> _input;
        private GhostField<Vector3> _forward;
        private GhostField<Vector3> _horizontalVelocity;
        private GhostField<float> _verticalSpeed;
        private GhostField<bool> _grounded;
        private GhostField<bool> _crouching;

        [SerializeField] private float lookSensitivity = 0.1f;

        private readonly MotorSettings _settings = new MotorSettings();
        private readonly System.Collections.Generic.Dictionary<uint, Vector3> _firstPrediction =
            new System.Collections.Generic.Dictionary<uint, Vector3>();
        private PlanetBody? _planet;
        private UnityMotorWorld? _world;
        private IPlayerIntent? _intent;
        private Camera? _camera;
        private Vector3d _look = new Vector3d(0, 0, 1);
        private float _pitch;
        private Metrics1c? _metrics;
        private bool _isLocalOwner;

        /// <inheritdoc />
        public override void Awake()
        {
            base.Awake();
            _planet = FindAnyObjectByType<PlanetBody>();
            if (_planet != null)
            {
                _world = new UnityMotorWorld(_planet.transform, GetComponent<CapsuleCollider>(), _settings);
            }

            _metrics = FindAnyObjectByType<Metrics1c>();
        }

        /// <inheritdoc />
        public override void OnGhostSpawn()
        {
            if (!IsClient || IsServer || !Ghost.HasOwner)
            {
                return;
            }

            _isLocalOwner = Ghost.OwnerNetworkId.Value == Netcode.LocalConnection.NetworkId.Value;
            if (!_isLocalOwner)
            {
                return;
            }

            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                r.enabled = false;
            }

            _intent = Session1c.CreateIntentForLocalPlayer(Ghost.OwnerNetworkId.Value);
            _look = transform.forward.ToDouble();
            if (!Application.isBatchMode)
            {
                var cameraGo = new GameObject("Cámara del jugador");
                _camera = cameraGo.AddComponent<Camera>();
                _camera.nearClipPlane = 0.05f;
                _camera.farClipPlane = 20000f;
                cameraGo.AddComponent<AudioListener>();
                Session1c.OnLocalCameraCreated();
            }
        }

        /// <inheritdoc />
        public override void OnGhostDespawn()
        {
            if (_camera != null)
            {
                Destroy(_camera.gameObject);
            }
        }

        /// <inheritdoc />
        public override void PredictionGatherInput(PredictionGatherInputContext context)
        {
            _intent ??= Session1c.CreateIntentForLocalPlayer(0);
            var frame = _intent.Read(Time.deltaTime);
            var up = transform.position.normalized;
            var yaw = Quaternion.AngleAxis(frame.LookDelta.x * lookSensitivity, up);
            _look = (yaw * _look.ToUnity()).ToDouble();
            _pitch = Mathf.Clamp(_pitch - frame.LookDelta.y * lookSensitivity, -85f, 85f);

            var value = _input.PrepareToCapture();
            value.Move = frame.Move;
            value.Look = _look.ToUnity();
            value.Run = frame.Run;
            value.Crouch = frame.Crouch;
            value.Jump = frame.Jump;
            _input.Capture(value);
        }

        /// <inheritdoc />
        public override void PredictionUpdate(PredictionUpdateContext context)
        {
            if (_world == null)
            {
                return;
            }

            var input = _input.GetForCurrentTick();
            var state = new MotorState(transform.position.ToDouble(), _forward.Value.ToDouble(), _horizontalVelocity.Value.ToDouble(),
                _verticalSpeed.Value, _grounded.Value, _crouching.Value);
            if (state.Forward.SqrMagnitude < 1e-12)
            {
                state = MotorState.At(state.Position, transform.forward.ToDouble());
            }

            var before = state.Position;
            var motorInput = new MotorInput(input.Move.x, input.Move.y, input.Look.ToDouble(), input.Run, input.Crouch, input.Jump);
            var next = PlanetaryMotor.Step(state, motorInput, _settings, _world, context.TickedDeltaTime);

            transform.position = next.Position.ToUnity();
            transform.rotation = Quaternion.LookRotation(next.Forward.ToUnity(), next.Up.ToUnity());
            _forward.Value = next.Forward.ToUnity();
            _horizontalVelocity.Value = next.HorizontalVelocity.ToUnity();
            _verticalSpeed.Value = (float)next.VerticalSpeed;
            _grounded.Value = next.Grounded;
            _crouching.Value = next.Crouching;

            RecordPrediction(context, before, next.Position);
        }

        private void RecordPrediction(PredictionUpdateContext context, Vector3d before, Vector3d after)
        {
            if (!IsClient || IsServer || !_isLocalOwner || _metrics == null)
            {
                return;
            }

            // Solo ticks completos (no los parciales entre ticks que se simulan para cada fotograma).
            var rate = Netcode.ClientServerTickRate.SimulationTickRate;
            var fullTick = 1f / (rate > 0 ? rate : 30);
            if (context.TickedDeltaTime < fullTick * 0.99f)
            {
                return;
            }

            var tick = Netcode.Time.ServerTick.TickIndexForValidTick;
            var position = after.ToUnity();
            if (Netcode.Time.IsFirstTimeFullyPredictingTick)
            {
                _firstPrediction[tick] = position;
                _metrics.RecordTravel(Vector3d.Distance(before, after));
                if (_firstPrediction.Count > 256)
                {
                    _firstPrediction.Remove(tick - 256);
                }
            }
            else if (_firstPrediction.TryGetValue(tick, out var first))
            {
                // Corrección = cuánto cambió la predicción de este tick al repetirla tras recibir el estado del servidor.
                _metrics.RecordCorrection(Vector3.Distance(first, position));
                _firstPrediction[tick] = position;
            }
        }

        private void LateUpdate()
        {
            if (_camera == null)
            {
                return;
            }

            var up = transform.position.normalized;
            var look = Vector3.ProjectOnPlane(_look.ToUnity(), up);
            if (look.sqrMagnitude < 1e-8f)
            {
                look = transform.forward;
            }

            _look = look.normalized.ToDouble();
            var height = _crouching.Value ? _settings.CrouchHeight : _settings.StandingHeight;
            _camera.transform.position = transform.position + up * ((float)height - 0.15f);
            _camera.transform.rotation = Quaternion.LookRotation(look, up) * Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
