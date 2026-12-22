#nullable enable

using Astralware.Core.Mathematics;
using UnityEngine;

namespace Astralware.Game.Prototype
{
    /// <summary>Configuración de la escena de prueba 1a. Todos los valores son de prueba.</summary>
    public sealed class SphereTestSettings
    {
        /// <summary>Radio del planeta en metros.</summary>
        public float PlanetRadius { get; set; } = 500f;

        /// <summary>Gravedad en m/s².</summary>
        public float Gravity { get; set; } = 9.81f;

        /// <summary>Subdivisiones de la icosfera del planeta.</summary>
        public int PlanetSubdivisions { get; set; } = 6;

        /// <summary>Posición de mundo del centro del planeta (lejos del origen para probar precisión).</summary>
        public Vector3d PlanetWorldCenter { get; set; } = new Vector3d(1e7, 0, 0);

        /// <summary>Umbral de recentrado del origen flotante.</summary>
        public float RebaseThreshold { get; set; } = 1000f;

        /// <summary>Marcadores de referencia en la superficie.</summary>
        public int MarkerCount { get; set; } = 150;

        /// <summary>Semilla de los marcadores.</summary>
        public int Seed { get; set; } = 1;

        /// <summary>Si se añade la lectura de teclado y ratón.</summary>
        public bool WithPlayerInput { get; set; } = true;

        /// <summary>Si se añaden cámara, luz y HUD.</summary>
        public bool WithPresentation { get; set; } = true;
    }

    /// <summary>Objetos creados por <see cref="SphereTestWorld.Build"/>.</summary>
    public sealed class SphereTestScene
    {
        /// <summary>Crea el resultado.</summary>
        public SphereTestScene(FloatingOriginManager origin, PlanetBody planet, PlanetaryCharacter player)
        {
            Origin = origin;
            Planet = planet;
            Player = player;
        }

        /// <summary>Gestor del origen flotante.</summary>
        public FloatingOriginManager Origin { get; }

        /// <summary>Planeta.</summary>
        public PlanetBody Planet { get; }

        /// <summary>Jugador.</summary>
        public PlanetaryCharacter Player { get; }
    }

    /// <summary>
    /// Construye en la escena activa el mundo de la prueba 1a. La usan el constructor de escena del editor y los tests.
    /// </summary>
    public static class SphereTestWorld
    {
        /// <summary>Crea planeta, marcadores, jugador y origen flotante.</summary>
        public static SphereTestScene Build(SphereTestSettings settings)
        {
            // El origen local arranca justo sobre la superficie, en la cara +Y del planeta.
            var spawnWorld = settings.PlanetWorldCenter + new Vector3d(0, settings.PlanetRadius + 1.0, 0);
            var originGo = new GameObject("FloatingOrigin");
            var origin = originGo.AddComponent<FloatingOriginManager>();

            var planet = CreatePlanet(settings);
            var planetGo = planet.gameObject;

            var playerGo = new GameObject("Jugador");
            playerGo.AddComponent<CapsuleCollider>();
            var pivot = new GameObject("Cámara").transform;
            pivot.SetParent(playerGo.transform, false);
            pivot.localPosition = new Vector3(0f, 1.65f, 0f);
            var character = playerGo.AddComponent<PlanetaryCharacter>();
            character.Configure(planet, pivot);

            origin.Configure(playerGo.transform, spawnWorld, settings.RebaseThreshold);
            planetGo.transform.position = origin.ToLocal(settings.PlanetWorldCenter);
            playerGo.transform.position = Vector3.zero;

            CreateMarkers(planetGo.transform, settings);

            if (settings.WithPlayerInput)
            {
                playerGo.AddComponent<PlayerInputReader>();
            }

            if (settings.WithPresentation)
            {
                var camera = pivot.gameObject.AddComponent<Camera>();
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 20000f;
                pivot.gameObject.AddComponent<AudioListener>();
                var hud = originGo.AddComponent<PrototypeHud>();
                hud.Configure(origin, character);

                var lightGo = new GameObject("Sol");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            return new SphereTestScene(origin, planet, character);
        }

        /// <summary>Crea el planeta de prueba (icosfera con colisionador) en el origen de la escena.</summary>
        public static PlanetBody CreatePlanet(SphereTestSettings settings)
        {
            var planetGo = new GameObject("Planeta de prueba");
            planetGo.AddComponent<MeshFilter>();
            planetGo.AddComponent<MeshRenderer>().sharedMaterial = DefaultMaterial();
            planetGo.AddComponent<MeshCollider>();
            var planet = planetGo.AddComponent<PlanetBody>();
            planet.Configure(settings.PlanetRadius, settings.Gravity, settings.PlanetSubdivisions);
            return planet;
        }

        /// <summary>Material por defecto del pipeline activo.</summary>
        public static Material DefaultMaterial()
        {
            // Material por defecto del pipeline activo, tomado de una primitiva temporal.
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var material = temp.GetComponent<MeshRenderer>().sharedMaterial;
            Object.DestroyImmediate(temp);
            return material;
        }

        /// <summary>Crea marcadores de referencia (cubos) repartidos por la superficie del planeta.</summary>
        public static void CreateMarkers(Transform planet, SphereTestSettings settings)
        {
            var random = new System.Random(settings.Seed);
            var parent = new GameObject("Marcadores").transform;
            parent.SetParent(planet, false);
            for (var i = 0; i < settings.MarkerCount; i++)
            {
                var dir = new Vector3(
                    (float)(random.NextDouble() * 2 - 1),
                    (float)(random.NextDouble() * 2 - 1),
                    (float)(random.NextDouble() * 2 - 1)).normalized;
                if (dir == Vector3.zero)
                {
                    continue;
                }

                var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = $"Marcador {i}";
                var height = 1f + (float)random.NextDouble() * 6f;
                marker.transform.localScale = new Vector3(1f, height, 1f);
                marker.transform.position = planet.position + dir * (settings.PlanetRadius + height * 0.5f);
                marker.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
                marker.transform.SetParent(parent, true);
            }
        }
    }
}
