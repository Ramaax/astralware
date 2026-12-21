#nullable enable

using Astralware.Core.Mathematics;
using UnityEngine;

namespace Astralware.Game.Prototype
{
    /// <summary>Conversión entre vectores de Unity (float) y de la biblioteca de reglas (double).</summary>
    public static class VectorConversions
    {
        /// <summary>Unity a doble precisión.</summary>
        public static Vector3d ToDouble(this Vector3 v) => new Vector3d(v.x, v.y, v.z);

        /// <summary>Doble precisión a Unity. Solo para coordenadas locales pequeñas.</summary>
        public static Vector3 ToUnity(this Vector3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
    }
}
