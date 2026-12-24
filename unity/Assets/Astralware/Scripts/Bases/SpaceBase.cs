#nullable enable

using System.Linq;
using Astralware.Core.Bases;
using Astralware.Core.Ships;
using Astralware.Game.Prototype;
using Astralware.Game.Ships;
using Astralware.Game.Survival;
using UnityEngine;

namespace Astralware.Game.Bases
{
    /// <summary>
    /// Base flotante T1 en la escena de un jugador, sin red (etapa 5). Decide <see cref="BaseAuthority"/>, la misma clase que usará
    /// el servidor. En la base propia empieza y reaparece el jugador, con la nave estacionada.
    /// </summary>
    [RequireComponent(typeof(SpaceBaseBody))]
    [DefaultExecutionOrder(100)]
    public sealed class SpaceBase : MonoBehaviour
    {
        private const int Tier = 1;
        private const int RoomDoor = 0;

        // Más abajo de esto ya no es la base: cae hacia el planeta.
        private const float FallDepth = 40f;

        // Hay que alejarse esto más que la distancia de aproximación para que la base vuelva a responder.
        private const double RearmMargin = 10;
        private const float MessageSeconds = 5f;

        // De la popa al centro de la nave, con un poco de aire.
        private const float PadHalfLength = 7.2f;

        [SerializeField] private Planet? planet;
        [SerializeField] private SpaceBaseGround? ground;
        [SerializeField] private PlanetaryCharacter? player;
        [SerializeField] private PlayerShip? ship;
        [SerializeField] private int ownerId;
        [SerializeField] private int playerId;

        [Tooltip("Distancia a la puerta desde la que se puede usar, m. Valor de prueba.")]
        [SerializeField] private float doorReach = 2.6f;

        private SpaceBaseBody? _body;
        private BaseAuthority? _authority;
        private DockingLayout? _layout;
        private bool _armed;
        private bool _liftReleased;
        private string _message = string.Empty;
        private float _messageUntil;

        /// <summary>Reglas de la base. Null hasta que arranca la escena.</summary>
        public BaseAuthority? Authority => _authority;

        /// <summary>Si es la base del jugador.</summary>
        public bool IsHome => ownerId == playerId;

        /// <summary>Suelo por el que se camina adentro.</summary>
        public SpaceBaseGround Ground => ground!;

        /// <summary>Lugar y orientación en las coordenadas de la nave.</summary>
        public BasePose Pose => _body!.PoseIn(planet!);

        /// <summary>Medidas de la entrada.</summary>
        public DockingLayout Layout => _layout!;

        /// <summary>Último aviso al jugador, o vacío.</summary>
        public string Message => Time.time < _messageUntil ? _message : string.Empty;

        /// <summary>Si la puerta de la sala está abierta.</summary>
        public bool DoorOpen => _authority != null && _authority.OpenDoors[RoomDoor];

        /// <summary>Si el jugador puede abrir o cerrar la puerta desde donde está.</summary>
        public bool CanUseDoor => _authority != null && PlayerInside && !player!.InterfaceOpen && _authority.HasAccess(playerId)
            && Vector3.Distance(Local(player!.transform.position), _body!.DoorPoint) <= doorReach;

        /// <summary>Si el jugador puede pedir la nave: está en su base, fuera del lugar donde se va a posar.</summary>
        public bool CanRequestShip => _authority != null && _authority.HasAccess(playerId) && PlayerInside && !player!.InterfaceOpen && ship != null
            && !ship.InManeuver && !ship.PlayerAboard && !_authority.Parking.Contains(ship.Authority)
            && Local(player!.transform.position).z < _body!.ParkPoint.z - PadHalfLength;

        private bool PlayerInside => player != null && !player.IsAboard && player.Planet == ground;

        /// <summary>Configura las referencias (constructor de escena y tests).</summary>
        public void Configure(Planet targetPlanet, PlanetaryCharacter character, PlayerShip playerShip, int owner, int localPlayer)
        {
            planet = targetPlanet;
            player = character;
            ship = playerShip;
            ownerId = owner;
            playerId = localPlayer;
            var center = new GameObject("Suelo");
            center.transform.SetParent(transform, false);
            center.transform.localPosition = Vector3.down * SpaceBaseGround.Depth;
            ground = center.AddComponent<SpaceBaseGround>();
            ground.Configure(targetPlanet);
        }

        /// <summary>Abre o cierra la puerta de la sala. Falso si no puede.</summary>
        public bool ToggleDoor()
        {
            if (!CanUseDoor)
            {
                return false;
            }

            // Sin aplastar a quien está en el medio.
            var offset = Local(player!.transform.position) - _body!.DoorPoint;
            if (DoorOpen && Mathf.Abs(offset.z) < 0.7f)
            {
                Say("No se puede cerrar: estás en la puerta");
                return false;
            }

            if (!_authority!.ToggleDoor(RoomDoor, playerId))
            {
                return false;
            }

            _body.SetDoor(DoorOpen);
            return true;
        }

        /// <summary>Trae la nave propia al estacionamiento, entera y vacía, esté donde esté (GDD §12).</summary>
        public bool RequestShip()
        {
            if (!CanRequestShip || !_authority!.RequestShip(ship!.Authority!, playerId))
            {
                return false;
            }

            ship.Dock(DockingManeuver.Parked(Pose, Layout), Ground);
            _armed = false;
            return true;
        }

        private void Start()
        {
            if (planet == null || ground == null || player == null || ship == null)
            {
                return;
            }

            _body = GetComponent<SpaceBaseBody>();
            _layout = new DockingLayout(_body.ParkPoint.ToDouble());
            _authority = new BaseAuthority(BalanceSource.Load().Bases.Tiers.Single(t => t.Tier == Tier), ownerId);
            _body.SetGate(IsHome);
            if (!IsHome)
            {
                return;
            }

            ship.RecoveredByBase = true;
            _authority.TryDock(ship.Authority!, playerId);
            ship.Dock(DockingManeuver.Parked(Pose, Layout), ground);
            var spawn = transform.TransformPoint(_body.RespawnPoint) - ground.transform.position;
            player.SetSpawn(ground, spawn.ToDouble(), transform.forward.ToDouble());
            player.GoToSpawn();
        }

        private void FixedUpdate()
        {
            if (_authority == null)
            {
                return;
            }

            if (PlayerInside && Local(player!.transform.position).y < -FallDepth)
            {
                player.SwitchGround(planet!);
            }

            if (ship!.InManeuver || ship.Destroyed || !ship.PlayerAboard)
            {
                return;
            }

            if (_authority.Parking.Contains(ship.Authority))
            {
                WatchDeparture();
            }
            else if (!ship.Docked)
            {
                WatchApproach();
            }
        }

        // GDD §9: se entra solo con la nave, y al acercarse la base hace la maniobra.
        private void WatchApproach()
        {
            var distance = (ship!.State.Position - Pose.Position).Magnitude;
            if (distance > Layout.ApproachRadius + RearmMargin)
            {
                _armed = true;
                return;
            }

            if (!_armed || distance > Layout.ApproachRadius)
            {
                return;
            }

            _armed = false;
            switch (_authority!.TryDock(ship.Authority!, playerId))
            {
                case DockResult.Accepted:
                    ship.BeginManeuver(DockingManeuver.Arrival(ship.State, Pose, Layout), () =>
                    {
                        ship.Dock(DockingManeuver.Parked(Pose, Layout), Ground);
                        _liftReleased = false;
                    });
                    break;
                case DockResult.NoAccess:
                    Say("Esta base es de otro jugador: solo entra su dueño");
                    break;
                case DockResult.Full:
                    Say("Estacionamiento lleno: la nave queda afuera");
                    break;
            }
        }

        private void WatchDeparture()
        {
            // Quien llega con la tecla de subir apretada no vuelve a salir enseguida.
            if (ship!.Input.Lift <= 0)
            {
                _liftReleased = true;
                return;
            }

            if (!_liftReleased)
            {
                return;
            }

            _liftReleased = false;
            _armed = false;
            _authority!.Undock(ship.Authority!);
            ship.BeginManeuver(DockingManeuver.Departure(Pose, Layout), null);
        }

        private void Say(string message)
        {
            _message = message;
            _messageUntil = Time.time + MessageSeconds;
        }

        private Vector3 Local(Vector3 position) => transform.InverseTransformPoint(position);
    }
}
