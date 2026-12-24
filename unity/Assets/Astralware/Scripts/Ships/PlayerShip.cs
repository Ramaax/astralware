#nullable enable

using System;
using Astralware.Core.Bases;
using Astralware.Core.Mathematics;
using Astralware.Core.Ships;
using Astralware.Core.Time;
using Astralware.Game.Prototype;
using Astralware.Game.Survival;
using UnityEngine;

namespace Astralware.Game.Ships
{
    /// <summary>
    /// Nave básica en la escena de un jugador, sin red (etapa 4). La simula <see cref="ShipAuthority"/>, la misma clase que usará
    /// el servidor; aquí corre en FixedUpdate y la imagen se interpola entre pasos.
    /// </summary>
    [RequireComponent(typeof(ShipBody))]
    public sealed class PlayerShip : MonoBehaviour
    {
        private const float GearAltitude = 14f;

        // Cuánto se asoma el piloto al mirar hacia atrás, para que no lo tape el respaldo, m.
        private const float LeanDistance = 0.5f;

        // Altura del punto de salida sobre el terreno a partir de la cual la nave no está posada en él, m.
        private const double SurfaceExitHeight = 5;

        [SerializeField] private Planet? planet;
        [SerializeField] private PlanetaryCharacter? player;

        [Tooltip("Velocidad normal, sin combustible, m/s. Valor de prueba: si se decide en ships.json, manda ese.")]
        [SerializeField] private float cruiseSpeed = 50f;

        [Tooltip("Velocidad contra la superficie que destruye la nave, m/s. Valor de prueba: si se decide en ships.json, manda ese.")]
        [SerializeField] private float destroyImpactSpeed = 15f;

        [Tooltip("Distancia al casco desde la que se puede subir, m. Valor de prueba.")]
        [SerializeField] private float boardDistance = 3f;

        [Tooltip("Segundos hasta que la nave vuelve entera a su lugar. Solo para la escena sin bases: con una base, hay que pedirla allí.")]
        [SerializeField] private float recoverDelay = 5f;

        [Tooltip("Distancia de la cámara de tercera persona, m.")]
        [SerializeField] private float chaseDistance = 21f;

        private readonly StepClock _clock = new StepClock();
        private ShipBody? _body;
        private UnityShipWorld? _world;
        private ShipSettings? _settings;
        private ShipAuthority? _authority;
        private ShipState _start;
        private ShipState _previous;
        private ShipState _current;
        private ShipInput _input;
        private Vector2 _freeLook;
        private Quaternion _chaseRotation = Quaternion.identity;
        private float _power;
        private DockingManeuver? _maneuver;
        private float _maneuverTime;
        private Action? _maneuverEnded;
        private Planet? _dockGround;

        /// <summary>Estado del último paso.</summary>
        public ShipState State => _current;

        /// <summary>Reglas de la nave. Null hasta que arranca la escena.</summary>
        public ShipAuthority? Authority => _authority;

        /// <summary>Mandos puestos.</summary>
        public ShipInput Input => _input;

        /// <summary>Si la lleva una base, entrando o saliendo.</summary>
        public bool InManeuver => _maneuver != null;

        /// <summary>Si está estacionada en una base.</summary>
        public bool Docked => _dockGround != null;

        /// <summary>Si, destruida, espera a que la pidan desde una base en lugar de volver sola.</summary>
        public bool RecoveredByBase { get; set; }

        /// <summary>Si está destruida.</summary>
        public bool Destroyed => _authority?.Destroyed ?? false;

        /// <summary>Si el jugador va a bordo.</summary>
        public bool PlayerAboard => player != null && player.IsAboard;

        /// <summary>Si la cámara está fuera, detrás de la nave (GDD §2: primera y tercera persona).</summary>
        public bool ThirdPerson { get; private set; }

        /// <summary>Altura sobre el suelo, m.</summary>
        public float Altitude => planet != null ? planet.AltitudeAt(ScenePosition(_current.Position)) : 0f;

        /// <summary>Configura las referencias (constructor de escena y tests).</summary>
        public void Configure(Planet targetPlanet, PlanetaryCharacter character)
        {
            planet = targetPlanet;
            player = character;
        }

        /// <summary>
        /// Entrega la nave a una maniobra automática. Al terminar llama a <paramref name="ended"/>; mientras dura, los mandos no
        /// hacen nada.
        /// </summary>
        public void BeginManeuver(DockingManeuver maneuver, Action? ended)
        {
            _dockGround = null;
            _maneuver = maneuver;
            _maneuverTime = 0f;
            _maneuverEnded = ended;
        }

        /// <summary>Deja la nave estacionada en una base; <paramref name="ground"/> es el piso al que se baja.</summary>
        public void Dock(ShipState parked, Planet ground)
        {
            _maneuver = null;
            _dockGround = ground;
            _body!.SetVisible(true);
            Place(parked);
        }

        /// <summary>Mandos del piloto. Quedan puestos hasta que se cambian.</summary>
        public void SetInput(ShipInput input) => _input = input;

        /// <summary>Mirar alrededor sin girar la nave: grados hacia la derecha y hacia arriba.</summary>
        public void SetFreeLook(Vector2 degrees) => _freeLook = degrees;

        /// <summary>Cambia entre primera y tercera persona.</summary>
        public void ToggleView()
        {
            ThirdPerson = !ThirdPerson;
            _chaseRotation = transform.rotation;
        }

        /// <summary>Si el jugador está a pie, al lado de la nave posada.</summary>
        public bool CanBoard => !Destroyed && !PlayerAboard && _current.Landed && player != null && !player.InterfaceOpen && _world != null
            && _world.DistanceTo(player.transform.position + player.transform.up) <= boardDistance;

        /// <summary>Sube al jugador como piloto. Falso si no puede.</summary>
        public bool Board()
        {
            if (!CanBoard || player!.Authority == null || _authority!.Board(player.Authority, _current) < 0)
            {
                return false;
            }

            _input = default;
            _chaseRotation = transform.rotation;
            player.EnterShip();
            return true;
        }

        /// <summary>Baja al jugador al costado. Solo con la nave posada.</summary>
        public bool Leave()
        {
            if (!PlayerAboard || player!.Authority == null || !_authority!.Leave(player.Authority, _current))
            {
                return false;
            }

            _input = default;
            if (_dockGround != null)
            {
                var floor = (_body!.ExitPoint.position + transform.up * 0.05f - _dockGround.transform.position).ToDouble();
                player.ExitShip(_dockGround, floor, _current.Forward);
                return true;
            }

            var exit = (_body!.ExitPoint.position - planet!.transform.position).ToDouble();

            // Posada sobre otra cosa (la cubierta de una base), el suelo del planeta queda muy abajo.
            var ground = OnGround(exit);
            player.ExitShip(planet, exit.Magnitude - ground.Magnitude > SurfaceExitHeight ? exit : ground, _current.Forward);
            return true;
        }

        private void Start()
        {
            if (planet == null || player == null)
            {
                return;
            }

            _body = GetComponent<ShipBody>();
            _settings = ShipSettings.Basic(BalanceSource.Load(), new ShipPrototypeValues
            {
                CruiseSpeed = cruiseSpeed,
                DestroyImpactSpeed = destroyImpactSpeed,
            });
            _world = new UnityShipWorld(planet, _body);
            _authority = new ShipAuthority(_settings, _clock);
            _start = ShipState.At(OnGround((transform.position - planet.transform.position).ToDouble()), transform.forward.ToDouble(), true);
            Place(_start);
        }

        private void FixedUpdate()
        {
            if (_authority == null)
            {
                return;
            }

            _clock.UtcNow += TimeSpan.FromSeconds(Time.fixedDeltaTime);
            if (_authority.Destroyed)
            {
                if (!RecoveredByBase && _authority.DestroyedFor.TotalSeconds >= recoverDelay)
                {
                    _authority.Recover();
                    _body!.SetVisible(true);
                    Place(_start);
                }

                return;
            }

            _previous = _current;
            if (_maneuver != null)
            {
                StepManeuver(_maneuver);
                return;
            }

            if (Docked)
            {
                return;
            }

            _current = _authority.Step(_current, _input, _world!, Time.fixedDeltaTime);
            Show(_current.Position, UnityShipWorld.RotationOf(_current));
            if (_authority.Destroyed)
            {
                Explode();
            }
        }

        private void StepManeuver(DockingManeuver maneuver)
        {
            _maneuverTime += Time.fixedDeltaTime;
            _current = maneuver.At(_maneuverTime);
            Show(_current.Position, UnityShipWorld.RotationOf(_current));
            if (_maneuverTime >= maneuver.Duration)
            {
                _maneuver = null;
                _maneuverEnded?.Invoke();
            }
        }

        private void Update()
        {
            if (_authority == null || _authority.Destroyed)
            {
                return;
            }

            var alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            Show(_previous.Position + (_current.Position - _previous.Position) * alpha,
                Quaternion.Slerp(UnityShipWorld.RotationOf(_previous), UnityShipWorld.RotationOf(_current), alpha));

            var thrust = PlayerAboard && !_current.Landed ? 0.35f + 0.65f * Mathf.Max(0f, (float)_input.Throttle) : 0f;
            _power = Mathf.MoveTowards(_power, thrust, Time.deltaTime * 2f);
            var gearDown = _maneuver != null ? _maneuver.GearDownAt(_maneuverTime) : _current.Landed || Altitude < GearAltitude;
            _body!.Present(gearDown, _power, Time.deltaTime);
            _body.SetCabinLights(PlayerAboard && !ThirdPerson);
        }

        private void LateUpdate()
        {
            if (!PlayerAboard || player!.CameraPivot == null)
            {
                return;
            }

            var pivot = player.CameraPivot;
            var look = Quaternion.Euler(-_freeLook.y, _freeLook.x, 0f);
            if (!ThirdPerson)
            {
                var lean = Mathf.Sign(_freeLook.x) * LeanDistance * Mathf.InverseLerp(70f, 150f, Mathf.Abs(_freeLook.x));
                pivot.SetPositionAndRotation(_body!.PilotEye.position + transform.right * lean, transform.rotation * look);
                return;
            }

            // La cámara llega un poco después que la nave, así se nota el giro.
            _chaseRotation = Quaternion.Slerp(_chaseRotation, transform.rotation, 1f - Mathf.Exp(-6f * Time.deltaTime));
            var rotation = _chaseRotation * look;
            var target = transform.position + transform.up * 2.5f;
            var direction = rotation * new Vector3(0f, 0.28f, -1f).normalized;
            var distance = _world!.Raycast(target, direction, chaseDistance, out var obstacle) ? Mathf.Max(2f, obstacle - 0.5f) : chaseDistance;
            pivot.SetPositionAndRotation(target + direction * distance, rotation * Quaternion.Euler(8f, 0f, 0f));
        }

        private void Place(ShipState state)
        {
            _current = state;
            _previous = state;
            _input = default;
            Show(state.Position, UnityShipWorld.RotationOf(state));
        }

        // Quien va a bordo se mueve con la nave: el origen flotante sigue al jugador.
        private void Show(Vector3d local, Quaternion rotation)
        {
            transform.SetPositionAndRotation(ScenePosition(local), rotation);
            if (PlayerAboard)
            {
                player!.transform.SetPositionAndRotation(transform.position, rotation);
            }
        }

        private void Explode()
        {
            Debug.Log($"[4] Nave destruida: choque a {_current.ImpactSpeed:F1} m/s");
            ShipExplosion.Spawn(planet!, transform.position + transform.up * 1.5f, _current.Velocity.ToUnity());
            _body!.SetVisible(false);
            _body.SetCabinLights(false);
            _power = 0f;
            if (PlayerAboard)
            {
                player!.ExitShip(planet!, OnGround(_current.Position), _current.Forward);
            }
        }

        private Vector3d OnGround(Vector3d local)
        {
            var up = local.Normalized;
            return up * (planet!.SurfaceRadiusAt(up.ToUnity()) + 0.05);
        }

        private Vector3 ScenePosition(Vector3d local) => planet!.transform.position + local.ToUnity();

        /// <summary>Reloj que avanza con los pasos de simulación.</summary>
        private sealed class StepClock : IServerClock
        {
            public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;
        }
    }
}
