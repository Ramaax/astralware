#nullable enable

using Astralware.Game.Prototype;
using UnityEngine;

namespace Astralware.Game.Ships
{
    /// <summary>Explosión provisional: trozos low-poly que salen despedidos y un destello. No interviene en el juego.</summary>
    public sealed class ShipExplosion : MonoBehaviour
    {
        private const int PieceCount = 28;
        private const float Duration = 2.5f;

        private readonly Transform[] _pieces = new Transform[PieceCount];
        private readonly Vector3[] _velocities = new Vector3[PieceCount];
        private Material? _hot;
        private Material? _dark;
        private Light? _flash;
        private Vector3 _down;
        private float _age;

        /// <summary>Crea la explosión en un punto de la escena.</summary>
        public static void Spawn(Planet planet, Vector3 position, Vector3 velocity)
        {
            // Objeto raíz: así lo mueve el origen flotante.
            var go = new GameObject("Explosión de nave");
            go.transform.position = position;
            go.AddComponent<ShipExplosion>().Begin(-planet.UpAt(position) * planet.Gravity, velocity * 0.3f);
        }

        private void Begin(Vector3 gravity, Vector3 drift)
        {
            _down = gravity;
            for (var i = 0; i < PieceCount; i++)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(piece.GetComponent<Collider>());
                piece.transform.SetParent(transform, false);
                piece.transform.localPosition = Random.insideUnitSphere * 2f;
                piece.transform.localRotation = Random.rotation;
                piece.transform.localScale = new Vector3(Random.Range(0.3f, 1.2f), Random.Range(0.2f, 0.6f), Random.Range(0.3f, 1.6f));
                var renderer = piece.GetComponent<MeshRenderer>();
                _hot ??= new Material(renderer.sharedMaterial) { color = new Color(1f, 0.5f, 0.12f) };
                _dark ??= new Material(renderer.sharedMaterial) { color = new Color(0.3f, 0.29f, 0.36f) };
                renderer.sharedMaterial = i % 2 == 0 ? _hot : _dark;
                _pieces[i] = piece.transform;
                _velocities[i] = drift + (Random.onUnitSphere - gravity.normalized * 0.7f) * Random.Range(6f, 18f);
            }

            _flash = gameObject.AddComponent<Light>();
            _flash.color = new Color(1f, 0.6f, 0.25f);
            _flash.range = 60f;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Duration)
            {
                Destroy(gameObject);
                return;
            }

            _flash!.intensity = 60f * Mathf.Max(0f, 1f - _age * 2.5f);
            var shrink = Mathf.Clamp01((Duration - _age) * 1.5f);
            for (var i = 0; i < PieceCount; i++)
            {
                _velocities[i] += _down * Time.deltaTime;
                _pieces[i].position += _velocities[i] * Time.deltaTime;
                _pieces[i].Rotate(_velocities[i] * (Time.deltaTime * 15f));
                if (shrink < 1f)
                {
                    _pieces[i].localScale *= Mathf.Exp(-4f * Time.deltaTime);
                }
            }
        }

        private void OnDestroy()
        {
            Destroy(_hot);
            Destroy(_dark);
        }
    }
}
