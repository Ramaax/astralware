#nullable enable

using System;
using Astralware.Core.Mathematics;
using Astralware.Core.Ships;
using Astralware.Game.Prototype;
using UnityEngine;

namespace Astralware.Game.Ships
{
    /// <summary>
    /// Implementación de <see cref="IShipWorld"/> con consultas de física de Unity. Las coordenadas del motor son locales al
    /// planeta. La nave no choca con personajes: el GDD no dice qué pasa al atropellar.
    /// </summary>
    public sealed class UnityShipWorld : IShipWorld
    {
        // El sondeo arranca por encima de los pies para encontrar el suelo aunque estén algo hundidos.
        private const float ProbeLift = 1.5f;
        private const float ProbeRange = 3f;
        private const int MaxPenetrationPasses = 3;
        private const int SupportCount = 4;

        private readonly Planet _planet;
        private readonly ShipBody _ship;
        private readonly BoxCollider[] _boxes;
        private readonly Vector3[] _boxPositions;
        private readonly Quaternion[] _boxRotations;
        private readonly int _contactMask = ~(1 << UnityMotorWorld.CharacterLayer);
        private readonly int _rayMask = ~((1 << UnityMotorWorld.CharacterLayer) | (1 << UnityMotorWorld.ShipBarrierLayer));
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly Collider[] _overlaps = new Collider[32];
        private readonly Vector3[] _supports = new Vector3[SupportCount];

        /// <summary>Crea el mundo para una nave.</summary>
        public UnityShipWorld(Planet planet, ShipBody ship)
        {
            if (ship.FootPoints.Length != SupportCount)
            {
                throw new ArgumentException($"La nave debe tener {SupportCount} puntos de apoyo; tiene {ship.FootPoints.Length}.", nameof(ship));
            }

            _planet = planet;
            _ship = ship;
            _boxes = ship.Hull;
            var root = ship.transform;
            var inverse = Quaternion.Inverse(root.rotation);
            _boxPositions = Array.ConvertAll(_boxes, b => root.InverseTransformPoint(b.transform.position));
            _boxRotations = Array.ConvertAll(_boxes, b => inverse * b.transform.rotation);
        }

        /// <summary>Orientación de la nave en la escena.</summary>
        public static Quaternion RotationOf(ShipState pose) => Quaternion.LookRotation(pose.Forward.ToUnity(), pose.Up.ToUnity());

        /// <inheritdoc />
        public double AltitudeAt(Vector3d position) => _planet.AltitudeAt(ToScene(position));

        /// <inheritdoc />
        public bool TryGetGround(ShipState pose, out ShipGround ground)
        {
            ground = default;
            var origin = ToScene(pose.Position);
            var rotation = RotationOf(pose);
            var up = pose.Up.ToUnity();
            var nearest = float.MaxValue;
            var sum = 0f;
            for (var i = 0; i < SupportCount; i++)
            {
                var foot = origin + rotation * _ship.FootPoints[i];
                if (!Raycast(foot + up * ProbeLift, -up, ProbeLift + ProbeRange, out var distance))
                {
                    return false;
                }

                distance -= ProbeLift;
                _supports[i] = foot - up * distance;
                nearest = Mathf.Min(nearest, distance);
                sum += distance;
            }

            // Las diagonales de los cuatro apoyos definen el plano medio.
            var normal = Vector3.Cross(_supports[0] - _supports[3], _supports[1] - _supports[2]).normalized;
            if (Vector3.Dot(normal, up) < 0f)
            {
                normal = -normal;
            }

            ground = new ShipGround(nearest, sum / SupportCount, normal.ToDouble());
            return true;
        }

        /// <inheritdoc />
        public Vector3d FindContact(ShipState pose)
        {
            var start = ToScene(pose.Position);
            var position = start;
            var rotation = RotationOf(pose);
            for (var pass = 0; pass < MaxPenetrationPasses; pass++)
            {
                var moved = false;
                for (var i = 0; i < _boxes.Length; i++)
                {
                    var box = _boxes[i];
                    var boxRotation = rotation * _boxRotations[i];
                    var center = position + rotation * _boxPositions[i] + boxRotation * box.center;
                    var count = Physics.OverlapBoxNonAlloc(center, box.size * 0.5f, _overlaps, boxRotation, _contactMask, QueryTriggerInteraction.Ignore);
                    for (var hit = 0; hit < count; hit++)
                    {
                        var other = _overlaps[hit];
                        if (IsOwn(other))
                        {
                            continue;
                        }

                        if (Physics.ComputePenetration(box, position + rotation * _boxPositions[i], boxRotation,
                                other, other.transform.position, other.transform.rotation, out var direction, out var distance))
                        {
                            position += direction * distance;
                            moved = true;
                        }
                    }
                }

                if (!moved)
                {
                    break;
                }
            }

            // Red de seguridad: si aun así el centro quedó bajo tierra, sale por arriba.
            var altitude = _planet.AltitudeAt(position + rotation * Vector3.up);
            if (altitude < 0f)
            {
                position -= _planet.UpAt(position) * altitude;
            }

            return position == start ? Vector3d.Zero : (position - start).ToDouble();
        }

        /// <summary>Distancia de un punto de la escena a la nave, o infinito si está destruida.</summary>
        public float DistanceTo(Vector3 point)
        {
            var nearest = float.PositiveInfinity;
            foreach (var box in _boxes)
            {
                if (box.gameObject.activeInHierarchy)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(point, box.ClosestPoint(point)));
                }
            }

            return nearest;
        }

        /// <summary>Distancia al primer obstáculo que no sea la propia nave.</summary>
        public bool Raycast(Vector3 origin, Vector3 direction, float range, out float distance)
        {
            var count = Physics.RaycastNonAlloc(origin, direction, _hits, range, _rayMask, QueryTriggerInteraction.Ignore);
            distance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                if (_hits[i].distance < distance && !IsOwn(_hits[i].collider))
                {
                    distance = _hits[i].distance;
                }
            }

            return distance < float.MaxValue;
        }

        private bool IsOwn(Collider other) => other.transform.IsChildOf(_ship.transform);

        private Vector3 ToScene(Vector3d local) => _planet.transform.position + local.ToUnity();
    }
}
