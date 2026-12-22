#nullable enable

using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Astralware.Game.Net
{
    /// <summary>
    /// Mediciones de la prueba de red: correcciones de la predicción del jugador local, ancho de banda, RTT y
    /// tiempo de tick del servidor. Escribe una línea "[1b]" cada intervalo y un resumen al cerrar.
    /// </summary>
    public sealed class NetMetrics : MonoBehaviour
    {
        [SerializeField] private float reportInterval = 5f;

        private readonly List<double> _corrections = new List<double>();
        private readonly List<double> _allCorrections = new List<double>();
        private readonly List<double> _tickMs = new List<double>();
        private readonly List<double> _allTickMs = new List<double>();
        private readonly List<double> _rtts = new List<double>();
        private readonly Stopwatch _tickWatch = new Stopwatch();
        private NetworkManager? _network;
        private long _clientBytes;
        private long _serverBytes;
        private long _totalClientBytes;
        private float _windowStart;
        private float _clientStart = -1f;
        private bool _subscribed;

        /// <summary>Texto corto para el HUD.</summary>
        public string Summary { get; private set; } = string.Empty;

        /// <summary>Segundos desde la conexión que se excluyen del resumen "en juego" (aparición y primera caída).</summary>
        private const float WarmupSeconds = 3f;

        private readonly List<double> _playCorrections = new List<double>();
        private double _travelled;
        private int _missingInputs;
        private int _totalMissingInputs;

        /// <summary>Registra una corrección del jugador local, en metros.</summary>
        public void RecordCorrection(double meters)
        {
            _corrections.Add(meters);
            _allCorrections.Add(meters);
            if (_clientStart >= 0f && Time.unscaledTime - _clientStart > WarmupSeconds)
            {
                _playCorrections.Add(meters);
            }
        }

        /// <summary>Registra un tick en que el servidor no tenía la entrada de un jugador con dueño.</summary>
        public void RecordMissingInput()
        {
            _missingInputs++;
            _totalMissingInputs++;
        }

        /// <summary>Suma distancia recorrida por el jugador local (para comprobar que se movió).</summary>
        public void RecordTravel(double meters) => _travelled += meters;

        private void Start()
        {
            _network = GetComponent<NetworkManager>();
            _windowStart = Time.unscaledTime;
        }

        private void Update()
        {
            if (_network == null)
            {
                return;
            }

            if (!_subscribed && _network.TransportManager != null && _network.TransportManager.Transport != null)
            {
                var transport = _network.TransportManager.Transport;
                transport.OnClientReceivedData += OnClientData;
                transport.OnServerReceivedData += OnServerData;
                _network.TimeManager.OnPreTick += OnPreTick;
                _network.TimeManager.OnPostTick += OnPostTick;
                _subscribed = true;
            }

            if (_network.ClientManager.Started && _clientStart < 0f)
            {
                _clientStart = Time.unscaledTime;
            }

            if (Time.unscaledTime - _windowStart >= reportInterval)
            {
                Report();
            }
        }

        private void OnDestroy()
        {
            if (_subscribed && _network != null && _network.TransportManager.Transport != null)
            {
                _network.TransportManager.Transport.OnClientReceivedData -= OnClientData;
                _network.TransportManager.Transport.OnServerReceivedData -= OnServerData;
                _network.TimeManager.OnPreTick -= OnPreTick;
                _network.TimeManager.OnPostTick -= OnPostTick;
            }
        }

        /// <summary>Escribe el resumen de toda la sesión.</summary>
        public void WriteFinalSummary()
        {
            var inv = CultureInfo.InvariantCulture;
            if (_clientStart >= 0f)
            {
                var seconds = Mathf.Max(1f, Time.unscaledTime - _clientStart);
                Debug.Log(string.Format(inv,
                    "[1b] RESUMEN cliente: {0} correcciones, media {1:F2} cm, p99 {2:F2} cm, máx {3:F2} cm; bajada media {4:F2} KB/s; RTT medio {5:F0} ms",
                    _allCorrections.Count, Mean(_allCorrections) * 100, Percentile(_allCorrections, 0.99) * 100,
                    Max(_allCorrections) * 100, _totalClientBytes / 1024.0 / seconds, Mean(_rtts)));
                Debug.Log(string.Format(inv,
                    "[1b] RESUMEN cliente tras la aparición ({0:F0} s): {1} correcciones, media {2:F3} cm, p99 {3:F3} cm, máx {4:F2} cm; distancia recorrida {5:F0} m",
                    WarmupSeconds, _playCorrections.Count, Mean(_playCorrections) * 100, Percentile(_playCorrections, 0.99) * 100,
                    Max(_playCorrections) * 100, _travelled));
            }

            if (_network != null && _network.ServerManager.Started)
            {
                Debug.Log(string.Format(inv, "[1b] RESUMEN servidor: {0} ticks, tick medio {1:F3} ms, p99 {2:F3} ms, máx {3:F3} ms, clientes {4}, entradas faltantes {5}",
                    _allTickMs.Count, Mean(_allTickMs), Percentile(_allTickMs, 0.99), Max(_allTickMs), _network.ServerManager.Clients.Count, _totalMissingInputs));
            }
        }

        private void Report()
        {
            var seconds = Time.unscaledTime - _windowStart;
            var inv = CultureInfo.InvariantCulture;
            var lines = new List<string>();
            if (_network != null && _network.ClientManager.Started)
            {
                var rtt = _network.TimeManager.RoundTripTime;
                _rtts.Add(rtt);
                lines.Add(string.Format(inv, "cliente: RTT {0} ms, bajada {1:F2} KB/s, correcciones n={2} media {3:F2} cm p99 {4:F2} cm máx {5:F2} cm, recorrido {6:F0} m",
                    rtt, _clientBytes / 1024.0 / seconds, _corrections.Count, Mean(_corrections) * 100,
                    Percentile(_corrections, 0.99) * 100, Max(_corrections) * 100, _travelled));
            }

            if (_network != null && _network.ServerManager.Started)
            {
                lines.Add(string.Format(inv, "servidor: {0} clientes, recibido de todos {1:F2} KB/s, tick medio {2:F3} ms p99 {3:F3} ms, entradas faltantes {4}",
                    _network.ServerManager.Clients.Count, _serverBytes / 1024.0 / seconds, Mean(_tickMs), Percentile(_tickMs, 0.99), _missingInputs));
            }

            Summary = string.Join("\n", lines);
            foreach (var line in lines)
            {
                Debug.Log("[1b] " + line);
            }

            _corrections.Clear();
            _tickMs.Clear();
            _missingInputs = 0;
            _clientBytes = 0;
            _serverBytes = 0;
            _windowStart = Time.unscaledTime;
        }

        private void OnClientData(ClientReceivedDataArgs args)
        {
            _clientBytes += args.Data.Count;
            _totalClientBytes += args.Data.Count;
        }

        private void OnServerData(ServerReceivedDataArgs args) => _serverBytes += args.Data.Count;

        private void OnPreTick() => _tickWatch.Restart();

        private void OnPostTick()
        {
            if (_network == null || !_network.ServerManager.Started)
            {
                return;
            }

            var ms = _tickWatch.Elapsed.TotalMilliseconds;
            _tickMs.Add(ms);
            _allTickMs.Add(ms);
        }

        private static double Mean(List<double> values)
        {
            if (values.Count == 0)
            {
                return 0;
            }

            var sum = 0.0;
            foreach (var v in values)
            {
                sum += v;
            }

            return sum / values.Count;
        }

        private static double Max(List<double> values)
        {
            var max = 0.0;
            foreach (var v in values)
            {
                max = System.Math.Max(max, v);
            }

            return max;
        }

        private static double Percentile(List<double> values, double p)
        {
            if (values.Count == 0)
            {
                return 0;
            }

            var sorted = new List<double>(values);
            sorted.Sort();
            var index = (int)System.Math.Ceiling(p * sorted.Count) - 1;
            return sorted[System.Math.Max(0, System.Math.Min(index, sorted.Count - 1))];
        }
    }
}
