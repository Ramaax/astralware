#nullable enable

using System;
using Astralware.Core.Mathematics;
using Astralware.Core.Movement;
using Astralware.Core.Planets;
using Astralware.Game.Planets;
using Astralware.Game.Prototype;
using Astralware.Game.Survival;
using UnityEngine;

namespace Astralware.Game.Ships
{
    /// <summary>
    /// Arma la escena de la etapa 4: la de la etapa 3 con la nave básica posada cerca del jugador. Es solo para la prueba: en el
    /// juego la nave sale de la base (etapa 5).
    /// </summary>
    public static class ShipTestWorld
    {
        private const double ParkingDistance = 20;

        /// <summary>Escena de un jugador, sin red.</summary>
        public static PlayerShip Build(RockyPlanetWorldSettings settings, Material? rampMaterial, GameObject shipPrefab, out RockyPlanetScene world)
        {
            world = SurvivalTestWorld.Build(settings, rampMaterial);
            var spot = FindParking(world.Planet.Data, out var forward);
            var ship = UnityEngine.Object.Instantiate(shipPrefab);
            ship.name = "Nave básica";
            ship.transform.SetPositionAndRotation(
                world.Planet.transform.position + spot.ToUnity(),
                Quaternion.LookRotation(forward.ToUnity(), spot.Normalized.ToUnity()));
            var controller = ship.AddComponent<PlayerShip>();
            controller.Configure(world.Planet, world.Player);
            if (settings.WithPlayerControls)
            {
                ship.AddComponent<ShipControls>();
            }

            return controller;
        }

        /// <summary>El lugar más parejo alrededor del punto de aparición, lejos del yacimiento y de la rampa.</summary>
        public static Vector3d FindParking(RockyPlanet planet, out Vector3d forward)
        {
            var spawn = RockyPlanetWorld.FindSpawn(planet, out var toDeposit);
            var right = Vector3d.Cross(spawn.Normalized, toDeposit);
            var best = Vector3d.Zero;
            var bestUnevenness = double.MaxValue;

            // Del lado izquierdo, de algo adelante a algo atrás: el yacimiento queda al frente y la rampa a la derecha.
            for (var degrees = 60; degrees <= 130; degrees += 10)
            {
                var angle = degrees * Math.PI / 180;
                var spot = planet.Surface.PointAt(spawn + (toDeposit * Math.Cos(angle) - right * Math.Sin(angle)) * ParkingDistance);
                var unevenness = Unevenness(planet.Surface, spot);
                if (unevenness < bestUnevenness)
                {
                    bestUnevenness = unevenness;
                    best = spot;
                }
            }

            // De costado respecto del jugador, para que al empezar se vea entera.
            var toSpawn = Vector3d.ProjectOnPlane(spawn - best, best.Normalized).Normalized;
            var side = Vector3d.Cross(best.Normalized, toSpawn);

            // La proa, hacia el lado contrario de la rampa, que sale desde la derecha del jugador hacia atrás.
            if (Vector3d.Dot(side, toDeposit - right) < 0)
            {
                side = -side;
            }

            forward = (side + toSpawn * 0.3).Normalized;
            return best;
        }

        private static double Unevenness(PlanetSurface surface, Vector3d spot)
        {
            const double reach = 5;
            var up = spot.Normalized;
            var x = PlanetaryMotor.AnyTangent(up);
            var y = Vector3d.Cross(x, up);
            var lowest = double.MaxValue;
            var highest = double.MinValue;
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Math.PI / 4;
                var height = surface.PointAt(spot + (x * Math.Cos(angle) + y * Math.Sin(angle)) * reach).Magnitude;
                lowest = Math.Min(lowest, height);
                highest = Math.Max(highest, height);
            }

            return highest - lowest;
        }
    }
}
