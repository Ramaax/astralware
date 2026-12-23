#nullable enable

using System;

namespace Astralware.Core.Mathematics
{
    /// <summary>
    /// Generador pseudoaleatorio con semilla (SplitMix64). A diferencia de <see cref="Random"/>, la secuencia no depende
    /// de la versión de .NET ni de Mono, así que servidor y clientes obtienen siempre lo mismo.
    /// </summary>
    public sealed class DeterministicRandom
    {
        private ulong _state;

        /// <summary>Crea el generador.</summary>
        public DeterministicRandom(ulong seed)
        {
            _state = seed;
        }

        /// <summary>Combina una semilla con un número de secuencia para obtener otra semilla independiente.</summary>
        public static ulong Combine(ulong seed, ulong stream) => Mix(seed ^ Mix(stream + 0x9E3779B97F4A7C15UL));

        /// <summary>Siguiente entero de 64 bits.</summary>
        public ulong NextUInt64()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
            }

            return Mix(_state);
        }

        /// <summary>Número en [0, 1).</summary>
        public double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

        /// <summary>Número en [min, max).</summary>
        public double Range(double min, double max) => min + (max - min) * NextDouble();

        /// <summary>Entero en [0, maxExclusive).</summary>
        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Debe ser positivo.");
            }

            return (int)(NextDouble() * maxExclusive);
        }

        /// <summary>Dirección uniforme sobre la esfera unitaria. Solo usa operaciones exactas de IEEE 754 (sin seno ni coseno).</summary>
        public Vector3d NextDirection()
        {
            while (true)
            {
                var v = new Vector3d(Range(-1, 1), Range(-1, 1), Range(-1, 1));
                var sqr = v.SqrMagnitude;
                if (sqr > 1e-4 && sqr <= 1)
                {
                    return v.Normalized;
                }
            }
        }

        /// <summary>Mezcla de 64 bits de SplitMix64.</summary>
        internal static ulong Mix(ulong z)
        {
            unchecked
            {
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
