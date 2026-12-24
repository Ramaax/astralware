#nullable enable

using Astralware.Game.Prototype;
using UnityEngine;

namespace Astralware.Game.Bases
{
    /// <summary>
    /// Suelo de una base flotante para el motor de personajes, que siempre camina alrededor de un centro. El centro queda tan abajo
    /// que el piso se siente plano: a 10 m del medio, la vertical se inclina 0,3°.
    /// </summary>
    public sealed class SpaceBaseGround : Planet
    {
        /// <summary>Distancia del centro de gravedad al piso de la base, m.</summary>
        public const float Depth = 2000f;

        [SerializeField] private Planet? planet;

        /// <inheritdoc />
        public override float Radius => Depth;

        /// <inheritdoc />
        public override float Gravity => planet != null ? planet.Gravity : 0f;

        /// <summary>Usa la gravedad de un planeta, que es la misma en todos lados (GDD §4).</summary>
        public void Configure(Planet reference) => planet = reference;

        /// <inheritdoc />
        public override float SurfaceRadiusAt(Vector3 direction) => Depth;
    }
}
