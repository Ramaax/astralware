#nullable enable

using Astralware.Core.Mathematics;

namespace Astralware.Core.Movement
{
    /// <summary>
    /// Geometría con la que choca el personaje. En Unity se implementa con consultas de física contra la
    /// geometría estática, que es la misma en el servidor y en el cliente.
    /// </summary>
    public interface IMotorWorld
    {
        /// <summary>
        /// Busca suelo bajo <paramref name="feet"/> siguiendo <paramref name="up"/>.
        /// Devuelve la distancia con signo a mover los pies sobre la vertical para apoyarlos:
        /// positiva si están hundidos, negativa si flotan. Falso si no hay suelo cerca.
        /// </summary>
        bool TryGetGroundOffset(Vector3d feet, Vector3d up, out double offset);

        /// <summary>
        /// Saca al personaje de los obstáculos que atraviesa (paredes, rocas). Devuelve la posición corregida
        /// de los pies; si no toca nada, la misma.
        /// </summary>
        Vector3d ResolvePenetration(Vector3d feet, Vector3d up, double height);
    }
}
