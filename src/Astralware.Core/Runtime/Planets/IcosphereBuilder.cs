#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Mathematics;

namespace Astralware.Core.Planets
{
    /// <summary>Malla de esfera unitaria: vértices y triángulos (índices de a tres).</summary>
    public sealed class SphereMeshData
    {
        /// <summary>Crea la malla.</summary>
        public SphereMeshData(IReadOnlyList<Vector3d> vertices, IReadOnlyList<int> triangles)
        {
            Vertices = vertices;
            Triangles = triangles;
        }

        /// <summary>Vértices sobre la esfera de radio 1.</summary>
        public IReadOnlyList<Vector3d> Vertices { get; }

        /// <summary>Índices de triángulos, tres por triángulo; Cross(b - a, c - a) apunta hacia fuera (cara frontal en Unity).</summary>
        public IReadOnlyList<int> Triangles { get; }
    }

    /// <summary>
    /// Genera una icosfera determinista: el mismo nivel de subdivisión produce exactamente la misma malla
    /// en servidor y clientes. Base de los planetas esféricos low-poly (GDD §4, §22).
    /// </summary>
    public static class IcosphereBuilder
    {
        /// <summary>Nivel máximo admitido (más allá la malla es demasiado grande).</summary>
        public const int MaxSubdivisions = 7;

        /// <summary>Construye la icosfera.</summary>
        public static SphereMeshData Build(int subdivisions)
        {
            if (subdivisions < 0 || subdivisions > MaxSubdivisions)
            {
                throw new ArgumentOutOfRangeException(nameof(subdivisions), subdivisions, $"Debe estar entre 0 y {MaxSubdivisions}.");
            }

            var t = (1.0 + Math.Sqrt(5.0)) / 2.0;
            var vertices = new List<Vector3d>
            {
                new Vector3d(-1, t, 0), new Vector3d(1, t, 0), new Vector3d(-1, -t, 0), new Vector3d(1, -t, 0),
                new Vector3d(0, -1, t), new Vector3d(0, 1, t), new Vector3d(0, -1, -t), new Vector3d(0, 1, -t),
                new Vector3d(t, 0, -1), new Vector3d(t, 0, 1), new Vector3d(-t, 0, -1), new Vector3d(-t, 0, 1),
            };
            for (var i = 0; i < vertices.Count; i++)
            {
                vertices[i] = vertices[i].Normalized;
            }

            var triangles = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };

            for (var level = 0; level < subdivisions; level++)
            {
                var midpoints = new Dictionary<long, int>(triangles.Count / 2);
                var next = new List<int>(triangles.Count * 4);
                for (var i = 0; i < triangles.Count; i += 3)
                {
                    var a = triangles[i];
                    var b = triangles[i + 1];
                    var c = triangles[i + 2];
                    var ab = Midpoint(a, b, vertices, midpoints);
                    var bc = Midpoint(b, c, vertices, midpoints);
                    var ca = Midpoint(c, a, vertices, midpoints);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }

                triangles = next;
            }

            return new SphereMeshData(vertices, triangles);
        }

        private static int Midpoint(int a, int b, List<Vector3d> vertices, Dictionary<long, int> cache)
        {
            // Con a en los 32 bits altos, el hash de long (alto XOR bajo) choca muchísimo entre vértices vecinos y generar
            // el nivel 7 tarda segundos. Multiplicar por un primo los reparte.
            var key = Math.Min(a, b) * 1000003L + Math.Max(a, b);
            if (cache.TryGetValue(key, out var index))
            {
                return index;
            }

            index = vertices.Count;
            vertices.Add(((vertices[a] + vertices[b]) * 0.5).Normalized);
            cache[key] = index;
            return index;
        }
    }
}
