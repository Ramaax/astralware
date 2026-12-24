#nullable enable

using System;
using Astralware.Core.Mathematics;

namespace Astralware.Core.Ships
{
    /// <summary>
    /// Vuelo de la nave, paso a paso y sin Rigidbody, como el personaje (DECISIONS #011). Los propulsores sostienen la nave: sin
    /// tocar los mandos frena y queda quieta en el aire. Cerca del planeta se nivela sola y acompaña su curva.
    /// </summary>
    public static class ShipMotor
    {
        /// <summary>Avanza un paso de <paramref name="dt"/> segundos.</summary>
        public static ShipState Step(ShipState state, ShipInput input, ShipSettings settings, IShipWorld world, double dt)
        {
            if (state.Landed && input.Lift <= 0 && world.TryGetGround(state, out var support))
            {
                return Rest(state, support, settings, dt);
            }

            var forward = state.Forward;
            var up = state.Up;
            var turn = Approach(state.Turn, new Vector3d(input.Pitch * settings.PitchRate, input.Yaw * settings.YawRate, input.Roll * settings.RollRate),
                settings.TurnAcceleration * dt);
            Pitch(ref forward, ref up, turn.X * dt);
            Yaw(ref forward, up, turn.Y * dt);
            Roll(forward, ref up, turn.Z * dt);

            var planetUp = state.Position.Normalized;
            var assist = AssistAt(world.AltitudeAt(state.Position), settings);
            if (input.Roll == 0)
            {
                Level(forward, ref up, planetUp, settings.LevelRate * assist * dt);
            }

            var target = forward * (input.Throttle * (input.Throttle > 0 ? settings.CruiseSpeed : settings.ManeuverSpeed))
                + Vector3d.Cross(up, forward) * (input.Strafe * settings.ManeuverSpeed)
                + up * (input.Lift * settings.LiftSpeed);
            var velocity = Approach(state.Velocity, target, settings.Acceleration * dt);
            var position = state.Position + velocity * dt;

            // Acompaña la curva: al avanzar, el horizonte se queda donde estaba.
            Follow(ref forward, ref up, planetUp, position.Normalized, assist);
            Orthonormalize(ref forward, ref up);

            var impact = 0.0;
            var pose = new ShipState(position, forward, up, velocity, turn, false);
            if (world.TryGetGround(pose, out var ground) && ground.Nearest <= settings.TouchdownDistance)
            {
                if (ground.Nearest < 0)
                {
                    position -= up * ground.Nearest;
                }

                impact = Stop(ref velocity, ground.Normal);
                if (CanTouchDown(input, velocity, ground, position.Normalized, settings) && impact < settings.DestroyImpactSpeed)
                {
                    return new ShipState(position, forward, up, Vector3d.Zero, Vector3d.Zero, true, impact);
                }

                pose = new ShipState(position, forward, up, velocity, turn, false);
            }

            var push = world.FindContact(pose);
            if (push.SqrMagnitude > 0)
            {
                position += push;
                impact = Math.Max(impact, Stop(ref velocity, push.Normalized));
            }

            return new ShipState(position, forward, up, velocity, turn, false, impact);
        }

        /// <summary>Cuánto ayuda la nave a mantenerse nivelada a una altura: 1 cerca del suelo, 0 en el espacio.</summary>
        public static double AssistAt(double altitude, ShipSettings settings)
        {
            var t = (altitude - settings.FullAssistAltitude) / (settings.NoAssistAltitude - settings.FullAssistAltitude);
            return 1 - Math.Max(0, Math.Min(1, t));
        }

        // Posada: se acomoda a la pendiente hasta que las cuatro patas quedan apoyadas.
        private static ShipState Rest(ShipState state, ShipGround ground, ShipSettings settings, double dt)
        {
            var forward = state.Forward;
            var up = state.Up;
            Follow(ref forward, ref up, up, ground.Normal, 1, settings.LevelRate * dt);
            Orthonormalize(ref forward, ref up);
            var drop = Math.Max(-dt, Math.Min(dt, ground.Average));
            return new ShipState(state.Position - up * drop, forward, up, Vector3d.Zero, Vector3d.Zero, true);
        }

        private static bool CanTouchDown(ShipInput input, Vector3d velocity, ShipGround ground, Vector3d planetUp, ShipSettings settings) =>
            input.Lift <= 0
            && velocity.Magnitude <= settings.MaxTouchdownSlide
            && Vector3d.Dot(ground.Normal, planetUp) >= Math.Cos(settings.MaxLandingSlope);

        // Quita la velocidad que entra en la superficie y devuelve cuánta era.
        private static double Stop(ref Vector3d velocity, Vector3d normal)
        {
            var into = -Vector3d.Dot(velocity, normal);
            if (into <= 0)
            {
                return 0;
            }

            velocity += normal * into;
            return into;
        }

        private static void Pitch(ref Vector3d forward, ref Vector3d up, double angle)
        {
            var f = forward;
            forward = f * Math.Cos(angle) + up * Math.Sin(angle);
            up = up * Math.Cos(angle) - f * Math.Sin(angle);
        }

        private static void Yaw(ref Vector3d forward, Vector3d up, double angle) =>
            forward = forward * Math.Cos(angle) + Vector3d.Cross(up, forward) * Math.Sin(angle);

        private static void Roll(Vector3d forward, ref Vector3d up, double angle) =>
            up = up * Math.Cos(angle) + Vector3d.Cross(up, forward) * Math.Sin(angle);

        private static void Level(Vector3d forward, ref Vector3d up, Vector3d planetUp, double maxAngle)
        {
            var wanted = Vector3d.ProjectOnPlane(planetUp, forward);

            // Con la proa casi vertical no hay un "derecho" claro.
            if (maxAngle <= 0 || wanted.Magnitude < 0.2)
            {
                return;
            }

            wanted = wanted.Normalized;
            var angle = Math.Atan2(Vector3d.Dot(wanted, Vector3d.Cross(up, forward)), Vector3d.Dot(wanted, up));
            Roll(forward, ref up, Math.Max(-maxAngle, Math.Min(maxAngle, angle)));
        }

        // Gira la nave lo mismo que gira "from" hasta "to".
        private static void Follow(ref Vector3d forward, ref Vector3d up, Vector3d from, Vector3d to, double amount, double maxAngle = double.MaxValue)
        {
            var axis = Vector3d.Cross(from, to);
            var sine = axis.Magnitude;
            if (sine < 1e-12)
            {
                return;
            }

            axis /= sine;
            var angle = Math.Min(maxAngle, Math.Atan2(sine, Vector3d.Dot(from, to)) * amount);
            forward = Rotate(forward, axis, angle);
            up = Rotate(up, axis, angle);
        }

        private static Vector3d Rotate(Vector3d v, Vector3d axis, double angle) =>
            v * Math.Cos(angle) + Vector3d.Cross(axis, v) * Math.Sin(angle) + axis * (Vector3d.Dot(axis, v) * (1 - Math.Cos(angle)));

        private static void Orthonormalize(ref Vector3d forward, ref Vector3d up)
        {
            forward = forward.Normalized;
            up = Vector3d.ProjectOnPlane(up, forward).Normalized;
        }

        private static Vector3d Approach(Vector3d current, Vector3d target, double maxChange)
        {
            var difference = target - current;
            var distance = difference.Magnitude;
            return distance <= maxChange ? target : current + difference * (maxChange / distance);
        }
    }
}
