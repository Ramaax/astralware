#nullable enable

using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Unity.Netcode;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Astralware.Netcode1c
{
    /// <summary>
    /// Mediciones de la prueba 1c, con el mismo formato que 1b: correcciones de la predicción del jugador local,
    /// distancia recorrida, RTT y tiempo de trabajo por fotograma del servidor (incluye la simulación de Unity Netcode).
    /// El ancho de banda no se mide aquí: Unity Netcode lo expone en su Profiler, no por API simple.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class Metrics1c : MonoBehaviour
    {
        private const float WarmupSeconds = 3f;
        [SerializeField] private float reportInterval = 5f;

        private readonly List<double> _corrections = new List<double>();
        private readonly List<double> _playCorrections = new List<double>();
        private readonly List<double> _frameMs = new List<double>();
        private readonly List<double> _allFrameMs = new List<double>();
        private readonly List<double> _rtts = new List<double>();
        private readonly Stopwatch _frameWatch = new Stopwatch();
        private double _travelled;
        private float _windowStart;
        private float _clientStart = -1f;

        /// <summary>Texto corto para el HUD.</summary>
        public string Summary { get; private set; } = string.Empty;

        /// <summary>Registra una corrección, en metros.</summary>
        public void RecordCorrection(double meters)
        {
            _corrections.Add(meters);
            if (_clientStart >= 0f && Time.unscaledTime - _clientStart > WarmupSeconds)
            {
                _playCorrections.Add(meters);
            }
        }

        /// <summary>Suma distancia recorrida por el jugador local.</summary>
        public void RecordTravel(double meters) => _travelled += meters;

        private void Update()
        {
            // Orden de ejecución muy temprano: el cronómetro abarca la actualización de los mundos de Unity Netcode
            // y termina en LateUpdate.
            _frameWatch.Restart();
            if (Netcode.IsClientRole && _clientStart < 0f)
            {
                _clientStart = Time.unscaledTime;
            }

            if (Time.unscaledTime - _windowStart >= reportInterval)
            {
                Report();
            }
        }

        private void LateUpdate()
        {
            if (Netcode.IsServerRole && !Netcode.IsClientRole)
            {
                var ms = _frameWatch.Elapsed.TotalMilliseconds;
                _frameMs.Add(ms);
                _allFrameMs.Add(ms);
            }
        }

        /// <summary>Escribe el resumen de la sesión.</summary>
        public void WriteFinalSummary()
        {
            var inv = CultureInfo.InvariantCulture;
            if (_clientStart >= 0f)
            {
                Debug.Log(string.Format(inv,
                    "[1c] RESUMEN cliente tras la aparición ({0:F0} s): {1} correcciones, media {2:F3} cm, p99 {3:F3} cm, máx {4:F2} cm; distancia recorrida {5:F0} m; RTT medio {6:F0} ms",
                    WarmupSeconds, _playCorrections.Count, Mean(_playCorrections) * 100, Percentile(_playCorrections, 0.99) * 100,
                    Max(_playCorrections) * 100, _travelled, Mean(_rtts)));
            }

            if (_allFrameMs.Count > 0)
            {
                Debug.Log(string.Format(inv, "[1c] RESUMEN servidor: {0} fotogramas, trabajo medio {1:F3} ms, p99 {2:F3} ms, máx {3:F3} ms",
                    _allFrameMs.Count, Mean(_allFrameMs), Percentile(_allFrameMs, 0.99), Max(_allFrameMs)));
            }
        }

        private void Report()
        {
            var seconds = Time.unscaledTime - _windowStart;
            var inv = CultureInfo.InvariantCulture;
            var lines = new List<string>();
            if (Netcode.IsClientRole && !Netcode.IsServerRole)
            {
                var rtt = Netcode.LocalConnection.RTT;
                _rtts.Add(rtt);
                lines.Add(string.Format(inv, "cliente: RTT {0:F0} ms, correcciones n={1} media {2:F3} cm p99 {3:F3} cm máx {4:F2} cm, recorrido {5:F0} m",
                    rtt, _corrections.Count, Mean(_corrections) * 100, Percentile(_corrections, 0.99) * 100, Max(_corrections) * 100, _travelled));
            }

            if (_frameMs.Count > 0)
            {
                lines.Add(string.Format(inv, "servidor: {0} fotogramas en {1:F1} s, trabajo medio {2:F3} ms p99 {3:F3} ms",
                    _frameMs.Count, seconds, Mean(_frameMs), Percentile(_frameMs, 0.99)));
            }

            Summary = string.Join("\n", lines);
            foreach (var line in lines)
            {
                Debug.Log("[1c] " + line);
            }

            _corrections.Clear();
            _frameMs.Clear();
            _windowStart = Time.unscaledTime;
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
