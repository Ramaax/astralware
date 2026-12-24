#nullable enable

using Astralware.Core.Ships;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Astralware.Game.Ships
{
    /// <summary>
    /// Teclado, ratón y panel provisional de la nave. F subir y bajar, W/S adelante y atrás, A/D de costado, Espacio y Ctrl subir y
    /// bajar, ratón girar, Q/E inclinarse, V cambiar de cámara, clic derecho mantenido mirar alrededor.
    /// </summary>
    [RequireComponent(typeof(PlayerShip))]
    public sealed class ShipControls : MonoBehaviour
    {
        [Tooltip("Cuánto mueve el ratón la palanca virtual, por píxel.")]
        [SerializeField] private float stickSensitivity = 0.012f;

        [Tooltip("Rapidez con la que la palanca virtual vuelve al centro.")]
        [SerializeField] private float stickReturn = 5f;

        [Tooltip("Grados por píxel al mirar alrededor.")]
        [SerializeField] private float lookSensitivity = 0.15f;

        private PlayerShip? _ship;
        private Vector2 _stick;
        private Vector2 _look;

        private void Awake() => _ship = GetComponent<PlayerShip>();

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null || _ship == null)
            {
                return;
            }

            if (keyboard.fKey.wasPressedThisFrame)
            {
                _stick = Vector2.zero;
                _look = Vector2.zero;
                if (_ship.PlayerAboard ? _ship.Leave() : _ship.Board())
                {
                    return;
                }
            }

            if (!_ship.PlayerAboard)
            {
                return;
            }

            if (keyboard.vKey.wasPressedThisFrame)
            {
                _ship.ToggleView();
            }

            var delta = Cursor.lockState == CursorLockMode.Locked ? mouse.delta.ReadValue() : Vector2.zero;
            if (mouse.rightButton.isPressed)
            {
                _look += delta * lookSensitivity;
                _look = new Vector2(Mathf.Clamp(_look.x, -170f, 170f), Mathf.Clamp(_look.y, -80f, 80f));
                delta = Vector2.zero;
            }
            else
            {
                _look = Vector2.Lerp(_look, Vector2.zero, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }

            _stick = Vector2.ClampMagnitude(_stick * Mathf.Exp(-stickReturn * Time.deltaTime) + delta * stickSensitivity, 1f);
            _ship.SetFreeLook(_look);
            _ship.SetInput(new ShipInput(
                Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed),
                Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed),
                Axis(keyboard.spaceKey.isPressed, keyboard.leftCtrlKey.isPressed),
                _stick.y,
                _stick.x,
                Axis(keyboard.eKey.isPressed, keyboard.qKey.isPressed)));
        }

        private void OnGUI()
        {
            if (_ship == null)
            {
                return;
            }

            var centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            if (_ship.CanBoard)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 250f, Screen.height * 0.5f + 60f, 500f, 30f), "F: subir a la nave", centered);
            }

            if (!_ship.PlayerAboard)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(Screen.width * 0.5f - 300f, Screen.height - 96f, 600f, 86f), GUI.skin.box);
            GUILayout.Label($"{(_ship.InManeuver ? "Maniobra automática" : _ship.Docked ? "Estacionada" : _ship.State.Landed ? "Posada" : "En vuelo")}   Velocidad: {_ship.State.Velocity.Magnitude:F0} m/s   Altura: {Mathf.Max(0f, _ship.Altitude):F0} m",
                centered);
            if (_ship.InManeuver)
            {
                GUILayout.Label("La base lleva la nave · V: cámara · clic derecho: mirar alrededor", centered);
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("W/S adelante y atrás · A/D de costado · Espacio/Ctrl subir y bajar · ratón girar · Q/E inclinar", centered);
            GUILayout.Label(_ship.State.Landed ? $"Espacio: {(_ship.Docked ? "salir de la base" : "despegar")} · F: bajarse · V: cámara · clic derecho: mirar alrededor"
                : "Ctrl cerca del suelo: aterrizar · V: cámara · clic derecho: mirar alrededor", centered);
            GUILayout.EndArea();
        }

        private static double Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);
    }
}
