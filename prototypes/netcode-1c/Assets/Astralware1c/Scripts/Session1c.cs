#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.NetCode;
using Unity.Netcode;
using Unity.Networking.Transport;
using UnityEngine;

namespace Astralware.Netcode1c
{
    /// <summary>
    /// Arranque de la prueba 1c (mismos argumentos que 1b, salvo la red simulada; ver README).
    /// El servidor crea un jugador por conexión y le asigna la propiedad.
    /// </summary>
    [RequireComponent(typeof(Metrics1c))]
    public sealed class Session1c : MonoBehaviour
    {
        private const ushort DefaultPort = 7979;

        [SerializeField] private GameObject? playerPrefab;
        [SerializeField] private Transform[] spawns = Array.Empty<Transform>();

        private readonly Dictionary<int, GameObject> _players = new Dictionary<int, GameObject>();
        private Metrics1c? _metrics;
        private float _quitAt = -1f;
        private string _address = "127.0.0.1";
        private bool _started;
        private int _nextSpawn;

        /// <summary>Configura el prefab y los puntos de aparición (constructor de escena).</summary>
        public void Configure(GameObject prefab, Transform[] spawnPoints)
        {
            playerPrefab = prefab;
            spawns = spawnPoints;
        }

        /// <summary>Fuente de entrada del jugador local según la línea de comandos.</summary>
        public static IPlayerIntent CreateIntentForLocalPlayer(int ownerId)
        {
            if (HasArg("-bot"))
            {
                var seed = TryGetArg("-seed", out var s) && int.TryParse(s, out var parsed) ? parsed : ownerId;
                return new BotIntent(seed);
            }

            return new KeyboardIntent();
        }

        /// <summary>Apaga la cámara general cuando aparece la del jugador.</summary>
        public static void OnLocalCameraCreated()
        {
            var overview = GameObject.Find("Cámara general");
            if (overview != null)
            {
                overview.SetActive(false);
            }
        }

        private void Awake()
        {
            _metrics = GetComponent<Metrics1c>();
            Netcode.OnConnectionEvent += OnConnectionEvent;
        }

        private void OnDestroy()
        {
            Netcode.OnConnectionEvent -= OnConnectionEvent;
        }

        private void Start()
        {
            if (TryGetArg("-address", out var address))
            {
                _address = address;
            }

            if (TryGetArg("-duration", out var d) && float.TryParse(d, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
            {
                _quitAt = Time.unscaledTime + seconds;
            }

            if (HasArg("-server"))
            {
                StartServer();
            }
            else if (HasArg("-client"))
            {
                StartClient();
            }
        }

        private void Update()
        {
            if (_quitAt > 0f && Time.unscaledTime >= _quitAt)
            {
                _quitAt = -1f;
                _metrics?.WriteFinalSummary();
                Application.Quit();
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 520, 220), GUI.skin.box);
            GUILayout.Label("Astralware: prueba técnica 1c (Unity Netcode 7.3, GhostObjects)");
            if (!_started)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Dirección del servidor:", GUILayout.Width(150));
                _address = GUILayout.TextField(_address, GUILayout.Width(150));
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Solo jugador (conectar al servidor)"))
                {
                    StartClient();
                }

                if (GUILayout.Button("Solo servidor"))
                {
                    StartServer();
                }
            }
            else if (_metrics != null)
            {
                GUILayout.Label(_metrics.Summary.Length > 0 ? _metrics.Summary : "Midiendo…");
                GUILayout.Label("WASD, ratón, Shift correr, Espacio saltar, Ctrl o C agacharse, Esc libera el cursor");
            }

            GUILayout.EndArea();
        }

        private void StartServer()
        {
            _started = true;
            if (Application.isBatchMode)
            {
                Application.targetFrameRate = 120;
            }

            var port = Port();
            var ok = Netcode.Listen(NetworkEndpoint.AnyIpv4.WithPort(port));
            Debug.Log($"[1c] Servidor {(ok ? "escuchando" : "NO pudo escuchar")} en el puerto {port}");
        }

        private void StartClient()
        {
            _started = true;
            if (Application.isBatchMode)
            {
                // Sin ventana, sin límite iría a cientos de FPS y gastaría CPU de más (comparación con 1b).
                Application.targetFrameRate = 60;
            }

            var port = Port();
            Netcode.Connect(NetworkEndpoint.Parse(_address, port));
            Debug.Log($"[1c] Cliente conectando a {_address}:{port}");
        }

        private void OnConnectionEvent(Connection connection, NetcodeConnectionEvent connectionEvent)
        {
            Debug.Log($"[1c] Conexión {connectionEvent.State} (id {connection.NetworkId.Value})");
            if (!connection.World.IsServer() || playerPrefab == null)
            {
                return;
            }

            var id = connection.NetworkId.Value;
            if (connectionEvent.State == ConnectionState.State.Connected && !_players.ContainsKey(id))
            {
                var spawn = spawns.Length > 0 ? spawns[_nextSpawn++ % spawns.Length] : transform;
                var player = Instantiate(playerPrefab, spawn.position, spawn.rotation);
                player.GetComponent<GhostObject>().OwnerNetworkId = connection.NetworkId;
                _players[id] = player;
            }
            else if (connectionEvent.State == ConnectionState.State.Disconnected && _players.TryGetValue(id, out var existing))
            {
                Destroy(existing);
                _players.Remove(id);
            }
        }

        private static ushort Port() => TryGetArg("-port", out var p) && ushort.TryParse(p, out var parsed) ? parsed : DefaultPort;

        private static bool HasArg(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        private static bool TryGetArg(string name, out string value)
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, name);
            if (i >= 0 && i + 1 < args.Length)
            {
                value = args[i + 1];
                return true;
            }

            value = string.Empty;
            return false;
        }
    }
}
