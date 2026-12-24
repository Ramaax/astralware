#nullable enable

using System;
using Astralware.Core.Mathematics;
using Astralware.Core.Ships;

namespace Astralware.Core.Bases
{
    /// <summary>Medidas de la entrada de una base, en m desde el centro de su piso. Las distancias son valores de prueba.</summary>
    public sealed class DockingLayout
    {
        /// <summary>Crea las medidas para un lugar de estacionamiento (derecha, arriba, adelante).</summary>
        public DockingLayout(Vector3d parkPoint)
        {
            ParkPoint = parkPoint;
        }

        /// <summary>Donde queda la nave, con la proa hacia la salida.</summary>
        public Vector3d ParkPoint { get; }

        /// <summary>Distancia a la que la base toma el control de la nave.</summary>
        public double ApproachRadius { get; set; } = 100;

        /// <summary>Distancia delante de la entrada donde la nave se alinea.</summary>
        public double StagingDistance { get; set; } = 75;

        /// <summary>Distancia a la que el piloto recupera los mandos al salir. Mayor que la de aproximación, para no volver a entrar.</summary>
        public double ReleaseDistance { get; set; } = 130;

        /// <summary>Altura sobre el piso al cruzar la entrada.</summary>
        public double HoverHeight { get; set; } = 1.5;
    }

    /// <summary>
    /// Entrada y salida automáticas de una base (GDD §9: "aproximación activa entrada cinemática automática"). Es una función del
    /// tiempo, sin física: servidor y cliente obtienen la misma posición en el mismo instante. El recorrido rodea la base sin tocarla.
    /// </summary>
    public sealed class DockingManeuver
    {
        private const double AlignSpeed = 30;
        private const double MinAlignSeconds = 2;
        private const double EntrySeconds = 5;
        private const double TurnSeconds = 2.5;
        private const double SettleSeconds = 1.5;
        private const double LiftSeconds = 1.5;
        private const double ExitAcceleration = 9;

        // Lo que tarda en perderse la velocidad con la que venía, para que no frene de golpe.
        private const double CarrySeconds = 1.5;
        private const double GearDownDistance = 45;

        private readonly BasePose _base;
        private readonly DockingLayout _layout;
        private readonly bool _arrival;
        private readonly Vector3d _startDirection;
        private readonly double _startRadius;
        private readonly Vector3d _startVelocity;
        private readonly Rotation _startRotation;
        private readonly double _alignSeconds;

        private DockingManeuver(ShipState start, BasePose basePose, DockingLayout layout, bool arrival)
        {
            _base = basePose;
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _arrival = arrival;
            if (!arrival)
            {
                Duration = LiftSeconds + Math.Sqrt(2 * (layout.ReleaseDistance - layout.ParkPoint.Z) / ExitAcceleration);
                return;
            }

            var offset = basePose.ToLocal(start.Position);
            _startRadius = offset.Magnitude;
            _startDirection = _startRadius > 0 ? offset / _startRadius : new Vector3d(0, 0, 1);
            _startVelocity = basePose.DirectionToLocal(start.Velocity);
            _startRotation = Rotation.Of(basePose.DirectionToLocal(start.Forward), basePose.DirectionToLocal(start.Up));
            var angle = Math.Acos(Clamp(Vector3d.Dot(_startDirection, Staging.Normalized), -1, 1));
            _alignSeconds = Math.Max(MinAlignSeconds, angle * Math.Max(_startRadius, layout.StagingDistance) / AlignSpeed);
            Duration = _alignSeconds + EntrySeconds + TurnSeconds + SettleSeconds;
        }

        /// <summary>Duración, s.</summary>
        public double Duration { get; }

        private Vector3d Staging => new Vector3d(_layout.ParkPoint.X, _layout.HoverHeight, _layout.StagingDistance);

        /// <summary>Entrada: desde donde esté la nave hasta quedar posada mirando a la salida.</summary>
        public static DockingManeuver Arrival(ShipState start, BasePose basePose, DockingLayout layout) => new DockingManeuver(start, basePose, layout, true);

        /// <summary>Salida: despega del estacionamiento y termina afuera, de frente al espacio y ya en velocidad.</summary>
        public static DockingManeuver Departure(BasePose basePose, DockingLayout layout) => new DockingManeuver(default, basePose, layout, false);

        /// <summary>Nave estacionada.</summary>
        public static ShipState Parked(BasePose basePose, DockingLayout layout) => new ShipState(
            basePose.PointOf(layout.ParkPoint), basePose.Forward, basePose.Up, Vector3d.Zero, Vector3d.Zero, true);

        /// <summary>Nave a los <paramref name="seconds"/> segundos de empezar.</summary>
        public ShipState At(double seconds)
        {
            var t = Clamp(seconds, 0, Duration);
            if (_arrival && t >= Duration)
            {
                return Parked(_base, _layout);
            }

            const double step = 1e-3;
            var position = PositionAt(t);
            var velocity = (position - PositionAt(t - step)) / step;
            RotationAt(t).ToAxes(out var forward, out var up);
            return new ShipState(_base.PointOf(position), _base.DirectionOf(forward), _base.DirectionOf(up),
                t > 0 ? _base.DirectionOf(velocity) : Vector3d.Zero, Vector3d.Zero, false);
        }

        /// <summary>Si las patas van afuera en ese momento: cerca del hangar.</summary>
        public bool GearDownAt(double seconds)
        {
            var position = PositionAt(Clamp(seconds, 0, Duration));
            return position.Z < GearDownDistance && Math.Abs(position.X) < 10 && (!_arrival || seconds > _alignSeconds);
        }

        private Vector3d PositionAt(double t)
        {
            var park = _layout.ParkPoint;
            if (!_arrival)
            {
                var lift = Smooth(t / LiftSeconds);
                var run = Math.Max(0, t - LiftSeconds);
                return new Vector3d(park.X, Lerp(park.Y, _layout.HoverHeight, lift), park.Z + ExitAcceleration * run * run / 2);
            }

            if (t < _alignSeconds)
            {
                // Sobre una esfera alrededor de la base: nunca la cruza, venga de donde venga.
                var s = Smooth(t / _alignSeconds);
                var direction = Between(_startDirection, Staging.Normalized, s);
                var carry = t < CarrySeconds ? t * (1 - t / CarrySeconds) * (1 - t / CarrySeconds) : 0;
                return direction * Lerp(_startRadius, Staging.Magnitude, s) + _startVelocity * carry;
            }

            t -= _alignSeconds;
            if (t < EntrySeconds)
            {
                return new Vector3d(park.X, _layout.HoverHeight, Lerp(_layout.StagingDistance, park.Z, Smooth(t / EntrySeconds)));
            }

            t -= EntrySeconds + TurnSeconds;
            return new Vector3d(park.X, Lerp(_layout.HoverHeight, park.Y, Smooth(t / SettleSeconds)), park.Z);
        }

        private Rotation RotationAt(double t)
        {
            if (!_arrival)
            {
                return Rotation.Yaw(0);
            }

            // Entra de proa y gira adentro.
            return t < _alignSeconds
                ? Rotation.Between(_startRotation, Rotation.Yaw(Math.PI), Smooth(t / _alignSeconds))
                : Rotation.Yaw(Math.PI * (1 - Smooth((t - _alignSeconds - EntrySeconds) / TurnSeconds)));
        }

        // Dirección intermedia entre dos unitarias. Si son opuestas, pasa por el costado.
        private static Vector3d Between(Vector3d from, Vector3d to, double s)
        {
            var angle = Math.Acos(Clamp(Vector3d.Dot(from, to), -1, 1));
            if (angle < 1e-6)
            {
                return to;
            }

            var side = Vector3d.ProjectOnPlane(to, from);
            if (side.Magnitude < 1e-3)
            {
                side = Vector3d.ProjectOnPlane(new Vector3d(1, 0, 0), from);
            }

            return (from * Math.Cos(angle * s) + side.Normalized * Math.Sin(angle * s)).Normalized;
        }

        private static double Smooth(double t)
        {
            t = Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;

        private static double Clamp(double v, double min, double max) => Math.Max(min, Math.Min(max, v));

        /// <summary>Cuaternión mínimo para interpolar orientaciones.</summary>
        private readonly struct Rotation
        {
            private readonly double _w;
            private readonly Vector3d _v;

            private Rotation(double w, Vector3d v)
            {
                _w = w;
                _v = v;
            }

            /// <summary>Giro sobre la vertical; 0 mira hacia la salida.</summary>
            public static Rotation Yaw(double angle) => new Rotation(Math.Cos(angle / 2), new Vector3d(0, Math.Sin(angle / 2), 0));

            /// <summary>Rotación que lleva (0,0,1) y (0,1,0) a estos ejes.</summary>
            public static Rotation Of(Vector3d forward, Vector3d up)
            {
                // Columnas de la matriz: derecha, arriba, adelante.
                var right = Vector3d.Cross(up, forward);
                var trace = right.X + up.Y + forward.Z;
                if (trace > 0)
                {
                    var s = Math.Sqrt(trace + 1) * 2;
                    return new Rotation(s / 4, new Vector3d((up.Z - forward.Y) / s, (forward.X - right.Z) / s, (right.Y - up.X) / s));
                }

                if (right.X > up.Y && right.X > forward.Z)
                {
                    var s = Math.Sqrt(1 + right.X - up.Y - forward.Z) * 2;
                    return new Rotation((up.Z - forward.Y) / s, new Vector3d(s / 4, (up.X + right.Y) / s, (forward.X + right.Z) / s));
                }

                if (up.Y > forward.Z)
                {
                    var s = Math.Sqrt(1 + up.Y - right.X - forward.Z) * 2;
                    return new Rotation((forward.X - right.Z) / s, new Vector3d((up.X + right.Y) / s, s / 4, (forward.Y + up.Z) / s));
                }

                var last = Math.Sqrt(1 + forward.Z - right.X - up.Y) * 2;
                return new Rotation((right.Y - up.X) / last, new Vector3d((forward.X + right.Z) / last, (forward.Y + up.Z) / last, last / 4));
            }

            /// <summary>Orientación intermedia por el camino corto.</summary>
            public static Rotation Between(Rotation a, Rotation b, double s)
            {
                var dot = a._w * b._w + Vector3d.Dot(a._v, b._v);
                var sign = dot < 0 ? -1.0 : 1.0;
                var angle = Math.Acos(Clamp(Math.Abs(dot), 0, 1));
                var ka = 1 - s;
                var kb = s * sign;
                if (angle > 1e-4)
                {
                    ka = Math.Sin((1 - s) * angle) / Math.Sin(angle);
                    kb = Math.Sin(s * angle) / Math.Sin(angle) * sign;
                }

                return new Rotation(a._w * ka + b._w * kb, a._v * ka + b._v * kb);
            }

            public void ToAxes(out Vector3d forward, out Vector3d up)
            {
                forward = Apply(new Vector3d(0, 0, 1)).Normalized;
                up = Vector3d.ProjectOnPlane(Apply(new Vector3d(0, 1, 0)), forward).Normalized;
            }

            private Vector3d Apply(Vector3d p)
            {
                var twice = Vector3d.Cross(_v, p) * 2;
                return p + twice * _w + Vector3d.Cross(_v, twice);
            }
        }
    }
}
