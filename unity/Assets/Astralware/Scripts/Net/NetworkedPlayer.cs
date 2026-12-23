#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Characters;
using Astralware.Core.Mathematics;
using Astralware.Core.Mining;
using Astralware.Core.Movement;
using Astralware.Core.Planets;
using Astralware.Core.Time;
using Astralware.Game.Characters;
using Astralware.Game.Prototype;
using Astralware.Game.Survival;
using FishNet.Connection;
using FishNet.Managing.Timing;
using FishNet.Object;
using FishNet.Object.Prediction;
using FishNet.Transporting;
using FishNet.Utility.Template;
using UnityEngine;

namespace Astralware.Game.Net
{
    /// <summary>
    /// Jugador en red de la prueba 1b (FishNet, predicción de cliente).
    /// El cliente dueño envía solo su entrada; el servidor ejecuta <see cref="PlanetaryMotor"/> y devuelve el estado
    /// autoritativo. El cliente predice con el mismo motor y, al recibir el estado, reconcilia y repite las entradas
    /// pendientes. Nunca se acepta una posición enviada por el cliente.
    /// Los demás jugadores (1d-bis) no se predicen: el servidor manda una instantánea compacta cada
    /// <see cref="SnapshotInterval"/> ticks y el cliente la interpola con un retraso fijo. El reenvío de estados de
    /// FishNet está desactivado en el prefab, así que la entrada y el estado completo solo van al dueño.
    /// Etapa 3: si la escena tiene <see cref="SurvivalWorld"/>, el servidor también decide integridad, daño por caída, estado
    /// herido, muerte y minería (<see cref="CharacterAuthority"/>). El cliente manda si usa la herramienta y hacia dónde
    /// mira; nunca informa daño ni material.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class NetworkedPlayer : TickNetworkBehaviour, ISurvivalView
    {
        /// <summary>Entrada de un tick (cliente → servidor).</summary>
        public struct ReplicateData : IReplicateData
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
            /// <summary>Usar la herramienta.</summary>
            public bool Mine;
            /// <summary>Inclinación de la mirada en radianes, positiva hacia arriba.</summary>
            public float Pitch;

            private uint _tick;

            /// <inheritdoc />
            public void Dispose() { }

            /// <inheritdoc />
            public uint GetTick() => _tick;

            /// <inheritdoc />
            public void SetTick(uint value) => _tick = value;
        }

        /// <summary>Estado autoritativo de un tick (servidor → clientes).</summary>
        public struct ReconcileData : IReconcileData
        {
            /// <summary>Pies, local al planeta.</summary>
            public Vector3 Position;
            /// <summary>Dirección del cuerpo.</summary>
            public Vector3 Forward;
            /// <summary>Velocidad tangente.</summary>
            public Vector3 HorizontalVelocity;
            /// <summary>Velocidad vertical.</summary>
            public float VerticalSpeed;
            /// <summary>Apoyado.</summary>
            public bool Grounded;
            /// <summary>Agachado.</summary>
            public bool Crouching;
            /// <summary>Estado del personaje; el cliente lo necesita para predecir el movimiento.</summary>
            public byte Condition;
            /// <summary>Integridad del traje.</summary>
            public ushort Integrity;
            /// <summary>Segundos que le quedan herido.</summary>
            public byte DownedSeconds;

            private uint _tick;

            /// <inheritdoc />
            public void Dispose() { }

            /// <inheritdoc />
            public uint GetTick() => _tick;

            /// <inheritdoc />
            public void SetTick(uint value) => _tick = value;
        }

        /// <summary>Ticks entre instantáneas de un jugador para los demás (3 = 10 por segundo a 30 Hz).</summary>
        public const int SnapshotInterval = 3;

        /// <summary>Retraso de interpolación de los demás jugadores, en ticks (~267 ms a 30 Hz).</summary>
        public const int InterpolationDelayTicks = 8;

        private const int MaxSnapshots = 16;

        private struct Snapshot
        {
            public uint Tick;
            public Vector3d Position;
            public Vector3d Forward;
            public bool Grounded;
            public bool Crouching;
        }

        // Bits del último byte de la instantánea.
        private const byte CrouchingFlag = 1;
        private const byte AirborneFlag = 2;

        [SerializeField] private Transform? visual;
        [SerializeField] private SuitAnimator? suit;
        [SerializeField] private float lookSensitivity = 0.1f;

        private readonly MotorSettings _settings = new MotorSettings();
        private Planet? _planet;
        private UnityMotorWorld? _world;
        private MotorState _state;
        private readonly List<Snapshot> _snapshots = new List<Snapshot>(MaxSnapshots);

        // Solo en el cliente dueño.
        private Camera? _camera;
        private Vector3d _look;
        private float _pitch;
        private Vector2 _move;
        private bool _run;
        private bool _crouch;
        private bool _jump;
        private IPlayerIntent? _intent;
        private Vector3d _preReconcilePosition;
        private NetMetrics? _metrics;
        private bool _mine;

        // Reglas de la etapa 3; null en las escenas que no las usan.
        private SurvivalWorld? _survival;
        private CharacterMovement? _movement;

        // Solo en el servidor.
        private CharacterAuthority? _authority;
        private MotorState _spawn;
        private int _sentLoadVersion;

        // En el cliente dueño, lo último que mandó el servidor.
        private CharacterCondition _condition;
        private int _integrity;
        private int _downedSeconds;
        private MaterialAmount[] _load = Array.Empty<MaterialAmount>();

        /// <summary>Visto desde un cliente que no es el dueño: se interpola, no se simula.</summary>
        private bool IsRemoteView => !IsServerStarted && !IsOwner;

        /// <summary>Estado simulado actual (local al planeta).</summary>
        public MotorState State => _state;

        /// <summary>Reglas de supervivencia en el servidor, o null en un cliente.</summary>
        public CharacterAuthority? Authority => _authority;

        /// <inheritdoc />
        public int Integrity => _authority?.Integrity ?? _integrity;

        /// <inheritdoc />
        public int MaxIntegrity => _survival != null ? _survival.Settings.MaxIntegrity : 0;

        /// <inheritdoc />
        public CharacterCondition Condition => _authority?.Condition ?? _condition;

        /// <inheritdoc />
        public float DownedSeconds => _authority != null ? (float)_authority.DownedRemaining.TotalSeconds : _downedSeconds;

        /// <inheritdoc />
        public IReadOnlyList<MaterialAmount> LoadItems => _authority != null ? _authority.Load.Items : _load;

        /// <inheritdoc />
        public ResourceDeposit? FindTarget() => _movement == null || _survival == null || _planet == null
            ? null
            : _planet.Deposits?.FindDeposit(_movement.EyesOf(_state), CharacterInput.AimDirection(_state, AimPitch), _survival.Settings.MiningReach);

        // La cámara gira al revés: su inclinación positiva mira hacia abajo.
        private float AimPitch => -_pitch * Mathf.Deg2Rad;

        /// <summary>Fuente de entrada del dueño: teclado por defecto, o un bot para las pruebas automáticas.</summary>
        public void SetIntent(IPlayerIntent intent) => _intent = intent;

        private void Awake()
        {
            SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        }

        /// <inheritdoc />
        public override void OnStartNetwork()
        {
            _planet = FindAnyObjectByType<Planet>();
            if (_planet == null)
            {
                Debug.LogError("[1b] No hay planeta en la escena");
                return;
            }

            _world = new UnityMotorWorld(_planet.transform, GetComponent<CapsuleCollider>(), _settings);
            var local = (transform.position - _planet.transform.position).ToDouble();
            _state = MotorState.At(local, transform.forward.ToDouble());
            _look = _state.Forward;
            _survival = FindAnyObjectByType<SurvivalWorld>();
            if (_survival != null)
            {
                _movement = new CharacterMovement(_settings, _survival.Settings.CrawlSpeed);
                _condition = CharacterCondition.Active;
                _integrity = _survival.Settings.MaxIntegrity;
            }

            ApplyTransform();
        }

        /// <inheritdoc />
        public override void OnStartServer()
        {
            _metrics = FindAnyObjectByType<NetMetrics>();
            if (_survival != null && _movement != null)
            {
                _authority = new CharacterAuthority(_survival.Settings, _movement, new TickClock(TimeManager));
                _spawn = _state;
            }

            // Jugadores simulados por el servidor (prueba de carga 1d): sin dueño, los mueve un bot en el servidor.
            if (!Owner.IsValid)
            {
                _intent = new BotIntent(1000 + ObjectId);
            }
        }

        /// <inheritdoc />
        public override void OnStartClient()
        {
            _metrics = FindAnyObjectByType<NetMetrics>();
            if (!IsOwner)
            {
                return;
            }

            // Primera persona: el dueño no ve su propio cuerpo.
            if (visual != null)
            {
                foreach (var r in visual.GetComponentsInChildren<Renderer>())
                {
                    r.enabled = false;
                }
            }

            _intent ??= NetSession.CreateIntentForLocalPlayer(this);
            if (!Application.isBatchMode)
            {
                var cameraGo = new GameObject("Cámara del jugador");
                _camera = cameraGo.AddComponent<Camera>();
                _camera.nearClipPlane = 0.05f;
                _camera.farClipPlane = 20000f;
                cameraGo.AddComponent<AudioListener>();
                NetSession.OnLocalCameraCreated();
                if (_survival != null)
                {
                    cameraGo.AddComponent<SurvivalHud>().View = this;
                }
            }

            PredictionManager.OnPreReconcile += OnPreReconcile;
            PredictionManager.OnPostReconcile += OnPostReconcile;
        }

        /// <inheritdoc />
        public override void OnStopClient()
        {
            if (IsOwner)
            {
                PredictionManager.OnPreReconcile -= OnPreReconcile;
                PredictionManager.OnPostReconcile -= OnPostReconcile;
            }

            if (_camera != null)
            {
                Destroy(_camera.gameObject);
            }
        }

        private void Update()
        {
            if (IsRemoteView)
            {
                // En cada fotograma: FishNet no suaviza objetos ajenos sin reenvío de estados.
                UpdateRemoteView();
                return;
            }

            if (!IsController || _intent == null)
            {
                return;
            }

            var frame = _intent.Read(Time.deltaTime);
            _move = frame.Move;
            _run = frame.Run;
            _crouch = frame.Crouch;
            _jump = frame.Jump;
            _mine = frame.Mine;
            if (frame.GiveUp && Condition == CharacterCondition.Downed)
            {
                RequestGiveUp();
            }

            // La mirada se aplica en cada fotograma, sin esperar al tick, para que la cámara responda al instante.
            var up = _state.Up;
            var yaw = Quaternion.AngleAxis(frame.LookDelta.x * lookSensitivity, up.ToUnity());
            _look = (yaw * _look.ToUnity()).ToDouble();
            _pitch = Mathf.Clamp(_pitch - frame.LookDelta.y * lookSensitivity, -85f, 85f);
        }

        private void LateUpdate()
        {
            UpdateSuit();
            if (_camera == null || _planet == null)
            {
                return;
            }

            // La cámara sigue al gráfico suavizado; la orientación es la mirada local.
            var source = visual != null ? visual : transform;
            var up = (source.position - _planet.transform.position).normalized;
            var look = Vector3.ProjectOnPlane(_look.ToUnity(), up);
            if (look.sqrMagnitude < 1e-8f)
            {
                look = _state.Forward.ToUnity();
            }

            _look = look.normalized.ToDouble();
            _camera.transform.position = source.position + up * (float)_settings.EyeHeight(_state.Crouching);
            _camera.transform.rotation = Quaternion.LookRotation(look, up) * Quaternion.Euler(_pitch, 0f, 0f);
        }

        /// <inheritdoc />
        protected override void TimeManager_OnTick()
        {
            if (IsRemoteView)
            {
                return;
            }

            PerformReplicate(BuildInput());
        }

        /// <inheritdoc />
        protected override void TimeManager_OnPostTick()
        {
            if (IsRemoteView)
            {
                return;
            }

            if (_authority != null && _survival!.CanRespawn(_authority))
            {
                // Prueba: reaparece donde entró. Elegir una base propia llega en la etapa 5.
                _authority.Respawn();
                _state = _spawn;
                ApplyTransform();
            }

            CreateReconcile();
            SendLoadIfChanged();
            if (IsServerInitialized && (TimeManager.LocalTick + (uint)ObjectId) % SnapshotInterval == 0)
            {
                // La dirección se codifica con la posición ya redondeada a float, igual que la decodifica el cliente.
                var position = _state.Position.ToUnity();
                var up = position.ToDouble().Normalized;
                var flags = (byte)((_state.Crouching ? CrouchingFlag : 0) | (_state.Grounded ? 0 : AirborneFlag));
                SendSnapshot(position, EncodeYaw(up, _state.Forward), flags);
            }
        }

        private void SendLoadIfChanged()
        {
            if (_authority == null || !Owner.IsValid || _authority.Load.Version == _sentLoadVersion)
            {
                return;
            }

            _sentLoadVersion = _authority.Load.Version;
            var items = _authority.Load.Items;
            var materials = new string[items.Count];
            var units = new int[items.Count];
            for (var i = 0; i < items.Count; i++)
            {
                materials[i] = items[i].Material;
                units[i] = items[i].Units;
            }

            ReceiveLoad(Owner, materials, units);
        }

        [TargetRpc]
        private void ReceiveLoad(NetworkConnection target, string[] materials, int[] units)
        {
            var load = new MaterialAmount[materials.Length];
            for (var i = 0; i < load.Length; i++)
            {
                load[i] = new MaterialAmount(materials[i], units[i]);
            }

            _load = load;
        }

        /// <summary>Morir estando herido. El servidor comprueba el estado; solo lo puede pedir el dueño.</summary>
        [ServerRpc]
        private void RequestGiveUp() => _authority?.GiveUp();

        [ObserversRpc(ExcludeOwner = true)]
        private void SendSnapshot(Vector3 position, ushort yaw, byte flags, Channel channel = Channel.Unreliable)
        {
            if (!IsRemoteView)
            {
                return;
            }

            var tick = TimeManager.LastPacketTick.LastRemoteTick;
            var local = position.ToDouble();
            var snapshot = new Snapshot
            {
                Tick = tick,
                Position = local,
                Forward = DecodeYaw(local.Normalized, yaw),
                Grounded = (flags & AirborneFlag) == 0,
                Crouching = (flags & CrouchingFlag) != 0,
            };

            // Se insertan en orden de tick; los repetidos o demasiado viejos se descartan.
            var index = _snapshots.Count;
            while (index > 0 && _snapshots[index - 1].Tick > tick)
            {
                index--;
            }

            if (index > 0 && _snapshots[index - 1].Tick == tick)
            {
                return;
            }

            if (index == 0 && _snapshots.Count >= MaxSnapshots)
            {
                return;
            }

            _snapshots.Insert(index, snapshot);
            if (_snapshots.Count > MaxSnapshots)
            {
                _snapshots.RemoveAt(0);
            }
        }

        private void UpdateRemoteView()
        {
            if (_snapshots.Count == 0)
            {
                return;
            }

            var renderTick = TimeManager.Tick + TimeManager.GetTickPercentAsDouble() - InterpolationDelayTicks;
            Snapshot result;
            var velocity = Vector3d.Zero;
            if (renderTick <= _snapshots[0].Tick)
            {
                result = _snapshots[0];
            }
            else if (renderTick >= _snapshots[_snapshots.Count - 1].Tick)
            {
                // Sin extrapolar: si faltan instantáneas, se queda en la última.
                result = _snapshots[_snapshots.Count - 1];
                _snapshots.RemoveRange(0, _snapshots.Count - 1);
            }
            else
            {
                var i = 1;
                while (_snapshots[i].Tick < renderTick)
                {
                    i++;
                }

                var a = _snapshots[i - 1];
                var b = _snapshots[i];
                var t = (renderTick - a.Tick) / (b.Tick - a.Tick);
                var forward = Vector3.Slerp(a.Forward.ToUnity(), b.Forward.ToUnity(), (float)t).ToDouble();
                result = new Snapshot
                {
                    Tick = a.Tick,
                    Position = a.Position + (b.Position - a.Position) * t,
                    Forward = forward,
                    Grounded = t < 0.5 ? a.Grounded : b.Grounded,
                    Crouching = t < 0.5 ? a.Crouching : b.Crouching,
                };
                // La velocidad no viaja por la red: sale de las dos instantáneas y solo sirve para animar el traje.
                velocity = (b.Position - a.Position) * (1.0 / ((b.Tick - a.Tick) * TimeManager.TickDelta));
                _snapshots.RemoveRange(0, i - 1);
            }

            var up = result.Position.Normalized;
            _state = new MotorState(result.Position, result.Forward, Vector3d.ProjectOnPlane(velocity, up), Vector3d.Dot(velocity, up),
                result.Grounded, result.Crouching);
            ApplyTransform();
        }

        /// <summary>Ángulo de la dirección en el plano tangente, respecto de una tangente de referencia fija.</summary>
        private static ushort EncodeYaw(Vector3d up, Vector3d forward)
        {
            var reference = PlanetaryMotor.AnyTangent(up);
            var side = Vector3d.Cross(up, reference);
            var angle = Math.Atan2(Vector3d.Dot(forward, side), Vector3d.Dot(forward, reference));
            return (ushort)Math.Round((angle + Math.PI) / (2 * Math.PI) * ushort.MaxValue);
        }

        private static Vector3d DecodeYaw(Vector3d up, ushort yaw)
        {
            var reference = PlanetaryMotor.AnyTangent(up);
            var side = Vector3d.Cross(up, reference);
            var angle = yaw / (double)ushort.MaxValue * 2 * Math.PI - Math.PI;
            return reference * Math.Cos(angle) + side * Math.Sin(angle);
        }

        private ReplicateData BuildInput()
        {
            if (!IsController)
            {
                return default;
            }

            return new ReplicateData
            {
                Move = _move,
                Look = _look.ToUnity(),
                Run = _run,
                Crouch = _crouch,
                Jump = _jump,
                Mine = _mine,
                Pitch = AimPitch,
            };
        }

        /// <inheritdoc />
        public override void CreateReconcile()
        {
            var rd = new ReconcileData
            {
                Position = _state.Position.ToUnity(),
                Forward = _state.Forward.ToUnity(),
                HorizontalVelocity = _state.HorizontalVelocity.ToUnity(),
                VerticalSpeed = (float)_state.VerticalSpeed,
                Grounded = _state.Grounded,
                Crouching = _state.Crouching,
                Condition = (byte)Condition,
                Integrity = (ushort)Integrity,
                DownedSeconds = (byte)Mathf.Clamp(Mathf.CeilToInt(DownedSeconds), 0, byte.MaxValue),
            };
            PerformReconcile(rd);
        }

        [Replicate]
        private void PerformReplicate(ReplicateData rd, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            if (_world == null)
            {
                return;
            }

            if (IsRemoteView)
            {
                return;
            }

            var inputReceived = true;
            if (IsServerStarted && Owner.IsValid && !IsOwner && state.ContainsTicked())
            {
                if (!state.ContainsCreated())
                {
                    // No llegó la entrada de este tick: FishNet llama con datos vacíos. Repetir la última entrada
                    // se probó en 1d-bis y empeoró las correcciones (casi siempre la entrada llega tarde y se aplica igual).
                    _metrics?.RecordMissingInput();
                    inputReceived = false;
                }
            }

            var input = new MotorInput(rd.Move.x, rd.Move.y, rd.Look.ToDouble(), rd.Run, rd.Crouch, rd.Jump);
            var before = _state.Position;
            if (_authority != null)
            {
                var conditionBefore = _authority.Condition;
                var loadBefore = _authority.Load.TotalUnits;
                _state = _authority.Step(_state, new CharacterInput(input, rd.Pitch, rd.Mine), _world, _planet!.Deposits, TimeManager.TickDelta, inputReceived);
                if (Owner.IsValid && _authority.Condition != conditionBefore)
                {
                    Debug.Log($"[3] Servidor: jugador {OwnerId} pasa a {_authority.Condition}, integridad {_authority.Integrity}, material {loadBefore}");
                }
            }
            else if (_movement != null)
            {
                _state = _movement.Step(_state, input, _condition, _world, TimeManager.TickDelta);
                PredictFallDamage();
            }
            else
            {
                _state = PlanetaryMotor.Step(_state, input, _settings, _world, TimeManager.TickDelta);
            }

            if (IsOwner && state.ContainsTicked() && !state.ContainsReplayed())
            {
                // Solo pasos nuevos (no repeticiones de reconciliación).
                _metrics?.RecordTravel(Vector3d.Distance(before, _state.Position));
            }
            ApplyTransform();
        }

        /// <summary>
        /// El cliente anticipa el daño de su propia caída con las reglas del servidor: si no, seguiría corriendo hasta que le
        /// llegue el aviso y se vería un tirón. Es solo una predicción: cada estado del servidor la reemplaza.
        /// </summary>
        private void PredictFallDamage()
        {
            if (_survival == null || _condition != CharacterCondition.Active)
            {
                return;
            }

            _integrity = Mathf.Max(0, _integrity - _survival.Settings.FallDamage(_state.LandingSpeed));
            if (_integrity == 0)
            {
                _condition = CharacterCondition.Downed;
                _downedSeconds = (int)_survival.Settings.DownedDuration.TotalSeconds;
            }
        }

        [Reconcile]
        private void PerformReconcile(ReconcileData rd, Channel channel = Channel.Unreliable)
        {
            if (IsRemoteView)
            {
                return;
            }

            _state = new MotorState(rd.Position.ToDouble(), rd.Forward.ToDouble(), rd.HorizontalVelocity.ToDouble(),
                rd.VerticalSpeed, rd.Grounded, rd.Crouching);
            _condition = (CharacterCondition)rd.Condition;
            _integrity = rd.Integrity;
            _downedSeconds = rd.DownedSeconds;
            ApplyTransform();
        }

        private void OnPreReconcile(uint clientTick, uint serverTick) => _preReconcilePosition = _state.Position;

        private void OnPostReconcile(uint clientTick, uint serverTick)
        {
            // Corrección = cuánto cambió la posición predicha del tick actual tras aplicar el estado del servidor.
            _metrics?.RecordCorrection(Vector3d.Distance(_preReconcilePosition, _state.Position));
        }

        /// <summary>Anima el traje con el movimiento simulado (el dueño no lo ve: primera persona).</summary>
        private void UpdateSuit()
        {
            if (suit == null || _planet == null)
            {
                return;
            }

            var facing = Quaternion.LookRotation(_state.Forward.ToUnity(), _state.Up.ToUnity());
            var local = Quaternion.Inverse(facing) * _state.HorizontalVelocity.ToUnity();
            local.y = (float)_state.VerticalSpeed;
            suit.SetMotion(local, _state.Grounded, _state.Crouching, Time.deltaTime);
        }

        private void ApplyTransform()
        {
            if (_planet == null)
            {
                return;
            }

            transform.position = _planet.transform.position + _state.Position.ToUnity();
            transform.rotation = Quaternion.LookRotation(_state.Forward.ToUnity(), _state.Up.ToUnity());
        }

        /// <summary>Hora del servidor en ticks.</summary>
        private sealed class TickClock : IServerClock
        {
            private readonly TimeManager _time;

            public TickClock(TimeManager time)
            {
                _time = time;
            }

            public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch.AddSeconds(_time.TicksToTime(_time.Tick));
        }
    }
}
