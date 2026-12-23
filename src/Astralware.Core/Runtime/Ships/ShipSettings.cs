#nullable enable

using System;
using Astralware.Core.Data;

namespace Astralware.Core.Ships
{
    /// <summary>
    /// Valores de prueba para lo que el GDD todavía no define. Solo se usan mientras el dato de balance sea null:
    /// al decidirlo en data/balance/ships.json, manda el dato.
    /// </summary>
    public sealed class ShipPrototypeValues
    {
        /// <summary>Velocidad normal, m/s.</summary>
        public double? CruiseSpeed { get; set; }

        /// <summary>Velocidad de choque que destruye la nave, m/s.</summary>
        public double? DestroyImpactSpeed { get; set; }
    }

    /// <summary>
    /// Parámetros de vuelo de la nave básica. El GDD §13 confirma que vuela sin combustible a velocidad normal; no fija números.
    /// Los que tienen valor por defecto son de manejo y de prueba, como los de MotorSettings.
    /// </summary>
    public sealed class ShipSettings
    {
        /// <summary>Crea los parámetros.</summary>
        public ShipSettings(int maxOccupants, double cruiseSpeed, double destroyImpactSpeed)
        {
            MaxOccupants = maxOccupants;
            CruiseSpeed = Positive(cruiseSpeed, nameof(cruiseSpeed));
            DestroyImpactSpeed = Positive(destroyImpactSpeed, nameof(destroyImpactSpeed));
        }

        /// <summary>Ocupantes como máximo, contando al piloto.</summary>
        public int MaxOccupants { get; }

        /// <summary>Velocidad normal hacia delante, m/s.</summary>
        public double CruiseSpeed { get; }

        /// <summary>Velocidad contra la superficie a partir de la cual el choque destruye la nave, m/s.</summary>
        public double DestroyImpactSpeed { get; }

        /// <summary>Velocidad marcha atrás y de costado, m/s.</summary>
        public double ManeuverSpeed { get; set; } = 15;

        /// <summary>Velocidad al subir y bajar, m/s.</summary>
        public double LiftSpeed { get; set; } = 10;

        /// <summary>Aceleración y frenado, m/s².</summary>
        public double Acceleration { get; set; } = 22;

        /// <summary>Giro máximo en cabeceo, radianes por segundo.</summary>
        public double PitchRate { get; set; } = 1.1;

        /// <summary>Giro máximo en guiñada, radianes por segundo.</summary>
        public double YawRate { get; set; } = 1.0;

        /// <summary>Giro máximo en alabeo, radianes por segundo.</summary>
        public double RollRate { get; set; } = 1.6;

        /// <summary>Cuánto tarda en llegar al giro pedido: aceleración angular, radianes por segundo².</summary>
        public double TurnAcceleration { get; set; } = 5;

        /// <summary>Velocidad con la que se nivela sola cerca del planeta, radianes por segundo.</summary>
        public double LevelRate { get; set; } = 0.9;

        /// <summary>Hasta esta altura sobre el suelo la nave se nivela y sigue la curva del planeta por completo, m.</summary>
        public double FullAssistAltitude { get; set; } = 150;

        /// <summary>Desde esta altura vuela libre, sin ayuda, m.</summary>
        public double NoAssistAltitude { get; set; } = 400;

        /// <summary>Distancia de las patas al suelo con la que se posa, m.</summary>
        public double TouchdownDistance { get; set; } = 0.08;

        /// <summary>Velocidad a lo largo del suelo con la que todavía se puede posar, m/s.</summary>
        public double MaxTouchdownSlide { get; set; } = 3;

        /// <summary>Pendiente máxima en la que se posa, radianes.</summary>
        public double MaxLandingSlope { get; set; } = 30 * Math.PI / 180;

        /// <summary>
        /// Parámetros de la nave básica. Lanza <see cref="PendingDesignException"/> si falta un valor pendiente y no hay uno de
        /// prueba.
        /// </summary>
        public static ShipSettings Basic(BalanceData data, ShipPrototypeValues? prototype)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            var ships = data.Ships;
            return new ShipSettings(
                ships.MaxOccupants,
                PendingDesignException.Require(ships.BasicCruiseSpeed ?? prototype?.CruiseSpeed, "ships.basicCruiseSpeed"),
                PendingDesignException.Require(ships.DestroyImpactSpeed ?? prototype?.DestroyImpactSpeed, "ships.destroyImpactSpeed"));
        }

        private static double Positive(double value, string name) => value > 0 && !double.IsInfinity(value)
            ? value
            : throw new ArgumentOutOfRangeException(name, value, "Debe ser mayor que cero.");
    }
}
