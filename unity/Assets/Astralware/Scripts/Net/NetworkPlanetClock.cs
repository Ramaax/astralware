#nullable enable

using System;
using Astralware.Core.Time;
using Astralware.Game.Planets;
using FishNet.Managing.Timing;
using UnityEngine;

namespace Astralware.Game.Net
{
    /// <summary>
    /// Hora del planeta en red: sale del tick del servidor, que FishNet sincroniza con los clientes, así todos ven el sol
    /// en el mismo lugar. Empieza de cero con el servidor; la hora persistente llega con la persistencia (etapa 7).
    /// </summary>
    [RequireComponent(typeof(TimeManager))]
    public sealed class NetworkPlanetClock : MonoBehaviour, IServerClock
    {
        private TimeManager? _time;

        /// <inheritdoc />
        public DateTimeOffset UtcNow => _time == null
            ? DateTimeOffset.UnixEpoch
            : DateTimeOffset.UnixEpoch.AddSeconds(_time.TicksToTime(_time.Tick));

        private void Awake()
        {
            _time = GetComponent<TimeManager>();
        }

        private void Start()
        {
            var sky = FindAnyObjectByType<PlanetSky>();
            if (sky != null)
            {
                sky.Clock = this;
            }
        }
    }
}
