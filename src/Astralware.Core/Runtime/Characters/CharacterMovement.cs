#nullable enable

using System;
using Astralware.Core.Mathematics;
using Astralware.Core.Movement;

namespace Astralware.Core.Characters
{
    /// <summary>
    /// Movimiento según el estado del personaje. Lo ejecutan igual el servidor y el cliente que predice.
    /// </summary>
    public sealed class CharacterMovement
    {
        private readonly MotorSettings _active;
        private readonly MotorSettings _downed;

        /// <summary>Crea el movimiento con los parámetros normales y la velocidad de arrastre.</summary>
        public CharacterMovement(MotorSettings settings, double crawlSpeed)
        {
            _active = settings ?? throw new ArgumentNullException(nameof(settings));
            _downed = settings.WithGroundSpeed(crawlSpeed);
        }

        /// <summary>Avanza un paso: herido solo se arrastra; muerto no se mueve por sí mismo.</summary>
        public MotorState Step(MotorState state, MotorInput input, CharacterCondition condition, IMotorWorld world, double dt)
        {
            switch (condition)
            {
                case CharacterCondition.Downed:
                    input = new MotorInput(input.MoveX, input.MoveY, input.LookForward, false, true, false);
                    return PlanetaryMotor.Step(state, input, _downed, world, dt);
                case CharacterCondition.Dead:
                    input = new MotorInput(0, 0, Vector3d.Zero, false, true, false);
                    return PlanetaryMotor.Step(state, input, _downed, world, dt);
                default:
                    return PlanetaryMotor.Step(state, input, _active, world, dt);
            }
        }

        /// <summary>Punto desde el que mira y mina.</summary>
        public Vector3d EyesOf(MotorState state) => state.Position + state.Up * _active.EyeHeight(state.Crouching);
    }
}
