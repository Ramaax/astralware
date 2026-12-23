#nullable enable

using System;
using System.Collections;
using System.Linq;
using Astralware.Core.Characters;
using Astralware.Game.Planets;
using Astralware.Game.Prototype;
using Astralware.Game.Survival;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Astralware.Game.Tests
{
    /// <summary>Verificación de la etapa 3 en Unity: minar y caerse con la física real de la escena.</summary>
    public sealed class SurvivalTests
    {
        private Scene _scene;
        private RockyPlanetScene? _world;

        private PlanetaryCharacter Player => _world!.Player;

        [SetUp]
        public void SetUp()
        {
            _scene = SceneManager.CreateScene("Etapa3_Test_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(_scene);
            _world = SurvivalTestWorld.Build(new RockyPlanetWorldSettings
            {
                PlanetMaterial = SphereTestWorld.DefaultMaterial(),
                WithPlayerControls = false,
            }, null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        [UnityTest]
        public IEnumerator Caminar_hasta_un_yacimiento_y_minarlo()
        {
            yield return new WaitForSeconds(0.5f);
            Assert.That(Player.Integrity, Is.EqualTo(100));
            Player.SetMining(true);
            yield return new WaitForSeconds(1f);
            Assert.That(Player.LoadItems, Is.Empty, "A 25 m no se mina");

            // Aparece mirando al yacimiento.
            for (var elapsed = 0f; elapsed < 12f && Player.FindTarget() == null; elapsed += Time.fixedDeltaTime)
            {
                Player.SetInput(Vector2.up, Vector2.zero, false, false, false);
                yield return new WaitForFixedUpdate();
            }

            Player.SetInput(Vector2.zero, Vector2.zero, false, false, false);
            var target = Player.FindTarget();
            Assert.That(target, Is.Not.Null, "Debería alcanzar el yacimiento caminando hacia él");
            yield return new WaitForSeconds(2f);

            Assert.That(Player.LoadItems.Single().Material, Is.EqualTo(target!.Material));
            Assert.That(Player.LoadItems.Single().Units, Is.InRange(15, 30));
        }

        [UnityTest]
        public IEnumerator Subir_la_rampa_no_lastima_y_tirarse_de_la_punta_deja_herido()
        {
            yield return new WaitForSeconds(0.5f);
            var planet = _world!.Planet;
            var route = SurvivalTestWorld.RampRoute(GameObject.Find(SurvivalTestWorld.RampName).transform);
            foreach (var point in route)
            {
                for (var i = 0; i < 1200 && !SurvivalTestWorld.HasReached(Player.transform, point); i++)
                {
                    // La sensibilidad por defecto es 0,1: 10 unidades = 1 grado.
                    var turn = SurvivalTestWorld.TurnTowards(Player.transform, point) * 10f;
                    Player.SetInput(Vector2.up, new Vector2(turn, 0f), false, false, false);
                    yield return new WaitForFixedUpdate();
                }

                Assert.That(SurvivalTestWorld.HasReached(Player.transform, point), Is.True, $"No llegó a {point}");
                Assert.That(Player.Integrity, Is.EqualTo(100), "Subir no debería hacer daño");
            }

            // Sigue derecho y cae.
            var highest = 0f;
            for (var i = 0; i < 600 && Player.Condition == CharacterCondition.Active; i++)
            {
                Player.SetInput(Vector2.up, Vector2.zero, false, false, false);
                highest = Mathf.Max(highest, planet.AltitudeAt(Player.transform.position));
                yield return new WaitForFixedUpdate();
            }

            Debug.Log($"[3] Caída desde {highest:F1} m: integridad {Player.Integrity}, estado {Player.Condition}");
            Assert.That(highest, Is.GreaterThan(24f));
            Assert.That(Player.Condition, Is.EqualTo(CharacterCondition.Downed));

            Player.GiveUp();
            Assert.That(Player.Condition, Is.EqualTo(CharacterCondition.Dead));
            Player.SetInput(Vector2.zero, Vector2.zero, false, false, false);
            yield return new WaitForSeconds(4f);
            Assert.That(Player.Condition, Is.EqualTo(CharacterCondition.Active));
            Assert.That(Player.Integrity, Is.EqualTo(100));
        }
    }
}
