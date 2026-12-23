#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Mathematics;
using Astralware.Core.Movement;

namespace Astralware.Core.Planets
{
    /// <summary>
    /// Coloca yacimientos en posiciones aleatorias de la superficie (GDD §4), sobre suelo poco inclinado y sin encimarse.
    /// </summary>
    public static class DepositPlacer
    {
        /// <summary>Radio aproximado que ocupa un yacimiento, en metros.</summary>
        public const double FootprintRadius = 5;

        /// <summary>Distancia mínima entre yacimientos, en metros. Solo evita que se encimen.</summary>
        public const double MinSeparation = 30;

        // Coseno de 25°: con más pendiente las rocas quedan colgadas.
        private const double MinSlopeCosine = 0.906;
        private const int AttemptsPerDeposit = 2000;

        /// <summary>Coloca los yacimientos pedidos. Falla si el planeta no tiene lugar para todos.</summary>
        public static IReadOnlyList<ResourceDeposit> Place(PlanetSurface surface, ulong seed, IReadOnlyList<DepositRequest> requests)
        {
            if (surface == null)
            {
                throw new ArgumentNullException(nameof(surface));
            }

            if (requests == null)
            {
                throw new ArgumentNullException(nameof(requests));
            }

            var deposits = new List<ResourceDeposit>();
            foreach (var request in requests)
            {
                // Una secuencia por tier: cambiar la cantidad de un tier no vuelve a sortear los anteriores.
                var random = new DeterministicRandom(DeterministicRandom.Combine(seed, 100UL + (ulong)request.Tier));
                for (var i = 0; i < request.Count; i++)
                {
                    var position = FindSpot(surface, random, deposits);
                    var material = request.Materials[i % request.Materials.Count];
                    var rocks = BuildRocks(surface, position, random);
                    deposits.Add(new ResourceDeposit(deposits.Count, request.Tier, material, position, rocks));
                }
            }

            return deposits;
        }

        private static Vector3d FindSpot(PlanetSurface surface, DeterministicRandom random, List<ResourceDeposit> placed)
        {
            for (var attempt = 0; attempt < AttemptsPerDeposit; attempt++)
            {
                var position = surface.PointAt(random.NextDirection());
                if (IsFlat(surface, position) && IsFree(position, placed))
                {
                    return position;
                }
            }

            throw new InvalidOperationException(
                $"No hay lugar para más yacimientos: se colocaron {placed.Count} en un planeta de {surface.Radius:F0} m de radio.");
        }

        private static bool IsFlat(PlanetSurface surface, Vector3d position)
        {
            var up = position.Normalized;
            var right = PlanetaryMotor.AnyTangent(up) * FootprintRadius;
            var forward = Vector3d.Cross(right, up);
            return IsFlatAt(surface, position)
                && IsFlatAt(surface, position + right) && IsFlatAt(surface, position - right)
                && IsFlatAt(surface, position + forward) && IsFlatAt(surface, position - forward);
        }

        private static bool IsFlatAt(PlanetSurface surface, Vector3d position) =>
            surface.SlopeCosine(surface.TriangleAt(position)) >= MinSlopeCosine;

        private static bool IsFree(Vector3d position, List<ResourceDeposit> placed)
        {
            foreach (var other in placed)
            {
                if (Vector3d.Distance(position, other.Position) < MinSeparation)
                {
                    return false;
                }
            }

            return true;
        }

        private static IReadOnlyList<SphereMeshData> BuildRocks(PlanetSurface surface, Vector3d position, DeterministicRandom random)
        {
            // Una roca grande que se ve de lejos, rodeada de otras más chicas.
            var up = position.Normalized;
            var rocks = new List<SphereMeshData> { RockBuilder.Build(random, position + up * 1.2, up, 2.4, 3.2) };
            var count = 5 + random.NextInt(4);
            for (var i = 0; i < count; i++)
            {
                var side = Vector3d.ProjectOnPlane(random.NextDirection(), up).Normalized;
                var ground = surface.PointAt(position + side * random.Range(2.2, FootprintRadius - 0.8));
                var size = random.Range(0.6, 1.5);
                rocks.Add(RockBuilder.Build(random, ground + up * size * 0.35, up, size, size * random.Range(0.8, 1.4)));
            }

            return rocks;
        }
    }
}
