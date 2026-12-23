#nullable enable

using System;
using Astralware.Core.Mathematics;
using Astralware.Core.Movement;

namespace Astralware.Core.Characters
{
    /// <summary>Entrada completa de un paso: movimiento, inclinación de la mirada y uso de la herramienta.</summary>
    public readonly struct CharacterInput
    {
        /// <summary>Crea la entrada. <paramref name="pitch"/> va en radianes, positivo hacia arriba.</summary>
        public CharacterInput(MotorInput motor, double pitch, bool mine)
        {
            Motor = motor;
            Pitch = pitch;
            Mine = mine;
        }

        /// <summary>Movimiento.</summary>
        public MotorInput Motor { get; }

        /// <summary>Inclinación de la mirada en radianes, positiva hacia arriba.</summary>
        public double Pitch { get; }

        /// <summary>Usar la herramienta para minar.</summary>
        public bool Mine { get; }

        /// <summary>Dirección de la mirada para un cuerpo orientado según <paramref name="state"/>.</summary>
        public static Vector3d AimDirection(MotorState state, double pitch)
        {
            var angle = double.IsNaN(pitch) ? 0 : Math.Max(-Math.PI / 2, Math.Min(Math.PI / 2, pitch));
            return state.Forward * Math.Cos(angle) + state.Up * Math.Sin(angle);
        }
    }
}
