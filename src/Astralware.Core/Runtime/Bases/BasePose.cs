#nullable enable

using Astralware.Core.Mathematics;

namespace Astralware.Core.Bases
{
    /// <summary>
    /// Lugar y orientación de una base flotante, en las coordenadas en las que vuela la nave. El origen de la base es el centro de
    /// su piso y "adelante" es hacia donde mira la entrada del hangar.
    /// </summary>
    public readonly struct BasePose
    {
        /// <summary>Crea la pose. <paramref name="forward"/> y <paramref name="up"/> son unitarios y perpendiculares.</summary>
        public BasePose(Vector3d position, Vector3d forward, Vector3d up)
        {
            Position = position;
            Forward = forward;
            Up = up;
        }

        /// <summary>Centro del piso.</summary>
        public Vector3d Position { get; }

        /// <summary>Hacia donde mira la entrada.</summary>
        public Vector3d Forward { get; }

        /// <summary>Hacia el techo.</summary>
        public Vector3d Up { get; }

        /// <summary>Hacia la derecha de quien sale.</summary>
        public Vector3d Right => Vector3d.Cross(Up, Forward);

        /// <summary>Pasa un punto de la base (derecha, arriba, adelante) a las coordenadas de vuelo.</summary>
        public Vector3d PointOf(Vector3d local) => Position + DirectionOf(local);

        /// <summary>Pasa una dirección de la base a las coordenadas de vuelo.</summary>
        public Vector3d DirectionOf(Vector3d local) => Right * local.X + Up * local.Y + Forward * local.Z;

        /// <summary>Pasa un punto de las coordenadas de vuelo a la base.</summary>
        public Vector3d ToLocal(Vector3d point) => DirectionToLocal(point - Position);

        /// <summary>Pasa una dirección de las coordenadas de vuelo a la base.</summary>
        public Vector3d DirectionToLocal(Vector3d direction) =>
            new Vector3d(Vector3d.Dot(direction, Right), Vector3d.Dot(direction, Up), Vector3d.Dot(direction, Forward));
    }
}
