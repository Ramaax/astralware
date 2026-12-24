#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Data;

namespace Astralware.Core.Characters
{
    /// <summary>
    /// Valores de prueba para lo que el GDD todavía no define. Solo se usan mientras el dato de balance sea null:
    /// al decidirlo en data/balance/character.json, manda el dato.
    /// </summary>
    public sealed class SurvivalPrototypeValues
    {
        /// <summary>Velocidad arrastrándose herido, m/s.</summary>
        public double? CrawlSpeed { get; set; }

        /// <summary>Velocidad de impacto que no hace daño, m/s.</summary>
        public double? FallSafeSpeed { get; set; }

        /// <summary>HP perdidos por cada m/s por encima de la velocidad segura.</summary>
        public double? FallDamagePerSpeed { get; set; }

        /// <summary>Alcance de la herramienta desde los ojos, m.</summary>
        public double? MiningReachMeters { get; set; }

        /// <summary>Segundos de extracción continua por cada entrega.</summary>
        public double? MiningIntervalSeconds { get; set; }

        /// <summary>Unidades por entrega.</summary>
        public int? MiningUnitsPerInterval { get; set; }
    }

    /// <summary>Reglas de supervivencia y minería manual ya resueltas para un traje.</summary>
    public sealed class SurvivalSettings
    {
        private readonly IReadOnlyList<ResourceTierData> _tiers;

        private SurvivalSettings(BalanceData data, SuitTierData suit, SurvivalPrototypeValues? prototype)
        {
            var character = data.Character;
            _tiers = data.Resources.Tiers;
            MaxIntegrity = suit.Hp;
            PlateSlots = suit.Plates;
            LoadCells = suit.InventoryColumns * suit.InventoryRows;
            DownedDuration = TimeSpan.FromSeconds(character.DownedSeconds);
            CrawlSpeed = Positive(character.CrawlSpeed ?? prototype?.CrawlSpeed, "character.crawlSpeed");
            FallSafeSpeed = Positive(character.FallSafeSpeed ?? prototype?.FallSafeSpeed, "character.fallSafeSpeed");
            FallDamagePerSpeed = Positive(character.FallDamagePerSpeed ?? prototype?.FallDamagePerSpeed, "character.fallDamagePerSpeed");
            MiningReach = Positive(character.MiningReachMeters ?? prototype?.MiningReachMeters, "character.miningReachMeters");
            MiningInterval = Positive(character.MiningIntervalSeconds ?? prototype?.MiningIntervalSeconds, "character.miningIntervalSeconds");
            MiningUnits = (int)Positive(character.MiningUnitsPerInterval ?? prototype?.MiningUnitsPerInterval, "character.miningUnitsPerInterval");
        }

        /// <summary>Integridad completa del traje: es la salud del jugador (GDD §7).</summary>
        public int MaxIntegrity { get; }

        /// <summary>Huecos de placa del traje.</summary>
        public int PlateSlots { get; }

        /// <summary>Celdas del inventario del traje.</summary>
        public int LoadCells { get; }

        /// <summary>Duración del estado herido.</summary>
        public TimeSpan DownedDuration { get; }

        /// <summary>Velocidad arrastrándose, m/s.</summary>
        public double CrawlSpeed { get; }

        /// <summary>Velocidad de impacto que no hace daño, m/s.</summary>
        public double FallSafeSpeed { get; }

        /// <summary>HP por cada m/s de más.</summary>
        public double FallDamagePerSpeed { get; }

        /// <summary>Alcance de la herramienta, m.</summary>
        public double MiningReach { get; }

        /// <summary>Segundos entre entregas.</summary>
        public double MiningInterval { get; }

        /// <summary>Unidades por entrega.</summary>
        public int MiningUnits { get; }

        /// <summary>
        /// Reglas para un tier de traje. Lanza <see cref="PendingDesignException"/> si falta un valor pendiente y no hay
        /// uno de prueba.
        /// </summary>
        public static SurvivalSettings ForSuit(BalanceData data, int suitTier, SurvivalPrototypeValues? prototype)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (suitTier < 1 || suitTier > data.Suits.Tiers.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(suitTier), suitTier, "No existe ese tier de traje.");
            }

            return new SurvivalSettings(data, data.Suits.Tiers[suitTier - 1], prototype);
        }

        /// <summary>Daño al tocar el suelo a una velocidad (m/s, positiva hacia abajo).</summary>
        public int FallDamage(double landingSpeed)
        {
            var excess = landingSpeed - FallSafeSpeed;
            return excess > 0 ? (int)Math.Round(excess * FallDamagePerSpeed, MidpointRounding.AwayFromZero) : 0;
        }

        /// <summary>Si un tier se puede extraer a mano: T1 y T2 (GDD §4).</summary>
        public bool CanMineByHand(int tier) => _tiers[tier - 1].ManualExtraction;

        /// <summary>Unidades por celda de un tier.</summary>
        public int StackSize(int tier) => _tiers[tier - 1].StackSize;

        private static double Positive(double? value, string key)
        {
            var result = PendingDesignException.Require(value, key);
            return result > 0 && !double.IsInfinity(result)
                ? result
                : throw new BalanceDataException($"'{key}' debe ser mayor que cero; vale {result}.");
        }
    }
}
