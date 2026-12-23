#nullable enable

using System.Collections.Generic;
using System.Diagnostics;
using Astralware.Core.Mathematics;
<<<<<<< HEAD
using Astralware.Core.Mining;
=======
>>>>>>> origin/main
using Astralware.Core.Planets;
using Astralware.Game.Prototype;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Astralware.Game.Planets
{
    /// <summary>
    /// Planeta rocoso en la escena. Lo genera <see cref="RockyPlanet"/> al arrancar a partir de la semilla, en el servidor y
    /// en cada cliente; aquí se arman las mallas que se ven y se pisan, que son las mismas.
    /// Etapa 2: el tamaño, la gravedad, los materiales y la cantidad de yacimientos son valores de prueba (GDD §4 y §5, [P]).
    /// </summary>
    public sealed class RockyPlanetBody : Planet
    {
        // Las 20 caras de la icosfera divididas 2 veces: 320 trozos de unos 60 m de lado.
        private const int ChunkLevel = 2;

        [Tooltip("Semilla del planeta: la misma semilla da siempre el mismo planeta.")]
        [SerializeField] private int seed = 1;

        [Tooltip("Radio en metros. Valor de prueba: los tamaños están pendientes (GDD §4).")]
        [SerializeField] private float radius = 500f;

        [Tooltip("Gravedad en m/s². Valor de prueba: la intensidad está pendiente en el GDD.")]
        [SerializeField] private float gravity = 9.81f;

        [Tooltip("Subdivisiones de la icosfera (2-7). Con radio 500, 7 da triángulos de unos 4 m.")]
        [Range(ChunkLevel, IcosphereBuilder.MaxSubdivisions)]
        [SerializeField] private int subdivisions = 7;

        [Tooltip("Yacimientos T1. 40 es la propuesta [P] del GDD §4 para un planeta pequeño.")]
        [SerializeField] private int tier1Deposits = 40;

        [Tooltip("Materiales T1 de la familia rocosa. Propuesta [P] del GDD §5: hierro, aluminio y azufre.")]
        [SerializeField] private string[] tier1Materials = { "iron", "aluminium", "sulfur" };

        [Tooltip("Material con la paleta del planeta.")]
        [SerializeField] private Material? material;

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private RockyPlanet? _data;

        /// <inheritdoc />
        public override float Radius => radius;

        /// <inheritdoc />
        public override float Gravity => gravity;

<<<<<<< HEAD
        /// <inheritdoc />
        public override IMiningWorld? Deposits => Data;

=======
>>>>>>> origin/main
        /// <summary>Semilla.</summary>
        public int Seed => seed;

        /// <summary>Datos del planeta. Se generan la primera vez que se piden.</summary>
        public RockyPlanet Data => _data ??= RockyPlanet.Generate(
            (ulong)seed,
            radius,
            subdivisions,
            new RockyTerrainSettings(),
            new[] { new DepositRequest(1, tier1Deposits, tier1Materials) });

        /// <summary>Configura el planeta. Hay que llamarlo antes de activar el objeto.</summary>
        public void Configure(int planetSeed, Material? planetMaterial)
        {
            seed = planetSeed;
            material = planetMaterial;
            _data = null;
        }

        /// <inheritdoc />
        public override float SurfaceRadiusAt(Vector3 direction) => (float)Data.Surface.PointAt(direction.ToDouble()).Magnitude;

        private void Awake()
        {
            var watch = Stopwatch.StartNew();
            var data = Data;
            var generated = watch.ElapsedMilliseconds;
            BuildGround(data.Surface);
            foreach (var deposit in data.Deposits)
            {
                BuildDeposit(deposit);
            }

            Debug.Log($"[2] Planeta rocoso: semilla {seed}, huella {data.Fingerprint:X16}, {data.Deposits.Count} yacimientos, " +
                      $"generado en {generated} ms, mallas y colisiones en {watch.ElapsedMilliseconds - generated} ms");
        }

        private void OnDestroy()
        {
            foreach (var mesh in _meshes)
            {
                Destroy(mesh);
            }
        }

        private void BuildGround(PlanetSurface surface)
        {
            var parent = CreateChild("Terreno", transform);
            var chunkCount = 20 << (2 * ChunkLevel);
            var trianglesPerChunk = surface.TriangleCount / chunkCount;
            for (var chunk = 0; chunk < chunkCount; chunk++)
            {
                var builder = new FacetedMesh(trianglesPerChunk);
                for (var i = 0; i < trianglesPerChunk; i++)
                {
                    var triangle = chunk * trianglesPerChunk + i;
                    var a = surface.Vertices[surface.Triangles[triangle * 3]];
                    var b = surface.Vertices[surface.Triangles[triangle * 3 + 1]];
                    var c = surface.Vertices[surface.Triangles[triangle * 3 + 2]];
                    var height = (a + b + c).Magnitude / 3.0 - surface.Radius;
                    builder.Add(a, b, c, TerrainPalette.GroundColor(height, surface.SlopeCosine(triangle)), triangle);
                }

                AddMesh(CreateChild($"Terreno {chunk}", parent), builder.Build($"Terreno {chunk}"));
            }
        }

        private void BuildDeposit(ResourceDeposit deposit)
        {
            var triangles = 0;
            foreach (var rock in deposit.Rocks)
            {
                triangles += rock.Triangles.Count / 3;
            }

            // Los vértices quedan relativos al yacimiento, para que el objeto esté donde se ve.
            var builder = new FacetedMesh(triangles);
            var color = TerrainPalette.DepositColor(deposit.Material);
            foreach (var rock in deposit.Rocks)
            {
                for (var i = 0; i < rock.Triangles.Count; i += 3)
                {
                    builder.Add(
                        rock.Vertices[rock.Triangles[i]] - deposit.Position,
                        rock.Vertices[rock.Triangles[i + 1]] - deposit.Position,
                        rock.Vertices[rock.Triangles[i + 2]] - deposit.Position,
                        color,
                        i / 3);
                }
            }

            var label = $"Yacimiento {deposit.Id} (T{deposit.Tier} {deposit.Material})";
            var child = CreateChild(label, transform);
            child.localPosition = deposit.Position.ToUnity();
            AddMesh(child, builder.Build(label));
        }

        private void AddMesh(Transform target, Mesh mesh)
        {
            _meshes.Add(mesh);
            target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            target.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            target.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static Transform CreateChild(string label, Transform parent)
        {
            var child = new GameObject(label).transform;
            child.SetParent(parent, false);
            return child;
        }

        /// <summary>Malla con vértices sin compartir: cada triángulo tiene su normal y su color (low-poly, GDD §22).</summary>
        private sealed class FacetedMesh
        {
            private readonly Vector3[] _vertices;
            private readonly Vector2[] _uvs;
            private readonly int[] _indices;
            private int _count;

            public FacetedMesh(int triangles)
            {
                _vertices = new Vector3[triangles * 3];
                _uvs = new Vector2[triangles * 3];
                _indices = new int[triangles * 3];
            }

            public void Add(Vector3d a, Vector3d b, Vector3d c, int color, int id)
            {
                // Tono repartido sin patrón visible a partir del número de triángulo.
                var shade = (int)(((uint)id * 2654435761u) >> 16) % TerrainPalette.Shades;
                var uv = TerrainPalette.Uv(color, shade);
                Put(a, uv);
                Put(b, uv);
                Put(c, uv);
            }

            public Mesh Build(string label)
            {
                var mesh = new Mesh
                {
                    name = label,
                    indexFormat = _vertices.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16,
                    vertices = _vertices,
                    uv = _uvs,
                    triangles = _indices,
                };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }

            private void Put(Vector3d position, Vector2 uv)
            {
                _vertices[_count] = position.ToUnity();
                _uvs[_count] = uv;
                _indices[_count] = _count;
                _count++;
            }
        }
    }
}
