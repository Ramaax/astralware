#nullable enable

using System.Collections.Generic;
using Astralware.Core.Mathematics;

namespace Astralware.Core.Planets
{
    /// <summary>
    /// Genera piedras irregulares de caras planas (T1, GDD §22): una esfera recortada por planos al azar.
    /// </summary>
    public static class RockBuilder
    {
        private const int Subdivisions = 2;
        private const int Cuts = 14;

        /// <summary>
        /// Construye una piedra. <paramref name="width"/> es el radio horizontal y <paramref name="height"/> el vertical,
        /// en metros; <paramref name="up"/> es la vertical del lugar.
        /// </summary>
        public static SphereMeshData Build(DeterministicRandom random, Vector3d center, Vector3d up, double width, double height)
        {
            var normals = new Vector3d[Cuts];
            var distances = new double[Cuts];
            for (var i = 0; i < Cuts; i++)
            {
                normals[i] = random.NextDirection();
                distances[i] = random.Range(0.62, 0.92);
            }

            var sphere = IcosphereBuilder.Build(Subdivisions);
            var vertices = new List<Vector3d>(sphere.Vertices.Count);
            foreach (var direction in sphere.Vertices)
            {
                var distance = 1.0;
                for (var i = 0; i < Cuts; i++)
                {
                    var toward = Vector3d.Dot(direction, normals[i]);
                    if (toward > 0 && distances[i] / toward < distance)
                    {
                        distance = distances[i] / toward;
                    }
                }

                var local = direction * distance;
                var vertical = Vector3d.Dot(local, up);
                vertices.Add(center + (local - up * vertical) * width + up * (vertical * height));
            }

            return new SphereMeshData(vertices, sphere.Triangles);
        }
    }
}
