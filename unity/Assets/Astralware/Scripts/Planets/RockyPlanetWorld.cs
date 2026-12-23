#nullable enable

using System;
using Astralware.Core.Mathematics;
using Astralware.Core.Movement;
using Astralware.Core.Planets;
using Astralware.Game.Prototype;
using UnityEngine;

namespace Astralware.Game.Planets
{
    /// <summary>Configuración de la escena del planeta rocoso.</summary>
    public sealed class RockyPlanetWorldSettings
    {
        /// <summary>Semilla del planeta.</summary>
        public int Seed { get; set; } = 1;

        /// <summary>Material con la paleta del planeta.</summary>
        public Material? PlanetMaterial { get; set; }

        /// <summary>Material sin iluminación para el sol y las estrellas.</summary>
        public Material? SkyMaterial { get; set; }

        /// <summary>Posición de mundo del centro del planeta.</summary>
        public Vector3d PlanetWorldCenter { get; set; } = new Vector3d(1e7, 0, 0);

        /// <summary>Si se añaden cámara, panel y lectura de teclado y ratón.</summary>
        public bool WithPlayerControls { get; set; } = true;
    }

    /// <summary>Objetos creados por <see cref="RockyPlanetWorld.Build"/>.</summary>
    public sealed class RockyPlanetScene
    {
        /// <summary>Crea el resultado.</summary>
        public RockyPlanetScene(RockyPlanetBody planet, PlanetaryCharacter player, PlanetSky sky)
        {
            Planet = planet;
            Player = player;
            Sky = sky;
        }

        /// <summary>Planeta.</summary>
        public RockyPlanetBody Planet { get; }

        /// <summary>Jugador.</summary>
        public PlanetaryCharacter Player { get; }

        /// <summary>Cielo.</summary>
        public PlanetSky Sky { get; }
    }

    /// <summary>Arma la escena del planeta rocoso. La usan el constructor de escenas del editor y los tests.</summary>
    public static class RockyPlanetWorld
    {
        private const double SpawnDistance = 25;

        /// <summary>Escena de un jugador, sin red.</summary>
        public static RockyPlanetScene Build(RockyPlanetWorldSettings settings)
        {
            var planet = CreatePlanet(settings.Seed, settings.PlanetMaterial);
            var spawn = FindSpawn(planet.Data, out var forward);
            var origin = new GameObject("FloatingOrigin").AddComponent<FloatingOriginManager>();

            var playerGo = new GameObject("Jugador");
            playerGo.AddComponent<CapsuleCollider>();
            var pivot = new GameObject("Cámara").transform;
            pivot.SetParent(playerGo.transform, false);
            pivot.localPosition = new Vector3(0f, 1.65f, 0f);
            var player = playerGo.AddComponent<PlanetaryCharacter>();
            player.Configure(planet, pivot);

            var spawnWorld = settings.PlanetWorldCenter + spawn + spawn.Normalized * 0.05;
            origin.Configure(playerGo.transform, spawnWorld, 1000f);
            planet.transform.position = origin.ToLocal(settings.PlanetWorldCenter);
            playerGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.LookRotation(forward.ToUnity(), spawn.Normalized.ToUnity()));

            var sky = CreateSky(planet, settings.SkyMaterial);
            var clock = sky.gameObject.AddComponent<PrototypeClock>();
            if (settings.WithPlayerControls)
            {
                playerGo.AddComponent<PlayerInputReader>();
                var camera = pivot.gameObject.AddComponent<Camera>();
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 20000f;
                pivot.gameObject.AddComponent<AudioListener>();
                origin.gameObject.AddComponent<RockyPlanetHud>().Configure(planet, player, sky, clock);
            }

            planet.gameObject.SetActive(true);
            return new RockyPlanetScene(planet, player, sky);
        }

        /// <summary>
        /// Crea el planeta en el origen de la escena, desactivado: las mallas se arman al activarlo en juego.
        /// </summary>
        public static RockyPlanetBody CreatePlanet(int seed, Material? material)
        {
            var go = new GameObject("Planeta rocoso");
            go.SetActive(false);
            var planet = go.AddComponent<RockyPlanetBody>();
            planet.Configure(seed, material);
            return planet;
        }

        /// <summary>Crea el sol y el cielo.</summary>
        public static PlanetSky CreateSky(Planet planet, Material? skyMaterial)
        {
            var light = new GameObject("Sol").AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.94f, 0.84f);
            light.shadows = LightShadows.Soft;
            var sky = new GameObject("Cielo").AddComponent<PlanetSky>();
            sky.Configure(planet, light, skyMaterial);
            return sky;
        }

        /// <summary>
        /// Lugar de aparición de la prueba: a 25 m de un yacimiento, mirándolo, donde es de mañana al empezar el ciclo.
        /// </summary>
        public static Vector3d FindSpawn(RockyPlanet planet, out Vector3d forward)
        {
            // El sol arranca en +X y va hacia +Y: a 45° entre los dos falta un octavo de día para el mediodía.
            var morning = new Vector3d(1, 1, 0).Normalized;
            ResourceDeposit? target = null;
            foreach (var deposit in planet.Deposits)
            {
                if (target == null || Vector3d.Dot(deposit.Position.Normalized, morning) > Vector3d.Dot(target.Position.Normalized, morning))
                {
                    target = deposit;
                }
            }

            if (target == null)
            {
                throw new InvalidOperationException("El planeta no tiene yacimientos.");
            }

            // El lado más parejo con el yacimiento, para que no lo tape una loma.
            var up = target.Position.Normalized;
            var right = PlanetaryMotor.AnyTangent(up);
            var ahead = Vector3d.Cross(right, up);
            var best = Vector3d.Zero;
            var bestDifference = double.MaxValue;
            for (var i = 0; i < 16; i++)
            {
                var angle = i * Math.PI / 8;
                var side = right * Math.Cos(angle) + ahead * Math.Sin(angle);
                var spot = planet.Surface.PointAt(target.Position + side * SpawnDistance);
                var middle = planet.Surface.PointAt(target.Position + side * (SpawnDistance / 2));
                var difference = Math.Abs(spot.Magnitude - target.Position.Magnitude) + Math.Abs(middle.Magnitude - target.Position.Magnitude);
                if (difference < bestDifference)
                {
                    bestDifference = difference;
                    best = spot;
                }
            }

            forward = Vector3d.ProjectOnPlane(target.Position - best, best.Normalized).Normalized;
            return best;
        }
    }
}
