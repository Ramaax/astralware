#nullable enable

using System;
using System.Linq;
using Astralware.Core.Data;

namespace Astralware.Core.Universe
{
    /// <summary>
    /// Ciclo de vida de una estrella (GDD §3) y disponibilidad de tiers de recurso (GDD §4).
    /// La vida corre desde la creación, independiente de actividad o desconexiones.
    /// </summary>
    public sealed class StarLifecycle
    {
        private readonly UniverseData _universe;
        private readonly ResourcesData _resources;

        /// <summary>Instante de creación de la estrella.</summary>
        public DateTimeOffset CreatedAt { get; }

        /// <summary>Instante de muerte de la estrella.</summary>
        public DateTimeOffset DiesAt => CreatedAt.AddHours(_universe.StarLifetimeHours);

        /// <summary>Crea el ciclo de una estrella.</summary>
        public StarLifecycle(DateTimeOffset createdAt, BalanceData data)
        {
            CreatedAt = createdAt;
            _universe = data.Universe;
            _resources = data.Resources;
        }

        /// <summary>Tiempo de vida restante; cero si ya murió.</summary>
        public TimeSpan Remaining(DateTimeOffset now)
        {
            var remaining = DiesAt - now;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        /// <summary>Si la estrella ya murió.</summary>
        public bool IsDead(DateTimeOffset now) => now >= DiesAt;

        /// <summary>
        /// Si un tier de recurso está disponible. Los tiers inferiores permanecen disponibles.
        /// En el instante exacto del umbral el tier ya está disponible.
        /// </summary>
        public bool IsTierAvailable(int tier, DateTimeOffset now)
        {
            if (IsDead(now) || now < CreatedAt)
            {
                return false;
            }

            var tierData = _resources.Tiers.FirstOrDefault(t => t.Tier == tier)
                ?? throw new ArgumentOutOfRangeException(nameof(tier), tier, "Tier de recurso inexistente.");

            if (tierData.AppearsAtRemainingHours == null)
            {
                return true;
            }

            return Remaining(now) <= TimeSpan.FromHours(tierData.AppearsAtRemainingHours.Value);
        }
    }
}
