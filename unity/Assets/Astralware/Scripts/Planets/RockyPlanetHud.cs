#nullable enable

using Astralware.Core.Planets;
using Astralware.Game.Prototype;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Astralware.Game.Planets
{
    /// <summary>Panel de depuración de la escena del planeta rocoso y tecla para acelerar el día.</summary>
    public sealed class RockyPlanetHud : MonoBehaviour
    {
        private const float FastForward = 30f;

        [SerializeField] private RockyPlanetBody? planet;
        [SerializeField] private PlanetaryCharacter? character;
        [SerializeField] private PlanetSky? sky;
        [SerializeField] private PrototypeClock? clock;

        private float _smoothedDelta = 1f / 60f;

        /// <summary>Configura las referencias.</summary>
        public void Configure(RockyPlanetBody targetPlanet, PlanetaryCharacter player, PlanetSky planetSky, PrototypeClock prototypeClock)
        {
            planet = targetPlanet;
            character = player;
            sky = planetSky;
            clock = prototypeClock;
        }

        private void Update()
        {
            _smoothedDelta = Mathf.Lerp(_smoothedDelta, Time.unscaledDeltaTime, 0.05f);
            if (clock != null && Keyboard.current != null)
            {
                clock.Speed = Keyboard.current.tKey.isPressed ? FastForward : 1f;
            }
        }

        private void OnGUI()
        {
            if (planet == null || character == null || sky == null || clock == null)
            {
                return;
            }

            var position = character.transform.position;
            var nearest = Nearest(planet, position, out var distance);
            var sunHeight = sky.SunHeightAt(position);

            GUILayout.BeginArea(new Rect(10, 10, 460, 170), GUI.skin.box);
<<<<<<< HEAD
            GUILayout.Label("Astralware · planeta rocoso (sin red)");
=======
            GUILayout.Label("Astralware · etapa 2: planeta rocoso (sin red)");
>>>>>>> origin/main
            GUILayout.Label($"Semilla: {planet.Seed}   Huella: {planet.Data.Fingerprint:X16}");
            GUILayout.Label($"{(sunHeight > 0f ? "Día" : "Noche")}   Ciclo: {sky.Cycle.PhaseAt(clock.UtcNow) * 100:F0} %   FPS: {1f / _smoothedDelta:F0}");
            if (nearest != null)
            {
                GUILayout.Label($"Yacimiento más cercano: {nearest.Material} (T{nearest.Tier}) a {distance:F0} m");
            }

            GUILayout.Label("WASD · ratón · Shift correr · Ctrl/C agacharse · Espacio saltar · Esc cursor");
            GUILayout.Label("Mantener T: acelerar el día");
            GUILayout.EndArea();
        }

        private static ResourceDeposit? Nearest(RockyPlanetBody planet, Vector3 position, out float distance)
        {
            ResourceDeposit? nearest = null;
            distance = float.MaxValue;
            foreach (var deposit in planet.Data.Deposits)
            {
                var d = Vector3.Distance(position, planet.transform.position + deposit.Position.ToUnity());
                if (d < distance)
                {
                    distance = d;
                    nearest = deposit;
                }
            }

            return nearest;
        }
    }
}
