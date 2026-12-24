#nullable enable

using Astralware.Game.Ships;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Astralware.Game.Bases
{
    /// <summary>Teclas y avisos provisionales de una base: F puerta, R pedir la nave.</summary>
    [RequireComponent(typeof(SpaceBase))]
    public sealed class SpaceBaseControls : MonoBehaviour
    {
        [SerializeField] private PlayerShip? ship;

        private SpaceBase? _base;

        /// <summary>Configura las referencias (constructor de escena).</summary>
        public void Configure(PlayerShip playerShip) => ship = playerShip;

        private void Awake() => _base = GetComponent<SpaceBase>();

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || _base == null)
            {
                return;
            }

            if (keyboard.fKey.wasPressedThisFrame && DoorPrompt)
            {
                _base.ToggleDoor();
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                _base.RequestShip();
            }
        }

        // Al lado de la nave, F es para subir.
        private bool DoorPrompt => _base!.CanUseDoor && ship != null && !ship.CanBoard;

        private void OnGUI()
        {
            if (_base == null)
            {
                return;
            }

            var centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            if (DoorPrompt)
            {
                Line(60f, _base.DoorOpen ? "F: cerrar la puerta" : "F: abrir la puerta", centered);
            }

            if (_base.CanRequestShip)
            {
                Line(84f, "R: traer la nave", centered);
            }

            if (_base.Message.Length > 0)
            {
                Line(-140f, _base.Message, new GUIStyle(centered) { fontSize = 20 });
            }
        }

        private static void Line(float offset, string text, GUIStyle style) =>
            GUI.Label(new Rect(Screen.width * 0.5f - 350f, Screen.height * 0.5f + offset, 700f, 30f), text, style);
    }
}
