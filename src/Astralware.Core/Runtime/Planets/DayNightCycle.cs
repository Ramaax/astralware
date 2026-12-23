#nullable enable

using System;
using Astralware.Core.Mathematics;

namespace Astralware.Core.Planets
{
    /// <summary>
    /// Ciclo de día y noche de un planeta (GDD §4). La duración está pendiente en el GDD y la da quien lo crea.
    /// Depende solo de la hora del servidor: sigue corriendo sin jugadores y todos ven la misma hora.
    /// El planeta no gira en la simulación; lo que gira es la dirección del sol, vista desde el planeta.
    /// </summary>
    public sealed class DayNightCycle
    {
        private readonly DateTimeOffset _start;
        private readonly TimeSpan _duration;

        /// <summary>Crea el ciclo. <paramref name="duration"/> es lo que dura un día completo, con su noche.</summary>
        public DayNightCycle(DateTimeOffset start, TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(duration), duration, "La duración debe ser positiva.");
            }

            _start = start;
            _duration = duration;
        }

        /// <summary>Parte del ciclo transcurrida, de 0 a 1 (sin llegar a 1).</summary>
        public double PhaseAt(DateTimeOffset now)
        {
            var ticks = (now - _start).Ticks % _duration.Ticks;
            if (ticks < 0)
            {
                ticks += _duration.Ticks;
            }

            return (double)ticks / _duration.Ticks;
        }

        /// <summary>Dirección unitaria hacia el sol, local al planeta. Gira alrededor del eje Z.</summary>
        public Vector3d SunDirectionAt(DateTimeOffset now)
        {
            var angle = PhaseAt(now) * 2 * Math.PI;
            return new Vector3d(Math.Cos(angle), Math.Sin(angle), 0);
        }

        /// <summary>
        /// Altura del sol en un punto del planeta: 1 en lo más alto, 0 en el horizonte, negativa de noche.
        /// No tiene en cuenta la sombra de las montañas.
        /// </summary>
        public double SunHeightAt(Vector3d position, DateTimeOffset now) => Vector3d.Dot(position.Normalized, SunDirectionAt(now));

        /// <summary>Si es de día en un punto del planeta.</summary>
        public bool IsDayAt(Vector3d position, DateTimeOffset now) => SunHeightAt(position, now) > 0;
    }
}
