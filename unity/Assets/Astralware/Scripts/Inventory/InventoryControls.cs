#nullable enable

using UnityEngine;
using UnityEngine.InputSystem;

namespace Astralware.Game.Inventory
{
    /// <summary>
    /// Teclas y avisos provisionales del inventario: Tab abrir y cerrar, E abrir la caja o levantar lo que tiene delante, Esc cerrar.
    /// </summary>
    [RequireComponent(typeof(PlayerStorage))]
    [DefaultExecutionOrder(10)] // Después de PlayerInputReader: el Esc que cierra la pantalla no tiene que liberar el cursor.
    public sealed class InventoryControls : MonoBehaviour
    {
        private PlayerStorage? _storage;
        private bool _wasOpen;

        private void Awake() => _storage = GetComponent<PlayerStorage>();

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || _storage == null)
            {
                return;
            }

            if (keyboard.tabKey.wasPressedThisFrame)
            {
                _storage.Toggle();
            }
            else if (_storage.IsOpen && (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                _storage.Close();
            }
            else if (keyboard.eKey.wasPressedThisFrame)
            {
                _storage.Interact();
            }

            // También cuando se cierra sola.
            if (_wasOpen != _storage.IsOpen)
            {
                _wasOpen = _storage.IsOpen;
                Cursor.lockState = _wasOpen ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = _wasOpen;
            }
        }

        private void OnGUI()
        {
            if (_storage == null || _storage.IsOpen)
            {
                return;
            }

            var text = string.Empty;
            if (_storage.FindBox() is { } box)
            {
                text = $"E: abrir la caja {box.Number}";
            }
            else if (_storage.FindGroundItem()?.Stack is { } stack)
            {
                text = $"E: levantar {_storage.Catalog.NameOf(stack.Item.Id)}" + (stack.Units > 1 ? $" ×{stack.Units}" : string.Empty);
            }

            if (text.Length > 0)
            {
                var centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(Screen.width * 0.5f - 350f, Screen.height * 0.5f + 60f, 700f, 30f), text, centered);
            }
        }
    }
}
