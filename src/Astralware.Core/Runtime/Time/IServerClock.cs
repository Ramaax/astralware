#nullable enable

using System;

namespace Astralware.Core.Time
{
    /// <summary>
    /// Reloj de servidor. Toda regla que dependa del tiempo (ciclo estelar, producción offline,
    /// cooldowns, expiraciones) lo recibe en lugar de leer la hora del sistema (GDD §23).
    /// </summary>
    public interface IServerClock
    {
        /// <summary>Instante actual en UTC.</summary>
        DateTimeOffset UtcNow { get; }
    }

    /// <summary>Reloj real del sistema.</summary>
    public sealed class SystemServerClock : IServerClock
    {
        /// <inheritdoc />
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
