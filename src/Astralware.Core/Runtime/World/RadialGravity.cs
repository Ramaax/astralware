#nullable enable

using Astralware.Core.Mathematics;

namespace Astralware.Core.World
{
    /// <summary>
    /// Gravedad de un planeta esférico: hacia su centro y de la misma intensidad en todos los
    /// planetas (GDD §4). La intensidad concreta está pendiente en el GDD; quien llama la proporciona.
    /// </summary>
    public sealed class RadialGravity
    {
        /// <summary>Centro del planeta en coordenadas de mundo.</summary>
        public Vector3d Center { get; }

        /// <summary>Aceleración en m/s².</summary>
        public double Acceleration { get; }

        /// <summary>Crea la gravedad de un planeta.</summary>
        public RadialGravity(Vector3d center, double acceleration)
        {
            Center = center;
            Acceleration = acceleration;
        }

        /// <summary>Dirección "arriba" en un punto (alejándose del centro).</summary>
        public Vector3d UpAt(Vector3d position) => (position - Center).Normalized;

        /// <summary>Aceleración de gravedad en un punto.</summary>
        public Vector3d AccelerationAt(Vector3d position) => -UpAt(position) * Acceleration;

        /// <summary>Altura sobre una superficie de radio dado.</summary>
        public double AltitudeAt(Vector3d position, double surfaceRadius) => Vector3d.Distance(position, Center) - surfaceRadius;
    }
}
