#nullable enable

using System.Collections;
using Astralware.Core.Mathematics;
using Astralware.Game.Prototype;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Astralware.Game.Tests
{
    /// <summary>Verificación automática de la prueba 1a: caminar sobre la esfera lejos del origen.</summary>
    public sealed class SphereWalkTests
    {
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = SceneManager.CreateScene("Prueba1a_Test_" + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(_scene);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        private static SphereTestScene BuildWorld(float threshold = 1000f) => SphereTestWorld.Build(new SphereTestSettings
        {
            PlanetRadius = 500f,
            PlanetWorldCenter = new Vector3d(1e7, 0, 0),
            RebaseThreshold = threshold,
            MarkerCount = 0,
            WithPlayerInput = false,
            WithPresentation = false,
        });

        [UnityTest]
        public IEnumerator El_jugador_aterriza_y_queda_en_el_suelo()
        {
            var world = BuildWorld();
            yield return new WaitForSeconds(1.5f);

            Assert.That(world.Player.IsGrounded, Is.True, "Debería estar en el suelo");
            var altitude = world.Planet.AltitudeAt(world.Player.transform.position);
            Assert.That(altitude, Is.InRange(-0.1f, 0.1f), $"Altura {altitude:F3} m");
        }

        [UnityTest]
        public IEnumerator Caminar_2_km_a_10000_km_del_origen_recentra_y_no_pierde_el_suelo()
        {
            var world = BuildWorld(threshold: 500f);
            yield return new WaitForSeconds(1f);

            var start = world.Origin.WorldPositionOf(world.Player.transform);
            var maxAltitudeError = 0f;
            var maxLocal = 0f;

            // Correr hacia delante 200 s simulados (a escala de tiempo alta): ~1,5 km de arco.
            Time.timeScale = 10f;
            var elapsed = 0f;
            while (elapsed < 200f)
            {
                world.Player.SetInput(Vector2.up, Vector2.zero, run: true, crouch: false, jumpPressed: false);
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;

                // Se mide siempre, no solo cuando detecta suelo, para no ocultar hundimientos.
                maxAltitudeError = Mathf.Max(maxAltitudeError, Mathf.Abs(world.Planet.AltitudeAt(world.Player.transform.position)));

                maxLocal = Mathf.Max(maxLocal, world.Player.transform.position.magnitude);
            }

            Time.timeScale = 1f;

            var end = world.Origin.WorldPositionOf(world.Player.transform);
            var travelled = Vector3d.Distance(start, end);
            Debug.Log($"[1a] Distancia recta recorrida: {travelled:F0} m, recentrados: {world.Origin.Origin.RebaseCount}, " +
                      $"error máx. de altura: {maxAltitudeError:F3} m, posición local máx.: {maxLocal:F1} m");

            Assert.That(travelled, Is.GreaterThan(800.0), "Debería haber recorrido una buena parte del planeta");
            Assert.That(world.Origin.Origin.RebaseCount, Is.GreaterThanOrEqualTo(1), "Debería haber recentrado");
            Assert.That(maxLocal, Is.LessThan(500f + 10f), "La posición local debe quedar cerca del origen");
            Assert.That(maxAltitudeError, Is.LessThan(0.1f), "No debe despegarse ni hundirse en el suelo");
            Assert.That(world.Player.Planet!.AltitudeAt(world.Player.transform.position), Is.InRange(-0.1f, 0.5f));
        }

        [UnityTest]
        public IEnumerator Saltar_despega_y_vuelve_al_suelo()
        {
            var world = BuildWorld();
            yield return new WaitForSeconds(1f);

            world.Player.SetInput(Vector2.zero, Vector2.zero, run: false, crouch: false, jumpPressed: true);
            yield return new WaitForSeconds(0.3f);
            var peak = world.Planet.AltitudeAt(world.Player.transform.position);
            yield return new WaitForSeconds(1.5f);
            var landed = world.Planet.AltitudeAt(world.Player.transform.position);
            Debug.Log($"[1a] Salto: altura máxima medida {peak:F2} m, altura al final {landed:F3} m");

            Assert.That(peak, Is.GreaterThan(0.5f), "Debería haber saltado");
            Assert.That(world.Player.IsGrounded, Is.True, $"Debería haber aterrizado (altura {landed:F3} m)");
            Assert.That(landed, Is.InRange(-0.1f, 0.1f), "Debería quedar apoyado sobre la superficie");
        }
    }
}
