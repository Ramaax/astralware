#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Mathematics;
<<<<<<< HEAD
using Astralware.Core.Mining;
=======
>>>>>>> origin/main

namespace Astralware.Core.Planets
{
    /// <summary>
    /// Planeta rocoso completo: terreno y yacimientos (GDD §4). Con la misma semilla y los mismos parámetros sale
    /// exactamente el mismo planeta en el servidor y en todos los clientes, sin enviar el terreno por la red.
    /// </summary>
<<<<<<< HEAD
    public sealed class RockyPlanet : IMiningWorld
=======
    public sealed class RockyPlanet
>>>>>>> origin/main
    {
        private RockyPlanet(ulong seed, PlanetSurface surface, IReadOnlyList<ResourceDeposit> deposits)
        {
            Seed = seed;
            Surface = surface;
            Deposits = deposits;
            Fingerprint = ComputeFingerprint(surface, deposits);
        }

        /// <summary>Semilla.</summary>
        public ulong Seed { get; }

        /// <summary>Superficie.</summary>
        public PlanetSurface Surface { get; }

        /// <summary>Yacimientos, ordenados por <see cref="ResourceDeposit.Id"/>.</summary>
        public IReadOnlyList<ResourceDeposit> Deposits { get; }

        /// <summary>
        /// Huella del planeta: resume todos los vértices y yacimientos, bit a bit. Dos equipos con la misma huella tienen
        /// el mismo planeta.
        /// </summary>
        public ulong Fingerprint { get; }

        /// <summary>Genera el planeta.</summary>
        public static RockyPlanet Generate(ulong seed, double radius, int subdivisions, RockyTerrainSettings terrain, IReadOnlyList<DepositRequest> deposits)
        {
            var heights = new RockyTerrain(seed, radius, terrain);
            var surface = new PlanetSurface(radius, subdivisions, heights.HeightAt);
            return new RockyPlanet(seed, surface, DepositPlacer.Place(surface, seed, deposits));
        }

<<<<<<< HEAD
        /// <inheritdoc />
        public ResourceDeposit? FindDeposit(Vector3d origin, Vector3d direction, double reach) =>
            DepositRaycast.Find(Surface, Deposits, origin, direction, reach);

=======
>>>>>>> origin/main
        private static ulong ComputeFingerprint(PlanetSurface surface, IReadOnlyList<ResourceDeposit> deposits)
        {
            var hash = DeterministicRandom.Combine((ulong)surface.Subdivisions, (ulong)deposits.Count);
            hash = Add(hash, surface.Vertices);
            foreach (var deposit in deposits)
            {
                hash = DeterministicRandom.Combine(hash, (ulong)deposit.Tier);
                foreach (var letter in deposit.Material)
                {
                    hash = DeterministicRandom.Combine(hash, letter);
                }

                hash = Add(hash, deposit.Position);
                foreach (var rock in deposit.Rocks)
                {
                    hash = Add(hash, rock.Vertices);
                }
            }

            return hash;
        }

        private static ulong Add(ulong hash, IReadOnlyList<Vector3d> points)
        {
            for (var i = 0; i < points.Count; i++)
            {
                hash = Add(hash, points[i]);
            }

            return hash;
        }

        private static ulong Add(ulong hash, Vector3d p)
        {
            hash = DeterministicRandom.Combine(hash, (ulong)BitConverter.DoubleToInt64Bits(p.X));
            hash = DeterministicRandom.Combine(hash, (ulong)BitConverter.DoubleToInt64Bits(p.Y));
            return DeterministicRandom.Combine(hash, (ulong)BitConverter.DoubleToInt64Bits(p.Z));
        }
    }
}
