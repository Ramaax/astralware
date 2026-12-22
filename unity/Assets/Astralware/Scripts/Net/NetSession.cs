#nullable enable

using System;
using System.Globalization;
using FishNet.Managing;
using UnityEngine;

namespace Astralware.Game.Net
{
    /// <summary>
    /// Arranque de la prueba 1b. Lee la línea de comandos:
    /// <list type="bullet">
    /// <item><c>-server</c>: servidor dedicado (con <c>-batchmode -nographics</c> queda sin ventana).</item>
    /// <item><c>-client</c>: cliente; <c>-address</c> (por defecto 127.0.0.1) y <c>-port</c> (por defecto 7770).</item>
    /// <item><c>-bot</c>: el jugador lo mueve un bot (pruebas automáticas); <c>-seed N</c> lo hace distinto.</item>
    /// <item><c>-lat MS</c> y <c>-loss F</c>: latencia simulada por sentido y pérdida (0,02 = 2 %). Solo en builds de desarrollo.</item>
    /// <item><c>-duration S</c>: cierra tras S segundos y escribe el resumen de mediciones.</item>
    /// </list>
    /// Sin argumentos muestra botones para elegir.
    /// </summary>
    [RequireComponent(typeof(NetworkManager), typeof(NetMetrics))]
    public sealed class NetSession : MonoBehaviour
    {
        private const ushort DefaultPort = 7770;

        private NetworkManager? _network;
        private NetMetrics? _metrics;
        private float _quitAt = -1f;
        private string _address = "127.0.0.1";
        private bool _chosen;

        /// <summary>Crea la fuente de entrada del jugador local según la línea de comandos.</summary>
        public static IPlayerIntent CreateIntentForLocalPlayer(int ownerId)
        {
            if (HasArg("-bot"))
            {
                var seed = TryGetArg("-seed", out var s) && int.TryParse(s, out var parsed) ? parsed : ownerId;
                return new BotIntent(seed);
            }

            return new KeyboardIntent();
        }

        /// <summary>Al crearse la cámara del jugador se apaga la cámara general de la escena.</summary>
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
            _network = GetComponent<NetworkManager>();
            _metrics = GetComponent<NetMetrics>();
        }

        private void Start()
        {
            if (_network == null)
            {
                return;
            }

            ConfigureLatency();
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

            if (HasArg("-client"))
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

        private void OnApplicationQuit()
        {
            // Si se cierra a mano también queda el resumen en el log.
            if (_quitAt > 0f)
            {
                _metrics?.WriteFinalSummary();
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 520, 260), GUI.skin.box);
            GUILayout.Label("Astralware: prueba técnica 1b (FishNet)");
            if (!_chosen && _network != null && !_network.IsServerStarted && !_network.IsClientStarted)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Dirección del servidor:", GUILayout.Width(150));
                _address = GUILayout.TextField(_address, GUILayout.Width(150));
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Servidor + jugador (host)"))
                {
                    StartServer();
                    StartClient();
                }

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
            _chosen = true;
            if (Application.isBatchMode)
            {
                // Sin ventana basta con 60 fotogramas por segundo (el tick es 30). FishNet aplica su propio límite al
                // arrancar el servidor, así que se fija en su ServerManager. Mismo valor que la prueba 1c.
                _network!.ServerManager.SetFrameRate(60);
                Application.targetFrameRate = 60;
            }

            var port = TryGetArg("-port", out var p) && ushort.TryParse(p, out var parsed) ? parsed : DefaultPort;
            _network!.ServerManager.StartConnection(port);
            Debug.Log($"[1b] Servidor iniciado en el puerto {port}");
        }

        private void StartClient()
        {
            _chosen = true;
            if (Application.isBatchMode)
            {
                // FishNet aplica el límite de su ClientManager (500 por defecto) al conectar.
                _network!.ClientManager.SetFrameRate(60);
                Application.targetFrameRate = 60;
            }

            var port = TryGetArg("-port", out var p) && ushort.TryParse(p, out var parsed) ? parsed : DefaultPort;
            _network!.ClientManager.StartConnection(_address, port);
            Debug.Log($"[1b] Cliente conectando a {_address}:{port}");
        }

        private void ConfigureLatency()
        {
            var hasLatency = TryGetArg("-lat", out var lat);
            var hasLoss = TryGetArg("-loss", out var loss);
            if (!hasLatency && !hasLoss)
            {
                return;
            }

            var simulator = _network!.TransportManager.LatencySimulator;
            simulator.SetEnabled(true);
            if (hasLatency && long.TryParse(lat, out var ms))
            {
                simulator.SetLatency(ms);
            }

            if (hasLoss && double.TryParse(loss, NumberStyles.Float, CultureInfo.InvariantCulture, out var fraction))
            {
                simulator.SetPacketLoss(fraction);
            }

            Debug.Log($"[1b] Simulación de red: latencia {simulator.GetLatency()} ms por sentido, pérdida {simulator.GetPacketLost():P1}" +
                      (Debug.isDebugBuild ? string.Empty : " (ATENCIÓN: solo funciona en builds de desarrollo)"));
        }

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
