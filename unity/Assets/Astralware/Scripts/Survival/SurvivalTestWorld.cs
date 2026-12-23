#nullable enable

using Astralware.Core.Mathematics;
using Astralware.Game.Planets;
using Astralware.Game.Prototype;
using UnityEngine;

namespace Astralware.Game.Survival
{
    /// <summary>
    /// Arma la escena de la etapa 3: el planeta rocoso con reglas de supervivencia y una rampa para probar caídas, porque el
    /// terreno no tiene acantilados.
    /// </summary>
    public static class SurvivalTestWorld
    {
        /// <summary>Altura de la punta de la rampa sobre el suelo de su base, en metros.</summary>
        public const float RampHeight = 30f;

        private const float RampAngle = 35f;
        private const float RampWidth = 4f;
        private const float RampThickness = 1f;
        private const double RampDistance = 12;

        /// <summary>Escena de un jugador, sin red.</summary>
        public static RockyPlanetScene Build(RockyPlanetWorldSettings settings, Material? rampMaterial)
        {
            // Antes que el planeta: el personaje busca las reglas al arrancar.
            CreateRules();
            var world = RockyPlanetWorld.Build(settings);
            CreateRamp(world.Planet, rampMaterial);
            if (settings.WithPlayerControls)
            {
                world.Player.gameObject.AddComponent<SurvivalHud>();
            }

            return world;
        }

        /// <summary>Reglas de la escena.</summary>
        public static SurvivalWorld CreateRules() => new GameObject("Reglas de supervivencia (valores de prueba)").AddComponent<SurvivalWorld>();

        /// <summary>Rampa a la derecha del lugar de aparición. Se puede subir caminando y tirarse desde cualquier altura.</summary>
        public static Transform CreateRamp(RockyPlanetBody planet, Material? material)
        {
            var spawn = RockyPlanetWorld.FindSpawn(planet.Data, out var toDeposit);
            var right = Vector3d.Cross(spawn.Normalized, toDeposit);
            var foot = planet.Data.Surface.PointAt(spawn + right * RampDistance);
            var up = foot.Normalized.ToUnity();

            // Sube alejándose del yacimiento, así no lo tapa.
            var ahead = Vector3.ProjectOnPlane(-toDeposit.ToUnity(), up).normalized;
            var length = RampHeight / Mathf.Sin(RampAngle * Mathf.Deg2Rad);
            var rotation = Quaternion.LookRotation(ahead, up) * Quaternion.Euler(-RampAngle, 0f, 0f);

            // El borde de abajo queda enterrado para que no haya escalón.
            const float buried = 3f;
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "Rampa de prueba";
            ramp.transform.SetParent(planet.transform, false);
            ramp.transform.localScale = new Vector3(RampWidth, RampThickness, length + buried);
            ramp.transform.localRotation = rotation;
            ramp.transform.localPosition = foot.ToUnity() + rotation * new Vector3(0f, -RampThickness * 0.5f, (length - buried) * 0.5f);
            if (material != null)
            {
                ramp.GetComponent<MeshRenderer>().sharedMaterial = material;
            }

            return ramp.transform;
        }
    }
}
