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

        // Por debajo de esta altura sobre el suelo el cielo no se aclara ni se oscurece: cubre a pie y saltando.
        private const float GroundLayer = 50f;

        [Tooltip("Duración de un día completo en minutos. Valor de prueba: está pendiente en el GDD (§4).")]
        [Min(0.1f)]
        [SerializeField] private float dayMinutes = 10f;

        [Tooltip("Altura a la que el cielo ya se ve como espacio, en metros. Valor de prueba.")]
        [Min(GroundLayer + 1f)]
        [SerializeField] private float skyHeight = 400f;

        [SerializeField] private Color dayColor = new Color(0.79f, 0.55f, 0.39f);
        [SerializeField] private Color nightColor = new Color(0.02f, 0.015f, 0.03f);
        [SerializeField] private Color dayAmbient = new Color(0.46f, 0.37f, 0.33f);
        [SerializeField] private Color nightAmbient = new Color(0.17f, 0.18f, 0.27f);
        [SerializeField] private float sunIntensity = 1.6f;

        [Tooltip("Luz tenue de las estrellas, para que de noche se distinga el terreno.")]
        [SerializeField] private float starlightIntensity = 0.35f;

        [SerializeField] private Planet? planet;
        [SerializeField] private Light? sun;
        [SerializeField] private Material? skyMaterial;

        private readonly Camera[] _cameras = new Camera[8];
        private DayNightCycle? _cycle;
        private Light? _starlight;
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
            var altitude = planet.AltitudeAt(position);

            // En un planeta chico el horizonte queda por debajo de la horizontal: el sol se esconde más tarde.
            var toHorizon = planet.Radius / (planet.Radius + Mathf.Max(0f, altitude));
            var height = SunHeightAt(position) + Mathf.Sqrt(1f - toHorizon * toHorizon);
            var space = Mathf.InverseLerp(GroundLayer, skyHeight, altitude);
            var daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.25f, height));
            var skyColor = Color.Lerp(nightColor, dayColor, daylight * (1f - space));

            // Con el sol bajo el horizonte no puede llegar luz directa atravesando el planeta.
            var direct = Mathf.InverseLerp(-0.08f, 0.08f, height);
            sun.intensity = sunIntensity * Mathf.Max(direct, space);
            UpdateStarlight(planet.UpAt(position), (1f - daylight) * (1f - space));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, daylight);
            viewer.clearFlags = CameraClearFlags.SolidColor;
            viewer.backgroundColor = skyColor;

            // Las estrellas salen después de la puesta del sol.
            var stars = 1f - Mathf.InverseLerp(-0.3f, -0.05f, height);
            UpdateDome(viewer, toSun, skyColor, Mathf.Max(stars, space));
        }

        private void UpdateStarlight(Vector3 up, float strength)
        {
            if (_starlight == null)
            {
                _starlight = new GameObject("Luz de las estrellas").AddComponent<Light>();
                _starlight.transform.SetParent(transform, false);
                _starlight.type = LightType.Directional;
                _starlight.color = new Color(0.62f, 0.7f, 1f);
                _starlight.shadows = LightShadows.None;
            }

            // Viene de arriba y de costado: si cayera a plomo, las caras del terreno se verían todas iguales.
            _starlight.enabled = strength > 0f;
            _starlight.intensity = starlightIntensity * strength;
            _starlight.transform.rotation = Quaternion.LookRotation(-(up + Vector3.forward * 0.8f).normalized, Vector3.forward);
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
