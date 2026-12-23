#nullable enable

using Astralware.Core.Mathematics;

namespace Astralware.Core.Movement
{
    /// <summary>
    /// Estado del personaje sobre un planeta, en coordenadas locales del planeta (centro en el origen).
    /// Es lo que el servidor envía para reconciliar la predicción del cliente.
    /// </summary>
    public readonly struct MotorState
    {
        /// <summary>Crea un estado.</summary>
        public MotorState(Vector3d position, Vector3d forward, Vector3d horizontalVelocity, double verticalSpeed, bool grounded, bool crouching,
            double landingSpeed = 0)
        {
            Position = position;
            Forward = forward;
            HorizontalVelocity = horizontalVelocity;
            VerticalSpeed = verticalSpeed;
            Grounded = grounded;
            Crouching = crouching;
            LandingSpeed = landingSpeed;
        }

        /// <summary>Posición de los pies.</summary>
        public Vector3d Position { get; }

        /// <summary>Dirección del cuerpo, tangente a la superficie.</summary>
        public Vector3d Forward { get; }

        /// <summary>Velocidad tangente a la superficie (se conserva en el aire).</summary>
        public Vector3d HorizontalVelocity { get; }

        /// <summary>Velocidad sobre la vertical local (positiva hacia arriba).</summary>
        public double VerticalSpeed { get; }

        /// <summary>Si está apoyado en el suelo.</summary>
        public bool Grounded { get; }

        /// <summary>Si está agachado.</summary>
        public bool Crouching { get; }

        /// <summary>
        /// Velocidad de caída con la que tocó el suelo en este paso (positiva); cero si no acaba de aterrizar. No hace falta
        /// enviarla por la red: el daño lo calcula el servidor en el mismo paso.
        /// </summary>
        public double LandingSpeed { get; }

        /// <summary>Vertical local (hacia fuera del planeta).</summary>
        public Vector3d Up => Position.Normalized;

        /// <summary>Estado inicial: quieto en <paramref name="position"/>, mirando hacia <paramref name="forward"/>.</summary>
        public static MotorState At(Vector3d position, Vector3d forward)
        {
            var up = position.Normalized;
            var tangent = Vector3d.ProjectOnPlane(forward, up).Normalized;
            if (tangent.SqrMagnitude == 0)
            {
                tangent = PlanetaryMotor.AnyTangent(up);
            }

            return new MotorState(position, tangent, Vector3d.Zero, 0, false, false);
        }
    }
}
