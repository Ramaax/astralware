#nullable enable

using System;
using UnityEngine;

namespace Astralware.Game.Ships
{
    /// <summary>
    /// Cuerpo de la nave básica: piezas que se mueven, puntos con nombre y colisión. Solo presenta; la posición la decide
    /// ShipMotor. Lo configura ShipBuilder a partir del modelo.
    /// </summary>
    public sealed class ShipBody : MonoBehaviour
    {
        private const float GearSeconds = 0.8f;

        [Tooltip("Todo lo que se ve y se choca. Se apaga cuando la nave se destruye.")]
        [SerializeField] private GameObject? visual;
        [SerializeField] private BoxCollider[] hull = Array.Empty<BoxCollider>();
        [SerializeField] private Transform? pilotEye;
        [SerializeField] private Transform? exitPoint;
        [SerializeField] private GameObject? cabinLights;
        [SerializeField] private Transform[] legs = Array.Empty<Transform>();
        [SerializeField] private Transform[] feet = Array.Empty<Transform>();
        [SerializeField] private Transform[] flames = Array.Empty<Transform>();

        [Tooltip("Puntos de apoyo de las patas, respecto de la nave: delante izquierda y derecha, atrás izquierda y derecha.")]
        [SerializeField] private Vector3[] footPoints = Array.Empty<Vector3>();

        [Tooltip("Cuánto suben los pies al guardarse, m.")]
        [SerializeField] private float gearTravel = 0.42f;

        private Vector3[] _legScale = Array.Empty<Vector3>();
        private Vector3[] _legAxis = Array.Empty<Vector3>();
        private Vector3[] _feetRest = Array.Empty<Vector3>();
        private Vector3[] _feetLift = Array.Empty<Vector3>();
        private Vector3[] _feetScale = Array.Empty<Vector3>();
        private Vector3[] _flameScale = Array.Empty<Vector3>();
        private Vector3[] _flameAxis = Array.Empty<Vector3>();
        private float _gear = 1f;

        /// <summary>Cajas del casco.</summary>
        public BoxCollider[] Hull => hull;

        /// <summary>Ojos del piloto.</summary>
        public Transform PilotEye => pilotEye!;

        /// <summary>Lugar donde queda quien baja, al costado.</summary>
        public Transform ExitPoint => exitPoint!;

        /// <summary>Puntos de apoyo respecto de la nave.</summary>
        public Vector3[] FootPoints => footPoints;

        /// <summary>Patas: 1 afuera, 0 guardadas.</summary>
        public float Gear => _gear;

        /// <summary>Configura las referencias (ShipBuilder).</summary>
        public void Configure(GameObject visualRoot, BoxCollider[] colliders, Transform eye, Transform exit, GameObject lights,
            Transform[] gearLegs, Transform[] gearFeet, Transform[] engineFlames, Vector3[] supports)
        {
            visual = visualRoot;
            hull = colliders;
            pilotEye = eye;
            exitPoint = exit;
            cabinLights = lights;
            legs = gearLegs;
            feet = gearFeet;
            flames = engineFlames;
            footPoints = supports;
        }

        /// <summary>Muestra u oculta la nave entera, con su colisión.</summary>
        public void SetVisible(bool visible)
        {
            if (visual != null)
            {
                visual.SetActive(visible);
            }
        }

        /// <summary>Enciende las luces de adentro. Solo hacen falta con la cámara en la cabina.</summary>
        public void SetCabinLights(bool on)
        {
            if (cabinLights != null)
            {
                cabinLights.SetActive(on);
            }
        }

        /// <summary>Mueve las patas y las llamas. <paramref name="power"/> va de 0 (motores apagados) a 1.</summary>
        public void Present(bool gearDown, float power, float deltaTime)
        {
            _gear = Mathf.MoveTowards(_gear, gearDown ? 1f : 0f, deltaTime / GearSeconds);

            // Guardadas del todo no se ven: los pies son más anchos que el hueco de la panza.
            var stowed = _gear <= 0f;
            for (var i = 0; i < legs.Length; i++)
            {
                legs[i].gameObject.SetActive(!stowed);
                legs[i].localScale = Stretch(_legScale[i], _legAxis[i], Mathf.Lerp(0.25f, 1f, _gear));
            }

            for (var i = 0; i < feet.Length; i++)
            {
                feet[i].gameObject.SetActive(!stowed);
                feet[i].localScale = _feetScale[i] * Mathf.Lerp(0.3f, 1f, _gear);
                feet[i].localPosition = _feetRest[i] + _feetLift[i] * (1f - _gear);
            }

            for (var i = 0; i < flames.Length; i++)
            {
                flames[i].gameObject.SetActive(power > 0.02f);
                var flicker = 1f + 0.1f * Mathf.Sin(Time.time * 37f + i * 2f);
                flames[i].localScale = Stretch(_flameScale[i], _flameAxis[i], Mathf.Max(0.01f, power * flicker));
            }
        }

        private void Awake()
        {
            // Los ejes de cada pieza dependen de cómo importó Unity el modelo: se miden en lugar de suponerlos.
            _legScale = Array.ConvertAll(legs, t => t.localScale);
            _legAxis = Array.ConvertAll(legs, t => LocalAxis(t, transform.up));
            _feetRest = Array.ConvertAll(feet, t => t.localPosition);
            _feetLift = Array.ConvertAll(feet, t => t.parent.InverseTransformVector(transform.up * gearTravel));
            _feetScale = Array.ConvertAll(feet, t => t.localScale);
            _flameScale = Array.ConvertAll(flames, t => t.localScale);
            _flameAxis = Array.ConvertAll(flames, t => LocalAxis(t, transform.forward));
            SetCabinLights(false);
        }

        private static Vector3 LocalAxis(Transform part, Vector3 worldDirection)
        {
            var d = part.InverseTransformDirection(worldDirection);
            var x = Mathf.Abs(d.x);
            var y = Mathf.Abs(d.y);
            var z = Mathf.Abs(d.z);
            return x > y && x > z ? Vector3.right : y > z ? Vector3.up : Vector3.forward;
        }

        private static Vector3 Stretch(Vector3 scale, Vector3 axis, float factor) =>
            Vector3.Scale(scale, Vector3.one + axis * (factor - 1f));
    }
}
