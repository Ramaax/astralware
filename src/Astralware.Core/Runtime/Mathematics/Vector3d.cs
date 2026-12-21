#nullable enable

using System;

namespace Astralware.Core.Mathematics
{
    /// <summary>
    /// Vector de doble precisión para posiciones a escala de sistema estelar.
    /// Unity trabaja en float (32 bits); las posiciones de referencia se guardan aquí.
    /// </summary>
    public readonly struct Vector3d : IEquatable<Vector3d>
    {
        /// <summary>Componente X en metros.</summary>
        public double X { get; }

        /// <summary>Componente Y en metros.</summary>
        public double Y { get; }

        /// <summary>Componente Z en metros.</summary>
        public double Z { get; }

        /// <summary>Crea el vector.</summary>
        public Vector3d(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>Vector nulo.</summary>
        public static Vector3d Zero => new Vector3d(0, 0, 0);

        /// <summary>Longitud.</summary>
        public double Magnitude => Math.Sqrt(SqrMagnitude);

        /// <summary>Longitud al cuadrado.</summary>
        public double SqrMagnitude => X * X + Y * Y + Z * Z;

        /// <summary>Vector unitario en la misma dirección; nulo si la longitud es cero.</summary>
        public Vector3d Normalized
        {
            get
            {
                var m = Magnitude;
                return m > 0 ? this / m : Zero;
            }
        }

        /// <summary>Producto escalar.</summary>
        public static double Dot(Vector3d a, Vector3d b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        /// <summary>Distancia entre dos puntos.</summary>
        public static double Distance(Vector3d a, Vector3d b) => (a - b).Magnitude;

        /// <summary>Producto vectorial.</summary>
        public static Vector3d Cross(Vector3d a, Vector3d b) => new Vector3d(
            a.Y * b.Z - a.Z * b.Y,
            a.Z * b.X - a.X * b.Z,
            a.X * b.Y - a.Y * b.X);

        /// <summary>Proyección de <paramref name="v"/> sobre el plano de normal unitaria <paramref name="normal"/>.</summary>
        public static Vector3d ProjectOnPlane(Vector3d v, Vector3d normal) => v - normal * Dot(v, normal);

        /// <summary>Si las tres componentes son números finitos.</summary>
        public bool IsFinite => !double.IsNaN(X) && !double.IsInfinity(X)
            && !double.IsNaN(Y) && !double.IsInfinity(Y)
            && !double.IsNaN(Z) && !double.IsInfinity(Z);

        /// <summary>Suma.</summary>
        public static Vector3d operator +(Vector3d a, Vector3d b) => new Vector3d(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        /// <summary>Resta.</summary>
        public static Vector3d operator -(Vector3d a, Vector3d b) => new Vector3d(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        /// <summary>Negación.</summary>
        public static Vector3d operator -(Vector3d a) => new Vector3d(-a.X, -a.Y, -a.Z);

        /// <summary>Producto por escalar.</summary>
        public static Vector3d operator *(Vector3d a, double s) => new Vector3d(a.X * s, a.Y * s, a.Z * s);

        /// <summary>Producto por escalar.</summary>
        public static Vector3d operator *(double s, Vector3d a) => a * s;

        /// <summary>División por escalar.</summary>
        public static Vector3d operator /(Vector3d a, double s) => new Vector3d(a.X / s, a.Y / s, a.Z / s);

        /// <summary>Igualdad exacta.</summary>
        public static bool operator ==(Vector3d a, Vector3d b) => a.Equals(b);

        /// <summary>Desigualdad exacta.</summary>
        public static bool operator !=(Vector3d a, Vector3d b) => !a.Equals(b);

        /// <inheritdoc />
        public bool Equals(Vector3d other) => X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);

        /// <inheritdoc />
        public override bool Equals(object? obj) => obj is Vector3d other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);

        /// <inheritdoc />
        public override string ToString() => $"({X:F3}, {Y:F3}, {Z:F3})";
    }
}
