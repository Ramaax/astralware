#nullable enable

using UnityEngine;
using UnityEngine.InputSystem;

namespace Astralware.Game.Prototype
{
    /// <summary>
    /// Lee teclado y ratón con el Input System y alimenta al personaje.
    /// WASD mover, ratón mirar, Shift correr, Ctrl o C agacharse, Espacio saltar, Esc liberar el cursor,
    /// clic izquierdo minar, K morir estando herido.
    /// </summary>
    [RequireComponent(typeof(PlanetaryCharacter))]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private PlanetaryCharacter? _character;

        private void Awake()
        {
            _character = GetComponent<PlanetaryCharacter>();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null || _character == null)
            {
                return;
            }

            if (_character.InterfaceOpen)
            {
                _character.SetInput(Vector2.zero, Vector2.zero, false, false, false);
                _character.SetMining(false);
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // A bordo, los mandos son de la nave.
            if (_character.IsAboard)
            {
                return;
            }

            var move = new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            var look = Cursor.lockState == CursorLockMode.Locked ? mouse.delta.ReadValue() : Vector2.zero;
            var crouch = keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed;

            _character.SetInput(move, look, keyboard.leftShiftKey.isPressed, crouch, keyboard.spaceKey.isPressed);
            _character.SetMining(Cursor.lockState == CursorLockMode.Locked && mouse.leftButton.isPressed);
            if (keyboard.kKey.wasPressedThisFrame)
            {
                _character.GiveUp();
            }
        }
    }
}
