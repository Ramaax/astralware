#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Mathematics;

namespace Astralware.Core.Planets
{
    /// <summary>Yacimiento de un material en la superficie de un planeta (GDD §4). Es inagotable: no guarda cantidad.</summary>
    public sealed class ResourceDeposit
    {
        /// <summary>Crea el yacimiento.</summary>
        public ResourceDeposit(int id, int tier, string material, Vector3d position, IReadOnlyList<SphereMeshData> rocks)
        {
            Id = id;
            Tier = tier;
            Material = material;
            Position = position;
            Rocks = rocks;
<<<<<<< HEAD
            foreach (var rock in rocks)
            {
                foreach (var vertex in rock.Vertices)
                {
                    BoundingRadius = Math.Max(BoundingRadius, Vector3d.Distance(position, vertex));
                }
            }
=======
>>>>>>> origin/main
        }

        /// <summary>Número del yacimiento dentro del planeta. Es estable: depende solo de la semilla.</summary>
        public int Id { get; }

        /// <summary>Tier del recurso, de 1 a 4.</summary>
        public int Tier { get; }

        /// <summary>Identificador del material. Los nombres son provisionales (GDD §5, [P]).</summary>
        public string Material { get; }

        /// <summary>Punto del suelo en el que está, local al planeta.</summary>
        public Vector3d Position { get; }

        /// <summary>Rocas que lo forman, con vértices locales al planeta.</summary>
        public IReadOnlyList<SphereMeshData> Rocks { get; }
<<<<<<< HEAD

        /// <summary>Distancia de <see cref="Position"/> a la punta más lejana de sus rocas, en metros.</summary>
        public double BoundingRadius { get; }
=======
>>>>>>> origin/main
    }

    /// <summary>Qué yacimientos colocar de un tier.</summary>
    public sealed class DepositRequest
    {
        /// <summary>Crea el pedido.</summary>
        public DepositRequest(int tier, int count, IReadOnlyList<string> materials)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "No puede ser negativo.");
            }

            if (materials == null || materials.Count == 0)
            {
                throw new ArgumentException("Hace falta al menos un material.", nameof(materials));
            }

            Tier = tier;
            Count = count;
            Materials = materials;
        }

        /// <summary>Tier del recurso.</summary>
        public int Tier { get; }

        /// <summary>Cantidad de yacimientos.</summary>
        public int Count { get; }

        /// <summary>Materiales de la familia en ese tier; se reparten en partes iguales.</summary>
        public IReadOnlyList<string> Materials { get; }
    }
}
