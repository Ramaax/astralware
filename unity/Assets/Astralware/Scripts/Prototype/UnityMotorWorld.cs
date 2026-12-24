#nullable enable

using Astralware.Core.Mathematics;
using Astralware.Core.Movement;
using UnityEngine;

namespace Astralware.Game.Prototype
{
    /// <summary>
    /// Implementación de <see cref="IMotorWorld"/> con consultas de física de Unity. Las coordenadas del motor son
    /// locales al planeta; aquí se pasan a la escena sumando la posición del planeta.
    /// Los personajes van en la capa "Ignore Raycast" y no chocan entre sí (el GDD no lo define para esta etapa).
    /// </summary>
    public sealed class UnityMotorWorld : IMotorWorld
    {
        /// <summary>Capa de los personajes.</summary>
        public const int CharacterLayer = 2;

        /// <summary>Capa de lo que frena a las naves y deja pasar a pie: la entrada de una base ajena.</summary>
        public const int ShipBarrierLayer = 3;

        // El sondeo de suelo arranca por encima de los pies para detectar el suelo aunque estén algo hundidos.
        private const float ProbeLift = 1f;
        private const float ProbeRange = 0.5f;
        // La cápsula de obstáculos empieza un poco por encima de los pies para no chocar con el propio suelo.
        private const float StepSkin = 0.1f;
        private const int MaxPenetrationPasses = 3;

        private readonly Transform _planet;
        private readonly CapsuleCollider _body;
        private readonly float _radius;
        private readonly int _mask = ~((1 << CharacterLayer) | (1 << ShipBarrierLayer));
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly Collider[] _overlaps = new Collider[16];

        /// <summary>Crea el mundo. <paramref name="body"/> es la cápsula del personaje (capa <see cref="CharacterLayer"/>).</summary>
        public UnityMotorWorld(Transform planet, CapsuleCollider body, MotorSettings settings)
        {
            _planet = planet;
            _body = body;
            _radius = (float)settings.BodyRadius;
            _body.gameObject.layer = CharacterLayer;
            _body.direction = 1;
            _body.radius = _radius;
        }

        /// <inheritdoc />
        public bool TryGetGroundOffset(Vector3d feet, Vector3d up, out double offset)
        {
            offset = 0;
            var u = up.ToUnity();
            var castRadius = _radius * 0.9f;
            var origin = ToScene(feet) + u * (castRadius + ProbeLift);
            var count = Physics.SphereCastNonAlloc(origin, castRadius, -u, _hits, ProbeLift + ProbeRange, _mask, QueryTriggerInteraction.Ignore);
            var nearest = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                // Distancia 0: la esfera ya empezaba solapada con algo (un techo); se descarta.
                if (_hits[i].distance > 0f && _hits[i].distance < nearest)
                {
                    nearest = _hits[i].distance;
                }
            }

            if (nearest == float.MaxValue)
            {
                return false;
            }

            offset = ProbeLift - nearest;
            return true;
        }

        /// <inheritdoc />
        public Vector3d ResolvePenetration(Vector3d feet, Vector3d up, double height)
        {
            var u = up.ToUnity();
            var rotation = Quaternion.FromToRotation(Vector3.up, u);
            var h = (float)height - StepSkin;
            _body.height = Mathf.Max(h, _radius * 2f);
            _body.center = new Vector3(0f, StepSkin + _body.height * 0.5f, 0f);

            var start = ToScene(feet);
            var position = start;
            for (var pass = 0; pass < MaxPenetrationPasses; pass++)
            {
                var bottom = position + u * (StepSkin + _radius);
                var top = position + u * (StepSkin + _body.height - _radius);
                var count = Physics.OverlapCapsuleNonAlloc(bottom, top, _radius, _overlaps, _mask, QueryTriggerInteraction.Ignore);
                var moved = false;
                for (var i = 0; i < count; i++)
                {
                    var other = _overlaps[i];
                    if (Physics.ComputePenetration(_body, position, rotation, other, other.transform.position, other.transform.rotation,
                            out var direction, out var distance))
                    {
                        position += direction * distance;
                        moved = true;
                    }
                }

                if (!moved)
                {
                    break;
                }
            }

            // Sin choque se devuelve la misma posición, sin pasar por float.
            return position == start ? feet : feet + (position - start).ToDouble();
        }

        private Vector3 ToScene(Vector3d local) => _planet.position + local.ToUnity();
    }
}
