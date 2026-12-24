#nullable enable

using System;
using Astralware.Core.Bases;
using Astralware.Game.Prototype;
using UnityEngine;

namespace Astralware.Game.Bases
{
    /// <summary>
    /// Cuerpo de una base flotante: puntos con nombre, puerta y piezas que se mueven. Solo presenta; quién entra y qué puerta está
    /// abierta lo decide BaseAuthority. Lo configura BaseBuilder a partir del modelo.
    /// </summary>
    public sealed class SpaceBaseBody : MonoBehaviour
    {
        private const float DoorSeconds = 0.6f;

        // Desde cuánto abierta deja pasar.
        private const float PassableOpening = 0.7f;

        [SerializeField] private Transform? parkPoint;
        [SerializeField] private Transform? respawnPoint;
        [SerializeField] private Transform? doorPoint;
        [SerializeField] private Transform[] doorLeaves = Array.Empty<Transform>();
        [SerializeField] private BoxCollider? doorBlocker;

        [Tooltip("Cierra la entrada del hangar.")]
        [SerializeField] private BoxCollider? gateBarrier;
        [SerializeField] private Transform[] floatRings = Array.Empty<Transform>();
        [SerializeField] private Transform? dish;

        [Tooltip("Cuánto se corre cada hoja al abrir, m.")]
        [SerializeField] private float doorTravel = 1.36f;

        private Vector3[] _leafRest = Array.Empty<Vector3>();
        private Vector3[] _leafOpen = Array.Empty<Vector3>();
        private Vector3[] _ringRest = Array.Empty<Vector3>();
        private float _opening;
        private bool _open;

        /// <summary>Lugar de estacionamiento, respecto de la base.</summary>
        public Vector3 ParkPoint => LocalOf(parkPoint!);

        /// <summary>Lugar de reaparición, respecto de la base.</summary>
        public Vector3 RespawnPoint => LocalOf(respawnPoint!);

        /// <summary>Puerta entre el hangar y la sala, respecto de la base.</summary>
        public Vector3 DoorPoint => LocalOf(doorPoint!);

        /// <summary>Puerta: 0 cerrada, 1 abierta.</summary>
        public float DoorOpening => _opening;

        /// <summary>Configura las referencias (BaseBuilder).</summary>
        public void Configure(Transform park, Transform respawn, Transform door, Transform[] leaves, BoxCollider blocker, BoxCollider barrier,
            Transform[] rings, Transform antenna)
        {
            parkPoint = park;
            respawnPoint = respawn;
            doorPoint = door;
            doorLeaves = leaves;
            doorBlocker = blocker;
            gateBarrier = barrier;
            floatRings = rings;
            dish = antenna;
        }

        /// <summary>Lugar y orientación respecto del centro de <paramref name="planet"/>, donde vuela la nave.</summary>
        public BasePose PoseIn(Planet planet) => new BasePose(
            (transform.position - planet.transform.position).ToDouble(), transform.forward.ToDouble(), transform.up.ToDouble());

        /// <summary>
        /// Qué frena la entrada del hangar: nunca pasa una nave volando a mano. A pie se sale y se entra solo en la base propia.
        /// </summary>
        public void SetGate(bool walkable) => gateBarrier!.gameObject.layer = walkable ? UnityMotorWorld.ShipBarrierLayer : 0;

        /// <summary>Abre o cierra la puerta. Las hojas tardan un momento.</summary>
        public void SetDoor(bool open) => _open = open;

        private void Awake()
        {
            _leafRest = Array.ConvertAll(doorLeaves, t => t.localPosition);
            _leafOpen = Array.ConvertAll(doorLeaves, t =>
                t.parent.InverseTransformVector(transform.right * (Mathf.Sign(LocalOf(t).x) * doorTravel)));
            _ringRest = Array.ConvertAll(floatRings, t => t.localPosition);
        }

        private void Update()
        {
            _opening = Mathf.MoveTowards(_opening, _open ? 1f : 0f, Time.deltaTime / DoorSeconds);
            var slide = Mathf.SmoothStep(0f, 1f, _opening);
            for (var i = 0; i < doorLeaves.Length; i++)
            {
                doorLeaves[i].localPosition = _leafRest[i] + _leafOpen[i] * slide;
            }

            doorBlocker!.enabled = !_open || _opening < PassableOpening;
            for (var i = 0; i < floatRings.Length; i++)
            {
                var lift = transform.up * (0.35f * Mathf.Sin(Time.time * 0.9f - i * 0.8f));
                floatRings[i].localPosition = _ringRest[i] + floatRings[i].parent.InverseTransformVector(lift);
            }

            if (dish != null)
            {
                dish.Rotate(transform.up, 6f * Time.deltaTime, Space.World);
            }
        }

        private Vector3 LocalOf(Transform point) => transform.InverseTransformPoint(point.position);
    }
}
