#nullable enable

using System;

namespace Astralware.Core.Ships
{
    /// <summary>
    /// Mandos del piloto en un paso. Todos van de -1 a 1; lo que llegue fuera de rango o no sea un número se corrige, porque en
    /// red lo manda el cliente.
    /// </summary>
    public readonly struct ShipInput
    {
        /// <summary>Crea la entrada.</summary>
        public ShipInput(double throttle, double strafe, double lift, double pitch, double yaw, double roll)
        {
            Throttle = Clamp(throttle);
            Strafe = Clamp(strafe);
            Lift = Clamp(lift);
            Pitch = Clamp(pitch);
            Yaw = Clamp(yaw);
            Roll = Clamp(roll);
        }

        /// <summary>Adelante (positivo) y atrás.</summary>
        public double Throttle { get; }

        /// <summary>Derecha (positivo) e izquierda.</summary>
        public double Strafe { get; }

        /// <summary>Subir (positivo) y bajar. Subir también despega y bajar cerca del suelo aterriza.</summary>
        public double Lift { get; }

        /// <summary>Cabeceo: proa arriba (positivo) o abajo.</summary>
        public double Pitch { get; }

        /// <summary>Guiñada: proa a la derecha (positivo) o a la izquierda.</summary>
        public double Yaw { get; }

        /// <summary>Alabeo: inclinarse a la derecha (positivo) o a la izquierda.</summary>
        public double Roll { get; }

        private static double Clamp(double value) => double.IsNaN(value) ? 0 : Math.Max(-1, Math.Min(1, value));
    }
}
