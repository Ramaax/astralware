#nullable enable

using System;
using Astralware.Core.Time;
using UnityEngine;

namespace Astralware.Game.Planets
{
    /// <summary>
    /// Reloj de la escena sin red: arranca en la hora cero del ciclo y se puede acelerar para ver pasar el día.
    /// Solo para probar; en red manda el reloj del servidor.
    /// </summary>
    [RequireComponent(typeof(PlanetSky))]
    public sealed class PrototypeClock : MonoBehaviour, IServerClock
    {
        /// <summary>Cuántas veces más rápido que lo normal avanza la hora.</summary>
        public float Speed { get; set; } = 1f;

        /// <inheritdoc />
        public DateTimeOffset UtcNow { get; private set; } = DateTimeOffset.UnixEpoch;

        private void Awake()
        {
            GetComponent<PlanetSky>().Clock = this;
        }

        private void Update()
        {
            UtcNow += TimeSpan.FromSeconds(Time.deltaTime * Speed);
        }
    }
}
