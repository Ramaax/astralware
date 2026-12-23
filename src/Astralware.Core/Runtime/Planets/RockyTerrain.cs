#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Mathematics;

namespace Astralware.Core.Planets
{
    /// <summary>
    /// Forma del terreno rocoso (tipo Marte, GDD §4). Son valores de aspecto, no de balance: el GDD no fija alturas.
    /// Todas las medidas en metros.
    /// </summary>
    public sealed class RockyTerrainSettings
    {
        /// <summary>Ancho típico de las llanuras y elevaciones grandes.</summary>
        public double PlainsWavelength { get; set; } = 260;

        /// <summary>Altura de las llanuras y elevaciones grandes.</summary>
        public double PlainsHeight { get; set; } = 22;

        /// <summary>Separación típica entre crestas.</summary>
        public double RidgeWavelength { get; set; } = 190;

        /// <summary>Altura de las crestas donde son más fuertes.</summary>
        public double RidgeHeight { get; set; } = 26;

        /// <summary>Ancho de las ondulaciones pequeñas.</summary>
        public double DetailWavelength { get; set; } = 26;

        /// <summary>Altura de las ondulaciones pequeñas.</summary>
        public double DetailHeight { get; set; } = 1.5;

        /// <summary>Cantidad de cráteres por kilómetro cuadrado.</summary>
        public double CratersPerSquareKilometer { get; set; } = 11;

        /// <summary>Radio del cráter más chico.</summary>
        public double MinCraterRadius { get; set; } = 14;

        /// <summary>Radio del cráter más grande.</summary>
        public double MaxCraterRadius { get; set; } = 60;

        /// <summary>Profundidad de un cráter respecto de su radio.</summary>
        public double CraterDepthRatio { get; set; } = 0.2;
    }

    /// <summary>
    /// Altura del terreno de un planeta rocoso en cada dirección desde el centro. Es una función de la semilla: no guarda
    /// ni descarga nada. Al ser una altura por dirección no puede haber cuevas (GDD §4).
    /// </summary>
    public sealed class RockyTerrain
    {
        private const double CraterRimWidth = 1.5;

        private readonly RockyTerrainSettings _settings;
        private readonly double _radius;
        private readonly GradientNoise _plains;
        private readonly GradientNoise _ridges;
        private readonly GradientNoise _ridgeMask;
        private readonly GradientNoise _detail;
        private readonly List<Crater> _craters = new List<Crater>();

        /// <summary>Crea el terreno.</summary>
        public RockyTerrain(ulong seed, double radius, RockyTerrainSettings settings)
        {
            if (radius <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "El radio debe ser positivo.");
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _radius = radius;
            _plains = new GradientNoise(DeterministicRandom.Combine(seed, 1));
            _ridges = new GradientNoise(DeterministicRandom.Combine(seed, 2));
            _ridgeMask = new GradientNoise(DeterministicRandom.Combine(seed, 3));
            _detail = new GradientNoise(DeterministicRandom.Combine(seed, 4));

            var random = new DeterministicRandom(DeterministicRandom.Combine(seed, 5));
            var squareKilometers = 4 * Math.PI * radius * radius / 1e6;
            var count = (int)Math.Round(squareKilometers * settings.CratersPerSquareKilometer);
            for (var i = 0; i < count; i++)
            {
                var direction = random.NextDirection();

                // Al cubo: muchos cráteres chicos y pocos grandes.
                var size = random.NextDouble();
                var craterRadius = settings.MinCraterRadius + (settings.MaxCraterRadius - settings.MinCraterRadius) * size * size * size;
                _craters.Add(new Crater(direction, craterRadius, CraterRimWidth * craterRadius / radius));
            }
        }

        /// <summary>Altura en metros sobre (o bajo) el radio del planeta, en una dirección unitaria.</summary>
        public double HeightAt(Vector3d direction)
        {
            var p = direction * _radius;
            var plains = _plains.Fractal(p / _settings.PlainsWavelength, 3) * _settings.PlainsHeight;

            // Las crestas aparecen solo en algunas regiones, para que queden llanuras donde aterrizar y construir.
            var mask = SmoothStep(-0.05, 0.4, _ridgeMask.Fractal(p / (_settings.RidgeWavelength * 2), 2));
            var ridge = 1 - Math.Abs(_ridges.Fractal(p / _settings.RidgeWavelength, 2)) * 2;
            var ridges = mask * Math.Max(0, ridge) * Math.Max(0, ridge) * _settings.RidgeHeight;

            var detail = _detail.Fractal(p / _settings.DetailWavelength, 2) * _settings.DetailHeight;
            return plains + ridges + detail + CraterOffset(direction);
        }

        private double CraterOffset(Vector3d direction)
        {
            var offset = 0.0;
            foreach (var crater in _craters)
            {
                // Distancia en línea recta: a esta escala es casi igual que el arco y evita trigonometría.
                var sqrDistance = (direction - crater.Direction).SqrMagnitude;
                if (sqrDistance >= crater.SqrReach)
                {
                    continue;
                }

                var t = Math.Sqrt(sqrDistance) * _radius / crater.Radius;
                var depth = crater.Radius * _settings.CraterDepthRatio;
                var rim = depth * 0.3;
                if (t < 1)
                {
                    // Cuenco: fondo plano y borde levantado.
                    offset += -depth + (depth + rim) * SmoothStep(0.15, 1, t);
                }
                else
                {
                    offset += rim * (1 - SmoothStep(1, CraterRimWidth, t));
                }
            }

            return offset;
        }

        private static double SmoothStep(double from, double to, double value)
        {
            var t = Math.Max(0, Math.Min(1, (value - from) / (to - from)));
            return t * t * (3 - 2 * t);
        }

        private readonly struct Crater
        {
            public Crater(Vector3d direction, double radius, double reach)
            {
                Direction = direction;
                Radius = radius;
                SqrReach = reach * reach;
            }

            public Vector3d Direction { get; }

            public double Radius { get; }

            /// <summary>Alcance del borde al cuadrado, sobre la esfera unitaria.</summary>
            public double SqrReach { get; }
        }
    }
}
