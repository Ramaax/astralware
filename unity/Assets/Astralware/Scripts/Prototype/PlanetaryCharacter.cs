#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Characters;
using Astralware.Core.Mathematics;
using Astralware.Core.Mining;
using Astralware.Core.Movement;
using Astralware.Core.Planets;
using Astralware.Core.Time;
using Astralware.Game.Survival;
using UnityEngine;

namespace Astralware.Game.Prototype
{
    /// <summary>
    /// Personaje en primera persona sobre un planeta esférico, sin red (prueba 1a).
    /// La simulación la hace <see cref="PlanetaryMotor"/> (biblioteca de reglas), la misma que usa el servidor
    /// en la prueba 1b; aquí corre en FixedUpdate y la imagen se interpola entre pasos.
    /// La entrada llega por <see cref="SetInput"/>. Si la escena tiene <see cref="SurvivalWorld"/>, también tiene integridad,
    /// daño por caída y minería manual, con las mismas reglas que aplica el servidor en red.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class PlanetaryCharacter : MonoBehaviour, ISurvivalView
    {
        [SerializeField] private Planet? planet;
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
        private bool _mining;
        private SurvivalWorld? _survival;
        private CharacterMovement? _movement;
        private CharacterAuthority? _authority;
        private StepClock? _clock;
        private MotorState _spawn;
        private Planet? _spawnGround;
        private bool _aboard;

        /// <summary>Si está apoyado en el suelo.</summary>
        public bool IsGrounded => _current.Grounded;

        /// <summary>Si está agachado.</summary>
        public bool IsCrouching => _current.Crouching;

        /// <summary>Si va en una nave: no camina, y su posición y su cámara las lleva la nave.</summary>
        public bool IsAboard => _aboard;

        /// <summary>Si hay una pantalla abierta: el teclado y el ratón son de ella, no del personaje.</summary>
        public bool InterfaceOpen { get; set; }

        /// <summary>Huecos de placa del traje.</summary>
        public int PlateSlots => _survival != null ? _survival.Settings.PlateSlots : 0;

        /// <summary>Punto de la cámara.</summary>
        public Transform? CameraPivot => cameraPivot;

        /// <summary>Planeta sobre el que se mueve.</summary>
        public Planet? Planet => planet;

        /// <summary>Reglas de supervivencia, o null si la escena no las usa.</summary>
        public CharacterAuthority? Authority => _authority;

        /// <inheritdoc />
        public int Integrity => _authority?.Integrity ?? 0;

        /// <inheritdoc />
        public int MaxIntegrity => _survival != null ? _survival.Settings.MaxIntegrity : 0;

        /// <inheritdoc />
        public CharacterCondition Condition => _authority?.Condition ?? CharacterCondition.Active;

        /// <inheritdoc />
        public float DownedSeconds => (float)(_authority?.DownedRemaining.TotalSeconds ?? 0);

        /// <inheritdoc />
        public IReadOnlyList<MaterialAmount> LoadItems => _authority?.Load.Items ?? Array.Empty<MaterialAmount>();

        /// <inheritdoc />
        public ResourceDeposit? FindTarget() => _aboard || _movement == null || _survival == null || planet == null
            ? null
            : planet.Deposits?.FindDeposit(_movement.EyesOf(_current), CharacterInput.AimDirection(_current, Pitch), _survival.Settings.MiningReach);

        // La cámara gira al revés: su inclinación positiva mira hacia abajo.
        private double Pitch => -_pitch * Mathf.Deg2Rad;

        /// <summary>Usar la herramienta mientras sea verdadero.</summary>
        public void SetMining(bool mining) => _mining = mining;

        /// <summary>Morir estando herido.</summary>
        public void GiveUp() => _authority?.GiveUp();

        /// <summary>Sube a una nave: deja de simularse a pie.</summary>
        public void EnterShip()
        {
            _aboard = true;
            _move = Vector2.zero;
            _jumpRequested = false;
            _mining = false;
        }

        /// <summary>
        /// Baja de la nave en un punto local de <paramref name="ground"/> (un planeta o el piso de una base), mirando hacia
        /// <paramref name="forward"/>.
        /// </summary>
        public void ExitShip(Planet ground, Vector3d position, Vector3d forward)
        {
            _aboard = false;
            PlaceOn(ground, MotorState.At(position, forward));
        }

        /// <summary>Lugar donde reaparece después de morir. Si nadie lo llama, es donde empezó.</summary>
        public void SetSpawn(Planet ground, Vector3d position, Vector3d forward)
        {
            _spawnGround = ground;
            _spawn = MotorState.At(position, forward);
        }

        /// <summary>Lo lleva al lugar de reaparición.</summary>
        public void GoToSpawn() => PlaceOn(_spawnGround!, _spawn);

        /// <summary>Pasa a caminar o caer respecto de otro suelo, sin moverse ni perder velocidad.</summary>
        public void SwitchGround(Planet ground)
        {
            var velocity = _current.HorizontalVelocity + _current.Up * _current.VerticalSpeed;
            var local = (ScenePosition(_current.Position) - ground.transform.position).ToDouble();
            var up = local.Normalized;
            var vertical = Vector3d.Dot(velocity, up);
            var pitch = _pitch;
            PlaceOn(ground, new MotorState(local, MotorState.At(local, _look).Forward, velocity - up * vertical, vertical, false, _current.Crouching));
            _pitch = pitch;
        }

        private void PlaceOn(Planet ground, MotorState state)
        {
            if (ground != planet || _world == null)
            {
                planet = ground;
                _world = new UnityMotorWorld(ground.transform, GetComponent<CapsuleCollider>(), _settings);
            }

            _current = state;
            _previous = _current;
            _look = _current.Forward;
            _pitch = 0f;
            transform.position = ScenePosition(state.Position);
            UpdateRotation(_current.Up);
        }

        /// <summary>Configura referencias (fábrica de escena y tests).</summary>
        public void Configure(Planet planetBody, Transform pivot)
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
            _spawn = _current;
            _spawnGround = planet;
            _survival = FindAnyObjectByType<SurvivalWorld>();
            if (_survival != null)
            {
                _clock = new StepClock();
                _movement = new CharacterMovement(_settings, _survival.Settings.CrawlSpeed);
                _authority = new CharacterAuthority(_survival.Settings, _movement, _clock);
                if (TryGetComponent<SurvivalHud>(out var hud))
                {
                    hud.View = this;
                }
            }

            _started = true;
        }

        private void FixedUpdate()
        {
            if (!_started || _world == null)
            {
                return;
            }

            if (_clock != null)
            {
                _clock.UtcNow += TimeSpan.FromSeconds(Time.fixedDeltaTime);
            }

            if (_aboard)
            {
                return;
            }

            var input = new MotorInput(_move.x, _move.y, _look, _run, _crouch, _jumpRequested);
            _previous = _current;
            if (_authority == null)
            {
                _current = PlanetaryMotor.Step(_current, input, _settings, _world, Time.fixedDeltaTime);
            }
            else
            {
                _current = _authority.Step(_current, new CharacterInput(input, Pitch, _mining), _world, planet!.Deposits, Time.fixedDeltaTime);
                if (_survival!.CanRespawn(_authority))
                {
                    _authority.Respawn();
                    GoToSpawn();
                }
            }

            _jumpRequested = false;

            // La posición de la escena sigue a la simulación aunque no haya un Update entre dos pasos.
            transform.position = ScenePosition(_current.Position);
        }

        private void Update()
        {
            if (!_started || planet == null || _aboard)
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
                cameraPivot.localPosition = new Vector3(0f, (float)_settings.EyeHeight(_current.Crouching), 0f);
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

        /// <summary>Reloj que avanza con los pasos de simulación.</summary>
        private sealed class StepClock : IServerClock
        {
            public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;
        }
    }
}
