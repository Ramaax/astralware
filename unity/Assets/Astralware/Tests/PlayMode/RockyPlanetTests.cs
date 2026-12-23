#nullable enable

using System;
using System.Collections;
using System.Linq;
using Astralware.Core.Mathematics;
using Astralware.Core.Planets;
using Astralware.Core.Time;
using Astralware.Game.Planets;
using Astralware.Game.Prototype;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Astralware.Game.Tests
{
    /// <summary>Verificación de la etapa 2 en Unity: mismo planeta que en .NET, colisiones coherentes, día y noche.</summary>
    public sealed class RockyPlanetTests
    {
        private Scene _scene;
        private RockyPlanetScene? _world;

        private RockyPlanetScene World => _world!;

        [SetUp]
        public void SetUp()
        {
            _scene = SceneManager.CreateScene("Etapa2_Test_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(_scene);
            _world = RockyPlanetWorld.Build(new RockyPlanetWorldSettings
            {
                PlanetMaterial = SphereTestWorld.DefaultMaterial(),
                WithPlayerControls = false,
            });
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        [Test]
        public void La_huella_es_la_misma_que_en_los_tests_de_reglas()
        {
            // Mismo valor que RockyPlanetTests en tests/Astralware.Core.Tests, que corre en .NET sobre Linux.
            Assert.That(World.Planet.Data.Fingerprint.ToString("X16"), Is.EqualTo("F632B6348274D55A"));
        }

        [UnityTest]
        public IEnumerator Lo_que_se_pisa_coincide_con_el_terreno_generado()
        {
            yield return new WaitForFixedUpdate();
            var random = new DeterministicRandom(5);
            var planet = World.Planet;
            var center = planet.transform.position;
            var ground = 0;
            for (var i = 0; i < 2000; i++)
            {
                var direction = random.NextDirection().ToUnity();
                Assert.That(Physics.Raycast(center + direction * 600f, -direction, out var hit, 200f, ~(1 << UnityMotorWorld.CharacterLayer)), Is.True,
                    $"Hay un agujero en la dirección {direction}");
                if (hit.collider.name.StartsWith("Yacimiento", StringComparison.Ordinal))
                {
                    continue;
                }

                ground++;
                Assert.That(600f - hit.distance, Is.EqualTo(planet.SurfaceRadiusAt(direction)).Within(0.02f));
            }

            Assert.That(ground, Is.GreaterThan(1900));
        }

        [UnityTest]
        public IEnumerator Correr_por_el_terreno_no_atraviesa_ni_pierde_el_suelo()
        {
            yield return new WaitForSeconds(0.5f);
            Assert.That(World.Player.IsGrounded, Is.True, "Debería aparecer apoyado");

            // De espaldas al yacimiento, 120 s simulados.
            World.Player.SetInput(Vector2.zero, new Vector2(1800f, 0f), false, false, false);
            var planet = World.Planet;
            var start = World.Player.transform.position - planet.transform.position;
            var lowest = float.MaxValue;
            var highest = float.MinValue;
            var farthest = 0f;
            var steps = 0;
            var airborne = 0;
            Time.timeScale = 10f;
            for (var elapsed = 0f; elapsed < 120f; elapsed += Time.fixedDeltaTime)
            {
                World.Player.SetInput(Vector2.up, Vector2.zero, true, false, false);
                yield return new WaitForFixedUpdate();
                var altitude = planet.AltitudeAt(World.Player.transform.position);
                lowest = Mathf.Min(lowest, altitude);
                highest = Mathf.Max(highest, altitude);
                farthest = Mathf.Max(farthest, Vector3.Distance(start, World.Player.transform.position - planet.transform.position));
                steps++;
                airborne += World.Player.IsGrounded ? 0 : 1;
            }

            Time.timeScale = 1f;
            Debug.Log($"[2] Carrera: se alejó {farthest:F0} m, altura {lowest:F2} a {highest:F2} m, en el aire {airborne} de {steps} pasos");
            Assert.That(farthest, Is.GreaterThan(400f), "Debería haber avanzado");
            Assert.That(lowest, Is.GreaterThan(-0.3f), "No debe hundirse en el terreno");
            Assert.That((float)airborne / steps, Is.LessThan(0.05f), "No debe despegarse al bajar pendientes");
        }

        [UnityTest]
        public IEnumerator Los_yacimientos_se_ven_y_no_se_atraviesan()
        {
            yield return new WaitForSeconds(0.5f);
            var planet = World.Planet;
            var player = World.Player.transform;
            var target = planet.Data.Deposits
                .Select(d => planet.transform.position + d.Position.ToUnity())
                .OrderBy(p => Vector3.Distance(p, player.position))
                .First();
            Assert.That(Vector3.Distance(target, player.position), Is.EqualTo(25f).Within(3f));

            // La punta de la roca grande está a la vista desde los ojos.
            var eyes = player.position + player.up * 1.65f;
            var top = target + (target - planet.transform.position).normalized * 2.5f;
            Assert.That(Physics.Raycast(eyes, top - eyes, out var hit, 60f, ~(1 << UnityMotorWorld.CharacterLayer)), Is.True);
            Assert.That(hit.collider.name, Does.StartWith("Yacimiento"));

            var closest = float.MaxValue;
            for (var elapsed = 0f; elapsed < 12f; elapsed += Time.fixedDeltaTime)
            {
                World.Player.SetInput(Vector2.up, Vector2.zero, false, false, false);
                yield return new WaitForFixedUpdate();
                var fromCenter = Vector3.ProjectOnPlane(player.position - target, player.up);
                closest = Mathf.Min(closest, fromCenter.magnitude);
            }

            Debug.Log($"[2] Choque con el yacimiento: distancia mínima a su centro {closest:F2} m");
            Assert.That(closest, Is.InRange(1.2f, 8f), "Debería llegar hasta las rocas y no atravesarlas");
        }

        [UnityTest]
        public IEnumerator El_dia_y_la_noche_siguen_al_reloj()
        {
            var cameraGo = new GameObject("Cámara de prueba");
            cameraGo.AddComponent<Camera>();
            cameraGo.transform.position = World.Player.transform.position + World.Player.transform.up * 2f;
            var clock = new FixedClock();
            World.Sky.Clock = clock;
            var sun = GameObject.Find("Sol").GetComponent<Light>();

            // El jugador aparece a unos 45° del sol inicial: a 1/8 de ciclo tiene el mediodía y a 5/8 la medianoche.
            clock.UtcNow = DateTimeOffset.UnixEpoch.AddMinutes(10.0 / 8);
            yield return null;
            yield return null;
            var dayAmbient = RenderSettings.ambientLight.grayscale;
            Assert.That(World.Sky.SunHeightAt(cameraGo.transform.position), Is.GreaterThan(0.5f));
            Assert.That(sun.intensity, Is.GreaterThan(1f));

            clock.UtcNow = DateTimeOffset.UnixEpoch.AddMinutes(50.0 / 8);
            yield return null;
            yield return null;
            Assert.That(World.Sky.SunHeightAt(cameraGo.transform.position), Is.LessThan(-0.5f));
            Assert.That(sun.intensity, Is.EqualTo(0f));
            Assert.That(RenderSettings.ambientLight.grayscale, Is.LessThan(dayAmbient * 0.5f));
        }

        private sealed class FixedClock : IServerClock
        {
            public DateTimeOffset UtcNow { get; set; }
        }
    }
}
