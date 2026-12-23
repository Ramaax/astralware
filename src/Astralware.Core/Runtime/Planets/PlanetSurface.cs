#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Mathematics;

namespace Astralware.Core.Planets
{
    /// <summary>
    /// Superficie de un planeta: una icosfera con los vértices movidos a la altura del terreno, en coordenadas locales del
    /// planeta (centro en el origen). Es la superficie real del juego: con ella se dibuja, se choca y se colocan cosas,
    /// así que lo que se ve y lo que se pisa coinciden.
    /// </summary>
    public sealed class PlanetSurface
    {
        private readonly Vector3d[] _baseVertices;
        private readonly int[] _baseTriangles;

        /// <summary>Crea la superficie. <paramref name="heightAt"/> da la altura sobre el radio en una dirección unitaria.</summary>
        public PlanetSurface(double radius, int subdivisions, Func<Vector3d, double> heightAt)
        {
            if (radius <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "El radio debe ser positivo.");
            }

            if (heightAt == null)
            {
                throw new ArgumentNullException(nameof(heightAt));
            }

            var sphere = IcosphereBuilder.Build(subdivisions);
            var vertices = new Vector3d[sphere.Vertices.Count];
            MinRadius = double.MaxValue;
            for (var i = 0; i < vertices.Length; i++)
            {
                var direction = sphere.Vertices[i];
                var distance = radius + heightAt(direction);
                vertices[i] = direction * distance;
                MinRadius = Math.Min(MinRadius, distance);
                MaxRadius = Math.Max(MaxRadius, distance);
            }

            var root = IcosphereBuilder.Build(0);
            _baseVertices = new Vector3d[root.Vertices.Count];
            _baseTriangles = new int[root.Triangles.Count];
            for (var i = 0; i < _baseVertices.Length; i++)
            {
                _baseVertices[i] = root.Vertices[i];
            }

            for (var i = 0; i < _baseTriangles.Length; i++)
            {
                _baseTriangles[i] = root.Triangles[i];
            }

            Radius = radius;
            Subdivisions = subdivisions;
            Vertices = vertices;
            Triangles = sphere.Triangles;
        }

        /// <summary>Radio de referencia en metros (altura cero).</summary>
        public double Radius { get; }

        /// <summary>Subdivisiones de la icosfera.</summary>
        public int Subdivisions { get; }

        /// <summary>Distancia al centro del vértice más bajo.</summary>
        public double MinRadius { get; }

        /// <summary>Distancia al centro del vértice más alto.</summary>
        public double MaxRadius { get; }

        /// <summary>Vértices, locales al planeta.</summary>
        public IReadOnlyList<Vector3d> Vertices { get; }

        /// <summary>
        /// Índices de a tres. Los triángulos que salen de una misma cara de una subdivisión anterior son consecutivos,
        /// así que un tramo de la lista es una región compacta del planeta.
        /// </summary>
        public IReadOnlyList<int> Triangles { get; }

        /// <summary>Cantidad de triángulos.</summary>
        public int TriangleCount => Triangles.Count / 3;

        /// <summary>Triángulo que está en una dirección desde el centro.</summary>
        public int TriangleAt(Vector3d direction)
        {
            var d = direction.Normalized;
            if (d == Vector3d.Zero || !d.IsFinite)
            {
                throw new ArgumentException("La dirección no puede ser nula.", nameof(direction));
            }

            // Primero la cara del icosaedro y después, en cada nivel, cuál de sus cuatro hijos (mismo orden que IcosphereBuilder).
            var best = 0;
            var bestInside = double.MinValue;
            for (var i = 0; i < _baseTriangles.Length / 3; i++)
            {
                var inside = Inside(d, _baseVertices[_baseTriangles[i * 3]], _baseVertices[_baseTriangles[i * 3 + 1]], _baseVertices[_baseTriangles[i * 3 + 2]]);
                if (inside > bestInside)
                {
                    bestInside = inside;
                    best = i;
                }
            }

            var index = best;
            var a = _baseVertices[_baseTriangles[best * 3]];
            var b = _baseVertices[_baseTriangles[best * 3 + 1]];
            var c = _baseVertices[_baseTriangles[best * 3 + 2]];
            for (var level = 0; level < Subdivisions; level++)
            {
                var ab = ((a + b) * 0.5).Normalized;
                var bc = ((b + c) * 0.5).Normalized;
                var ca = ((c + a) * 0.5).Normalized;
                index *= 4;
                if (Side(d, ab, ca) > 0)
                {
                    b = ab;
                    c = ca;
                }
                else if (Side(d, bc, ab) > 0)
                {
                    index += 1;
                    a = b;
                    b = bc;
                    c = ab;
                }
                else if (Side(d, ca, bc) > 0)
                {
                    index += 2;
                    a = c;
                    b = ca;
                    c = bc;
                }
                else
                {
                    index += 3;
                    a = ab;
                    b = bc;
                    c = ca;
                }
            }

            return index;
        }

        /// <summary>Punto de la superficie en una dirección desde el centro.</summary>
        public Vector3d PointAt(Vector3d direction)
        {
            var d = direction.Normalized;
            var triangle = TriangleAt(d);
            var normal = TriangleNormal(triangle);
            var distance = Vector3d.Dot(Vertices[Triangles[triangle * 3]], normal) / Vector3d.Dot(d, normal);
            return d * distance;
        }

        /// <summary>Normal del suelo (hacia fuera) en una dirección desde el centro.</summary>
        public Vector3d NormalAt(Vector3d direction) => TriangleNormal(TriangleAt(direction));

        /// <summary>Normal de un triángulo, hacia fuera.</summary>
        public Vector3d TriangleNormal(int triangle)
        {
            var a = Vertices[Triangles[triangle * 3]];
            var b = Vertices[Triangles[triangle * 3 + 1]];
            var c = Vertices[Triangles[triangle * 3 + 2]];
            return Vector3d.Cross(b - a, c - a).Normalized;
        }

        /// <summary>
        /// Coseno de la pendiente de un triángulo: 1 es llano, 0 es una pared vertical.
        /// </summary>
        public double SlopeCosine(int triangle)
        {
            var centroid = Vertices[Triangles[triangle * 3]] + Vertices[Triangles[triangle * 3 + 1]] + Vertices[Triangles[triangle * 3 + 2]];
            return Vector3d.Dot(TriangleNormal(triangle), centroid.Normalized);
        }

        // Positivo si d está del lado de dentro de la arista a→b.
        private static double Side(Vector3d d, Vector3d a, Vector3d b) => Vector3d.Dot(d, Vector3d.Cross(a, b));

        private static double Inside(Vector3d d, Vector3d a, Vector3d b, Vector3d c) =>
            Math.Min(Side(d, a, b), Math.Min(Side(d, b, c), Side(d, c, a)));
    }
}
