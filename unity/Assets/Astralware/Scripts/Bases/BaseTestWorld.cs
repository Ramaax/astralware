#nullable enable

using Astralware.Core.Mathematics;
using Astralware.Core.Planets;
using Astralware.Game.Planets;
using Astralware.Game.Prototype;
using Astralware.Game.Ships;
using UnityEngine;

namespace Astralware.Game.Bases
{
    /// <summary>Piezas de la escena de la etapa 5.</summary>
    public sealed class BaseTestScene
    {
        /// <summary>Crea el resultado.</summary>
        public BaseTestScene(RockyPlanetScene world, PlayerShip ship, SpaceBase home, SpaceBase other)
        {
            World = world;
            Ship = ship;
            Home = home;
            Other = other;
        }

        /// <summary>Planeta, jugador y cielo.</summary>
        public RockyPlanetScene World { get; }

        /// <summary>Nave del jugador.</summary>
        public PlayerShip Ship { get; }

        /// <summary>Base del jugador.</summary>
        public SpaceBase Home { get; }

        /// <summary>Base de otro jugador.</summary>
        public SpaceBase Other { get; }
    }

    /// <summary>
    /// Arma la escena de la etapa 5: la de la etapa 4 con dos bases T1 flotando sobre el planeta, la del jugador y una ajena. Las
    /// distancias son de prueba; el lugar real de las bases depende de los sistemas (GDD §3).
    /// </summary>
    public static class BaseTestWorld
    {
        /// <summary>Jugador local.</summary>
        public const int PlayerId = 1;

        /// <summary>Dueño de la otra base.</summary>
        public const int OtherId = 2;

        private const double Altitude = 700;

        /// <summary>Escena de un jugador, sin red.</summary>
        public static BaseTestScene Build(RockyPlanetWorldSettings settings, Material? rampMaterial, GameObject shipPrefab, GameObject basePrefab)
        {
            var ship = ShipTestWorld.Build(settings, rampMaterial, shipPrefab, out var world);
            var spawn = RockyPlanetWorld.FindSpawn(world.Planet.Data, out var ahead);
            var up = spawn.Normalized;
            var homePlace = spawn + up * Altitude;
            var right = Vector3d.Cross(up, ahead);

            // La ajena, a la vista de quien sale, un poco a la derecha y más arriba: a la misma altura la taparía el horizonte.
            var otherPlace = homePlace + ahead * 380 + right * 180 + up * 40;
            var home = Create(basePrefab, "Base propia", world, ship, homePlace, ahead, PlayerId, settings.WithPlayerControls);
            var other = Create(basePrefab, "Base ajena", world, ship, otherPlace, homePlace - otherPlace, OtherId, settings.WithPlayerControls);
            return new BaseTestScene(world, ship, home, other);
        }

        private static SpaceBase Create(GameObject prefab, string name, RockyPlanetScene world, PlayerShip ship, Vector3d place, Vector3d toward,
            int owner, bool withControls)
        {
            var up = place.Normalized;
            var go = Object.Instantiate(prefab);
            go.name = name;
            go.transform.SetPositionAndRotation(
                world.Planet.transform.position + place.ToUnity(),
                Quaternion.LookRotation(Vector3d.ProjectOnPlane(toward, up).Normalized.ToUnity(), up.ToUnity()));
            var spaceBase = go.AddComponent<SpaceBase>();
            spaceBase.Configure(world.Planet, world.Player, ship, owner, PlayerId);
            if (withControls)
            {
                go.AddComponent<SpaceBaseControls>().Configure(ship);
            }

            return spaceBase;
        }
    }
}
