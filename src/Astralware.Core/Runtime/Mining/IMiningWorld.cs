#nullable enable

using Astralware.Core.Mathematics;
using Astralware.Core.Planets;

namespace Astralware.Core.Mining
{
    /// <summary>Lugar donde se puede minar.</summary>
    public interface IMiningWorld
    {
        /// <summary>Yacimiento al que se apunta desde un punto, o null si no hay ninguno al alcance. Coordenadas del planeta.</summary>
        ResourceDeposit? FindDeposit(Vector3d origin, Vector3d direction, double reach);
    }
}
