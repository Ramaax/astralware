#nullable enable

using System;
using Astralware.Core.Mathematics;
using Astralware.Core.Planets;
using Astralware.Core.Time;
using Astralware.Game.Prototype;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astralware.Game.Planets
{
    /// <summary>
    /// Cielo del planeta: sol, luz, color y estrellas según la hora del servidor (<see cref="DayNightCycle"/>).
    /// Solo presenta. La atmósfera de verdad (entrar y salir volando) corresponde a la etapa de la nave.
    /// </summary>
    [DefaultExecutionOrder(2000)]
    public sealed class PlanetSky : MonoBehaviour
    {
        private const int StarCount = 1200;

        [Tooltip("Duración de un día completo en minutos. Valor de prueba: está pendiente en el GDD (§4).")]
        [Min(0.1f)]
        [SerializeField] private float dayMinutes = 10f;

        [Tooltip("Altura a la que el cielo ya se ve como espacio, en metros. Valor de prueba.")]
        [Min(1f)]
        [SerializeField] private float skyHeight = 400f;

        [SerializeField] private Color dayColor = new Color(0.79f, 0.55f, 0.39f);
        [SerializeField] private Color nightColor = new Color(0.02f, 0.015f, 0.03f);
        [SerializeField] private Color dayAmbient = new Color(0.46f, 0.37f, 0.33f);
        [SerializeField] private Color nightAmbient = new Color(0.10f, 0.11f, 0.17f);
        [SerializeField] private float sunIntensity = 1.6f;

        [SerializeField] private Planet? planet;
        [SerializeField] private Light? sun;
        [SerializeField] private Material? skyMaterial;

        private readonly Camera[] _cameras = new Camera[8];
        private DayNightCycle? _cycle;
        private Transform? _dome;
        private Material? _starMaterial;
        private Material? _sunMaterial;
        private Mesh? _starMesh;

        /// <summary>Reloj del que sale la hora. Sin reloj, el cielo no avanza.</summary>
        public IServerClock? Clock { get; set; }

        /// <summary>Ciclo de día y noche. Empieza en una fecha fija para que la hora dependa solo del reloj.</summary>
        public DayNightCycle Cycle => _cycle ??= new DayNightCycle(DateTimeOffset.UnixEpoch, TimeSpan.FromMinutes(dayMinutes));

        /// <summary>Configura las referencias (constructor de escena y tests).</summary>
        public void Configure(Planet targetPlanet, Light sunLight, Material? unlitMaterial)
        {
            planet = targetPlanet;
            sun = sunLight;
            skyMaterial = unlitMaterial;
        }

        /// <summary>Altura del sol en un punto de la escena: 1 mediodía, 0 horizonte, negativa de noche.</summary>
        public float SunHeightAt(Vector3 position)
        {
            if (planet == null || Clock == null)
            {
                return 1f;
            }

            return (float)Cycle.SunHeightAt((position - planet.transform.position).ToDouble(), Clock.UtcNow);
        }

        private void OnDestroy()
        {
            Destroy(_starMaterial);
            Destroy(_sunMaterial);
            Destroy(_starMesh);
        }

        private void LateUpdate()
        {
            if (planet == null || sun == null || Clock == null)
            {
                return;
            }

            var toSun = Cycle.SunDirectionAt(Clock.UtcNow).ToUnity();
            sun.transform.rotation = Quaternion.LookRotation(-toSun, Vector3.forward);

            // En un servidor sin ventana no hay cámara: alcanza con la dirección del sol.
            if (Camera.GetAllCameras(_cameras) == 0)
            {
                return;
            }

            var viewer = _cameras[0];
            var position = viewer.transform.position;
            var height = SunHeightAt(position);
            var space = Mathf.Clamp01((Vector3.Distance(position, planet.transform.position) - planet.Radius) / skyHeight);
            var daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.25f, height));
            var skyColor = Color.Lerp(nightColor, dayColor, daylight * (1f - space));

            // Con el sol bajo el horizonte no puede llegar luz directa atravesando el planeta.
            var direct = Mathf.InverseLerp(-0.08f, 0.08f, height);
            sun.intensity = sunIntensity * Mathf.Max(direct, space);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, daylight);
            viewer.clearFlags = CameraClearFlags.SolidColor;
            viewer.backgroundColor = skyColor;
            UpdateDome(viewer, toSun, skyColor, Mathf.Max(1f - daylight, space));
        }

        private void UpdateDome(Camera viewer, Vector3 toSun, Color skyColor, float starVisibility)
        {
            if (skyMaterial == null)
            {
                return;
            }

            if (_dome == null)
            {
                BuildDome(skyMaterial);
            }

            // La cúpula acompaña a la cámara: el sol y las estrellas están infinitamente lejos.
            _dome!.position = viewer.transform.position;
            _dome.localScale = Vector3.one * (viewer.farClipPlane * 0.8f);
            _starMaterial!.color = Color.Lerp(skyColor, Color.white, starVisibility);
            var disc = _dome.GetChild(0);
            disc.localPosition = toSun;
        }

        private void BuildDome(Material material)
        {
            _dome = new GameObject("Cúpula").transform;
            _dome.SetParent(transform, false);

            var disc = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(disc.GetComponent<Collider>());
            disc.name = "Disco del sol";
            disc.transform.SetParent(_dome, false);
            disc.transform.localScale = Vector3.one * 0.07f;
            _sunMaterial = new Material(material) { color = new Color(1f, 0.95f, 0.82f) };
            Prepare(disc.GetComponent<MeshRenderer>(), _sunMaterial);

            var stars = new GameObject("Estrellas");
            stars.transform.SetParent(_dome, false);
            _starMesh = BuildStars();
            stars.AddComponent<MeshFilter>().sharedMesh = _starMesh;
            _starMaterial = new Material(material);
            Prepare(stars.AddComponent<MeshRenderer>(), _starMaterial);
        }

        private static void Prepare(MeshRenderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Mesh BuildStars()
        {
            var random = new DeterministicRandom(42);
            var vertices = new Vector3[StarCount * 3];
            var indices = new int[StarCount * 3];
            for (var i = 0; i < StarCount; i++)
            {
                // Un triángulo por estrella, de frente al centro.
                var direction = random.NextDirection().ToUnity();
                var side = Vector3.Cross(direction, Mathf.Abs(direction.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var size = (float)random.Range(0.0008, 0.0024);
                for (var corner = 0; corner < 3; corner++)
                {
                    var spin = Quaternion.AngleAxis(corner * 120f, -direction);
                    vertices[i * 3 + corner] = direction + spin * side * size;
                    indices[i * 3 + corner] = i * 3 + corner;
                }
            }

            var mesh = new Mesh { name = "Estrellas", vertices = vertices, triangles = indices };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
