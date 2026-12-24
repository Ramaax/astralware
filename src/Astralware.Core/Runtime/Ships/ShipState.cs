#nullable enable

using Astralware.Core.Mathematics;
using Astralware.Core.Movement;

namespace Astralware.Core.Ships
{
    /// <summary>
    /// Estado de la nave en coordenadas locales del planeta (centro en el origen). La posición es el punto del suelo que queda
    /// bajo el centro de la nave cuando está posada.
    /// </summary>
    public readonly struct ShipState
    {
        /// <summary>Crea un estado. <paramref name="forward"/> y <paramref name="up"/> son unitarios y perpendiculares.</summary>
        public ShipState(Vector3d position, Vector3d forward, Vector3d up, Vector3d velocity, Vector3d turn, bool landed, double impactSpeed = 0)
        {
            Position = position;
            Forward = forward;
            Up = up;
            Velocity = velocity;
            Turn = turn;
            Landed = landed;
            ImpactSpeed = impactSpeed;
        }

        /// <summary>Posición.</summary>
        public Vector3d Position { get; }

        /// <summary>Dirección de la proa.</summary>
        public Vector3d Forward { get; }

        /// <summary>Dirección del techo.</summary>
        public Vector3d Up { get; }

        /// <summary>Dirección del ala derecha.</summary>
        public Vector3d Right => Vector3d.Cross(Up, Forward);

        /// <summary>Velocidad, m/s.</summary>
        public Vector3d Velocity { get; }

        /// <summary>Giro actual en radianes por segundo: cabeceo, guiñada y alabeo.</summary>
        public Vector3d Turn { get; }

        /// <summary>Si está posada sobre las patas.</summary>
        public bool Landed { get; }

        /// <summary>Velocidad contra la superficie con la que chocó en este paso; cero si no chocó.</summary>
        public double ImpactSpeed { get; }

        /// <summary>Nave quieta en <paramref name="position"/>, derecha respecto del planeta y con la proa hacia <paramref name="forward"/>.</summary>
        public static ShipState At(Vector3d position, Vector3d forward, bool landed)
        {
            var up = position.Normalized;
            var ahead = Vector3d.ProjectOnPlane(forward, up).Normalized;
            if (ahead.SqrMagnitude == 0)
            {
                ahead = PlanetaryMotor.AnyTangent(up);
            }

            return new ShipState(position, ahead, up, Vector3d.Zero, Vector3d.Zero, landed);
        }
    }
}
