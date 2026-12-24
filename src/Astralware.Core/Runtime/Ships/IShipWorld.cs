#nullable enable

using Astralware.Core.Mathematics;

namespace Astralware.Core.Ships
{
    /// <summary>Suelo que encuentran las cuatro patas.</summary>
    public readonly struct ShipGround
    {
        /// <summary>Crea el resultado.</summary>
        public ShipGround(double nearest, double average, Vector3d normal)
        {
            Nearest = nearest;
            Average = average;
            Normal = normal;
        }

        /// <summary>Distancia de la pata más cercana al suelo, m. Negativa si está hundida.</summary>
        public double Nearest { get; }

        /// <summary>Distancia media de las patas al suelo, m.</summary>
        public double Average { get; }

        /// <summary>Normal del plano que forman los puntos de apoyo.</summary>
        public Vector3d Normal { get; }
    }

    /// <summary>
    /// Geometría con la que choca la nave. En Unity se implementa con consultas de física contra la geometría estática, que es la
    /// misma en el servidor y en el cliente.
    /// </summary>
    public interface IShipWorld
    {
        /// <summary>Altura de un punto sobre el suelo, m.</summary>
        double AltitudeAt(Vector3d position);

        /// <summary>Busca suelo bajo las patas. Falso si alguna no tiene suelo cerca.</summary>
        bool TryGetGround(ShipState pose, out ShipGround ground);

        /// <summary>Desplazamiento que saca al casco de lo que atraviesa; cero si no toca nada.</summary>
        Vector3d FindContact(ShipState pose);
    }
}
