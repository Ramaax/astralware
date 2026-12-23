#nullable enable

using UnityEngine;
using UnityEngine.InputSystem;

namespace Astralware.Game.Net
{
    /// <summary>Lo que quiere hacer el jugador en un fotograma.</summary>
    public struct IntentFrame
    {
        /// <summary>Movimiento: x lateral, y frontal.</summary>
        public Vector2 Move;
        /// <summary>Movimiento del ratón (grados = valor × sensibilidad).</summary>
        public Vector2 LookDelta;
        /// <summary>Correr.</summary>
        public bool Run;
        /// <summary>Agacharse.</summary>
        public bool Crouch;
        /// <summary>Salto mantenido.</summary>
        public bool Jump;
        /// <summary>Minar mientras se mantiene.</summary>
        public bool Mine;
        /// <summary>Morir estando herido.</summary>
        public bool GiveUp;
    }

    /// <summary>Fuente de entrada del jugador local.</summary>
    public interface IPlayerIntent
    {
        /// <summary>Lee la entrada del fotograma.</summary>
        IntentFrame Read(float deltaTime);
    }

    /// <summary>Teclado y ratón. Mismos controles que la prueba 1a.</summary>
    public sealed class KeyboardIntent : IPlayerIntent
    {
        /// <summary>Bloquea el cursor al empezar.</summary>
        public KeyboardIntent()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        /// <inheritdoc />
        public IntentFrame Read(float deltaTime)
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null)
            {
                return default;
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

            var locked = Cursor.lockState == CursorLockMode.Locked;
            return new IntentFrame
            {
                Move = new Vector2(
                    (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                    (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f)),
                LookDelta = locked ? mouse.delta.ReadValue() : Vector2.zero,
                Run = keyboard.leftShiftKey.isPressed,
                Crouch = keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed,
                Jump = keyboard.spaceKey.isPressed,
                Mine = locked && mouse.leftButton.isPressed,
                GiveUp = keyboard.kKey.wasPressedThisFrame,
            };
        }
    }

    /// <summary>
    /// Bot para las pruebas automáticas: camina y corre hacia delante girando poco a poco, y salta de vez en cuando.
    /// </summary>
    public sealed class BotIntent : IPlayerIntent
    {
        private readonly System.Random _random;
        private float _turnRate;
        private float _nextChange;
        private float _jumpUntil;
        private float _time;
        private bool _run;

        /// <summary>Crea el bot con una semilla (para que cada cliente se mueva distinto).</summary>
        public BotIntent(int seed)
        {
            _random = new System.Random(seed);
        }

        /// <inheritdoc />
        public IntentFrame Read(float deltaTime)
        {
            _time += deltaTime;
            if (_time >= _nextChange)
            {
                _turnRate = (float)(_random.NextDouble() * 60 - 30);
                _run = _random.NextDouble() < 0.5;
                _nextChange = _time + 2f + (float)_random.NextDouble() * 3f;
                if (_random.NextDouble() < 0.4)
                {
                    _jumpUntil = _time + 0.1f;
                }
            }

            return new IntentFrame
            {
                Move = Vector2.up,
                // La sensibilidad por defecto es 0,1: 10 unidades = 1 grado.
                LookDelta = new Vector2(_turnRate * deltaTime * 10f, 0f),
                Run = _run,
                Jump = _time < _jumpUntil,
            };
        }
    }
}
