#nullable enable

using Astralware.Core.Planets;
using Astralware.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astralware.Game.Prototype
{
    /// <summary>
    /// Planeta de prueba: icosfera low-poly con gravedad radial. La malla se genera al arrancar desde la
    /// biblioteca de reglas (determinista), así servidor y clientes tienen la misma superficie.
    /// La gravedad es igual en todos los planetas (GDD §4); su intensidad y los tamaños están pendientes
    /// en el GDD, así que aquí son valores de prueba.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class PlanetBody : MonoBehaviour
    {
        [Tooltip("Radio de la superficie en metros. Valor de prueba: el tamaño real está pendiente (GDD §4).")]
        [SerializeField] private float radius = 500f;

        [Tooltip("Gravedad en m/s². Valor de prueba: la intensidad está pendiente en el GDD.")]
        [SerializeField] private float gravity = 9.81f;

        [Tooltip("Subdivisiones de la icosfera (0-7).")]
        [SerializeField] private int subdivisions = 6;

        private Mesh? _mesh;

        /// <summary>Radio de la superficie.</summary>
        public float Radius => radius;

        /// <summary>Gravedad en m/s².</summary>
        public float Gravity => gravity;

        /// <summary>Configura el planeta y regenera la malla.</summary>
        public void Configure(float surfaceRadius, float gravityAcceleration, int meshSubdivisions)
        {
            radius = surfaceRadius;
            gravity = gravityAcceleration;
            subdivisions = meshSubdivisions;
            BuildMesh();
        }

        /// <summary>Dirección "arriba" en un punto local de Unity.</summary>
        public Vector3 UpAt(Vector3 position)
        {
            var gravityModel = new RadialGravity(transform.position.ToDouble(), gravity);
            return gravityModel.UpAt(position.ToDouble()).ToUnity();
        }

        /// <summary>Altura sobre la superficie de un punto local de Unity.</summary>
        public float AltitudeAt(Vector3 position) => Vector3.Distance(position, transform.position) - radius;

        private void Awake()
        {
            BuildMesh();
        }

        private void OnDestroy()
        {
            if (_mesh == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_mesh);
            }
            else
            {
                DestroyImmediate(_mesh);
            }
        }

        private void BuildMesh()
        {
            var data = IcosphereBuilder.Build(subdivisions);

            // Vértices duplicados por triángulo: sombreado plano, estética low-poly (GDD §22).
            var count = data.Triangles.Count;
            var vertices = new Vector3[count];
            var indices = new int[count];
            for (var i = 0; i < count; i++)
            {
                vertices[i] = (data.Vertices[data.Triangles[i]] * radius).ToUnity();
                indices[i] = i;
            }

            if (_mesh == null)
            {
                // No se guarda en la escena: se regenera al arrancar a partir de los parámetros.
                _mesh = new Mesh { name = "Planeta (icosfera)", hideFlags = HideFlags.DontSave };
            }

            _mesh.Clear();
            _mesh.indexFormat = IndexFormat.UInt32;
            _mesh.vertices = vertices;
            _mesh.triangles = indices;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = _mesh;
            GetComponent<MeshCollider>().sharedMesh = _mesh;
        }
    }
}
