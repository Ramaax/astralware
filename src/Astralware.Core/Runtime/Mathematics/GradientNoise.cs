#nullable enable

using System;

namespace Astralware.Core.Mathematics
{
    /// <summary>
    /// Ruido de gradiente en 3D con semilla, entre -1 y 1 aproximadamente. Solo usa sumas, productos y redondeo hacia abajo,
    /// que dan exactamente el mismo resultado en Mono, IL2CPP y .NET sobre x64.
    /// </summary>
    public sealed class GradientNoise
    {
        private readonly ulong _seed;

        /// <summary>Crea el ruido.</summary>
        public GradientNoise(ulong seed)
        {
            _seed = DeterministicRandom.Combine(seed, 0);
        }

        /// <summary>Valor en un punto. Una celda mide 1.</summary>
        public double Sample(Vector3d p)
        {
            var fx = Math.Floor(p.X);
            var fy = Math.Floor(p.Y);
            var fz = Math.Floor(p.Z);
            var ix = (long)fx;
            var iy = (long)fy;
            var iz = (long)fz;
            var x = p.X - fx;
            var y = p.Y - fy;
            var z = p.Z - fz;
            var u = Fade(x);
            var v = Fade(y);
            var w = Fade(z);

            var bottom = Lerp(
                Lerp(Corner(ix, iy, iz, x, y, z), Corner(ix + 1, iy, iz, x - 1, y, z), u),
                Lerp(Corner(ix, iy + 1, iz, x, y - 1, z), Corner(ix + 1, iy + 1, iz, x - 1, y - 1, z), u),
                v);
            var top = Lerp(
                Lerp(Corner(ix, iy, iz + 1, x, y, z - 1), Corner(ix + 1, iy, iz + 1, x - 1, y, z - 1), u),
                Lerp(Corner(ix, iy + 1, iz + 1, x, y - 1, z - 1), Corner(ix + 1, iy + 1, iz + 1, x - 1, y - 1, z - 1), u),
                v);
            return Lerp(bottom, top, w);
        }

        /// <summary>Suma de octavas: cada una con el doble de frecuencia y la mitad de amplitud. Normalizada a -1..1.</summary>
        public double Fractal(Vector3d p, int octaves)
        {
            var sum = 0.0;
            var amplitude = 1.0;
            var total = 0.0;
            for (var i = 0; i < octaves; i++)
            {
                sum += Sample(p) * amplitude;
                total += amplitude;
                amplitude *= 0.5;

                // El desplazamiento evita que las celdas de todas las octavas coincidan en el origen.
                p = p * 2.0 + new Vector3d(17.31, 5.77, 11.13);
            }

            return total > 0 ? sum / total : 0;
        }

        private double Corner(long ix, long iy, long iz, double x, double y, double z)
        {
            ulong h;
            unchecked
            {
                h = DeterministicRandom.Mix(_seed
                    ^ ((ulong)ix * 0x9E3779B97F4A7C15UL)
                    ^ ((ulong)iy * 0xC2B2AE3D27D4EB4FUL)
                    ^ ((ulong)iz * 0x165667B19E3779F9UL));
            }

            // Doce gradientes hacia el centro de las aristas de un cubo (Perlin mejorado).
            switch ((h >> 32) % 12)
            {
                case 0: return x + y;
                case 1: return -x + y;
                case 2: return x - y;
                case 3: return -x - y;
                case 4: return x + z;
                case 5: return -x + z;
                case 6: return x - z;
                case 7: return -x - z;
                case 8: return y + z;
                case 9: return -y + z;
                case 10: return y - z;
                default: return -y - z;
            }
        }

        private static double Fade(double t) => t * t * t * (t * (t * 6 - 15) + 10);

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}
