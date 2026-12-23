#nullable enable

using System;
using Astralware.Core.Mathematics;

namespace Astralware.Core.Movement
{
    /// <summary>
    /// Movimiento en primera persona sobre un planeta esférico con gravedad radial (GDD §4 y §6).
    /// Es determinista y sin estado propio: el servidor lo ejecuta para calcular la posición autoritativa
    /// y el cliente lo repite para predecir su movimiento y reconciliar.
    /// Coordenadas locales del planeta: el centro está en el origen.
    /// </summary>
    public static class PlanetaryMotor
    {
        /// <summary>Velocidad vertical por encima de la cual no se considera apoyado (está subiendo).</summary>
        private const double RisingThreshold = 0.5;

        /// <summary>Avanza un paso de <paramref name="dt"/> segundos.</summary>
        public static MotorState Step(MotorState state, MotorInput input, MotorSettings settings, IMotorWorld world, double dt)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            input = input.Sanitized();
            var up = state.Up;
            var forward = TangentOr(input.LookForward, up, state.Forward);
            var right = Vector3d.Cross(up, forward);
            var crouching = input.Crouch;

            Vector3d horizontal;
            double vertical;
            if (state.Grounded)
            {
                var speed = crouching ? settings.CrouchSpeed : input.Run ? settings.RunSpeed : settings.WalkSpeed;
                horizontal = (forward * input.MoveY + right * input.MoveX) * speed;
                vertical = input.Jump && !crouching ? settings.JumpSpeed : 0;
            }
            else
            {
                horizontal = Vector3d.ProjectOnPlane(state.HorizontalVelocity, up);
                vertical = Math.Max(state.VerticalSpeed - settings.Gravity * dt, -settings.MaxFallSpeed);
            }

            var moved = state.Position + (horizontal + up * vertical) * dt;
            var height = crouching ? settings.CrouchHeight : settings.StandingHeight;
            var position = world.ResolvePenetration(moved, moved.Normalized, height);
            var push = position - moved;
            if (push.SqrMagnitude > 1e-12)
            {
                // Contra un obstáculo se pierde la velocidad que empuja hacia él.
                var normal = push.Normalized;
                var into = Vector3d.Dot(horizontal, normal);
                if (into < 0)
                {
                    horizontal -= normal * into;
                }
            }

            var newUp = position.Normalized;

            // Al bajar una pendiente caminando, el suelo queda más abajo que en llano: se lo sigue hasta 45° para no
            // despegarse a cada paso. En el aire solo cuenta la distancia normal de apoyo.
            var snap = settings.GroundSnapDistance;
            if (state.Grounded)
            {
                snap += horizontal.Magnitude * dt;
            }

            var grounded = false;
            var landingSpeed = 0.0;
            if (vertical <= RisingThreshold
                && world.TryGetGroundOffset(position, newUp, out var offset)
                && offset >= -snap)
            {
                position += newUp * offset;
                landingSpeed = state.Grounded ? 0 : Math.Max(0, -vertical);
                vertical = 0;
                grounded = true;
            }

            var newForward = TangentOr(forward, newUp, forward);
            var newHorizontal = Vector3d.ProjectOnPlane(horizontal, newUp);
            return new MotorState(position, newForward, newHorizontal, vertical, grounded, crouching, landingSpeed);
        }

        /// <summary>Una dirección tangente cualquiera para la vertical <paramref name="up"/>.</summary>
        public static Vector3d AnyTangent(Vector3d up)
        {
            var reference = Math.Abs(up.Y) < 0.9 ? new Vector3d(0, 1, 0) : new Vector3d(1, 0, 0);
            return Vector3d.Cross(reference, up).Normalized;
        }

        private static Vector3d TangentOr(Vector3d direction, Vector3d up, Vector3d fallback)
        {
            var tangent = Vector3d.ProjectOnPlane(direction, up);
            if (tangent.SqrMagnitude > 1e-12)
            {
                return tangent.Normalized;
            }

            tangent = Vector3d.ProjectOnPlane(fallback, up);
            return tangent.SqrMagnitude > 1e-12 ? tangent.Normalized : AnyTangent(up);
        }
    }
}
