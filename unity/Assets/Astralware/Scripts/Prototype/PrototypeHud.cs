#nullable enable

using UnityEngine;

namespace Astralware.Game.Prototype
{
    /// <summary>Panel de depuración de la prueba técnica: posiciones, recentrados y FPS.</summary>
    public sealed class PrototypeHud : MonoBehaviour
    {
        [SerializeField] private FloatingOriginManager? origin;
        [SerializeField] private PlanetaryCharacter? character;

        private float _smoothedDelta = 1f / 60f;

        /// <summary>Configura referencias.</summary>
        public void Configure(FloatingOriginManager originManager, PlanetaryCharacter player)
        {
            origin = originManager;
            character = player;
        }

        private void Update()
        {
            _smoothedDelta = Mathf.Lerp(_smoothedDelta, Time.unscaledDeltaTime, 0.05f);
        }

        private void OnGUI()
        {
            if (origin == null || character == null)
            {
                return;
            }

            var world = origin.WorldPositionOf(character.transform);
            var local = character.transform.position;
            var altitude = character.Planet != null ? character.Planet.AltitudeAt(local) : 0f;

            GUILayout.BeginArea(new Rect(10, 10, 460, 200), GUI.skin.box);
            GUILayout.Label("Astralware · prueba técnica 1a (sin red)");
            GUILayout.Label($"Mundo (double): {world}");
            GUILayout.Label($"Distancia al origen del sistema: {world.Magnitude / 1000.0:F1} km");
            GUILayout.Label($"Local (float): {local.x:F3}, {local.y:F3}, {local.z:F3}");
            GUILayout.Label($"Recentrados: {origin.Origin.RebaseCount}   Altura: {altitude:F2} m");
            GUILayout.Label($"Suelo: {(character.IsGrounded ? "sí" : "no")}   Agachado: {(character.IsCrouching ? "sí" : "no")}   FPS: {1f / _smoothedDelta:F0}");
            GUILayout.Label("WASD · ratón · Shift correr · Ctrl/C agacharse · Espacio saltar · Esc cursor");
            GUILayout.EndArea();
        }
    }
}
