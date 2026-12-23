#nullable enable

using System;
using System.Collections;
using Astralware.Core.Characters;
using Astralware.Core.Ships;
using Astralware.Game.Planets;
using Astralware.Game.Prototype;
using Astralware.Game.Ships;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Astralware.Game.Tests
{
    /// <summary>Verificación de la etapa 4 en Unity: subir, volar, aterrizar y estrellarse con la física real de la escena.</summary>
    public sealed class ShipTests
    {
        private const string PrefabPath = "Assets/Astralware/Art/Ship/NaveBasica.prefab";

        private Scene _scene;
        private RockyPlanetScene? _world;
        private PlayerShip? _ship;

        private PlayerShip Ship => _ship!;

        private PlanetaryCharacter Player => _world!.Player;

        [SetUp]
        public void SetUp()
        {
            _scene = SceneManager.CreateScene("Etapa4_Test_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(_scene);
            _ship = ShipTestWorld.Build(new RockyPlanetWorldSettings
            {
                PlanetMaterial = SphereTestWorld.DefaultMaterial(),
                WithPlayerControls = false,
            }, null, AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), out _world);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        [UnityTest]
        public IEnumerator Posada_queda_quieta_y_de_lejos_no_se_puede_subir()
        {
            yield return new WaitForSeconds(3f);
            var before = Ship.State.Position;
            yield return new WaitForSeconds(1f);

            Assert.That(Ship.State.Landed, Is.True);
            Assert.That((Ship.State.Position - before).Magnitude, Is.LessThan(0.005));
            Assert.That(Ship.Board(), Is.False, "A 20 m no se sube");
        }

        [UnityTest]
        public IEnumerator Subir_despegar_volar_y_aterrizar()
        {
            yield return WalkAndBoard();
            Ship.SetInput(new ShipInput(0, 0, 1, 0, 0, 0));
            yield return new WaitForSeconds(5f);
            Assert.That(Ship.State.Landed, Is.False);
            Assert.That(Ship.Altitude, Is.GreaterThan(30f));
            Assert.That(Ship.Leave(), Is.False, "No se baja en vuelo");

            var start = Ship.State.Position;
            Ship.SetInput(new ShipInput(1, 0, 0, 0, 0, 0));
            yield return new WaitForSeconds(4f);
            Assert.That((Ship.State.Position - start).Magnitude, Is.GreaterThan(120));
            Assert.That(Vector3.Distance(Player.transform.position, Ship.transform.position), Is.LessThan(0.01f), "El jugador viaja con la nave");

            // Frena, y baja hasta posarse. Si el suelo es muy empinado, avanza un poco y vuelve a probar.
            for (var attempt = 0; attempt < 6 && !Ship.State.Landed; attempt++)
            {
                Ship.SetInput(default);
                yield return new WaitForSeconds(3f);
                Ship.SetInput(new ShipInput(0, 0, -1, 0, 0, 0));
                for (var t = 0f; t < 15f && !Ship.State.Landed; t += Time.fixedDeltaTime)
                {
                    yield return new WaitForFixedUpdate();
                }

                if (!Ship.State.Landed)
                {
                    Ship.SetInput(new ShipInput(0, 0, 1, 0, 0, 0));
                    yield return new WaitForSeconds(3f);
                    Ship.SetInput(new ShipInput(1, 0, 0, 0, 0, 0));
                    yield return new WaitForSeconds(1.5f);
                }
            }

            Assert.That(Ship.Destroyed, Is.False);
            Assert.That(Ship.State.Landed, Is.True);
            Ship.SetInput(default);
            yield return new WaitForSeconds(1f);
            Assert.That(Ship.Leave(), Is.True);
            yield return new WaitForSeconds(1f);
            Assert.That(Player.IsAboard, Is.False);
            Assert.That(Player.IsGrounded, Is.True);
            Assert.That(Player.Integrity, Is.EqualTo(100));
            Assert.That(Vector3.Distance(Player.transform.position, Ship.transform.position), Is.LessThan(8f));
        }

        [UnityTest]
        public IEnumerator Estrellarse_destruye_la_nave_mata_al_piloto_y_despues_los_dos_vuelven()
        {
            yield return WalkAndBoard();
            Ship.SetInput(new ShipInput(0, 0, 1, 0, 0, 0));
            yield return new WaitForSeconds(8f);

            // Proa abajo a toda velocidad.
            for (var t = 0f; t < 15f && !Ship.Destroyed; t += Time.fixedDeltaTime)
            {
                var down = -(float)Astralware.Core.Mathematics.Vector3d.Dot(Ship.State.Forward, Ship.State.Position.Normalized);
                Ship.SetInput(new ShipInput(1, 0, 0, down < 0.9f ? -1 : 0, 0, 0));
                yield return new WaitForFixedUpdate();
            }

            Assert.That(Ship.Destroyed, Is.True);
            Assert.That(Player.Condition, Is.EqualTo(CharacterCondition.Dead), "Muere sin pasar por herido");
            Assert.That(Player.IsAboard, Is.False);

            yield return new WaitForSeconds(6f);
            Assert.That(Ship.Destroyed, Is.False);
            Assert.That(Ship.State.Landed, Is.True);
            Assert.That(Player.Condition, Is.EqualTo(CharacterCondition.Active));
        }

        [UnityTest]
        public IEnumerator La_camara_cambia_entre_la_cabina_y_afuera()
        {
            yield return WalkAndBoard();
            yield return null;
            var pivot = Player.CameraPivot!;
            Assert.That(Vector3.Distance(pivot.position, Ship.GetComponent<ShipBody>().PilotEye.position), Is.LessThan(0.01f));
            Assert.That(Ship.transform.InverseTransformPoint(pivot.position).z, Is.InRange(3f, 4.5f), "El piloto va adelante");

            Ship.ToggleView();
            yield return new WaitForSeconds(0.2f);
            Assert.That(Vector3.Distance(pivot.position, Ship.transform.position), Is.GreaterThan(8f));
            Assert.That(Ship.transform.InverseTransformPoint(pivot.position).z, Is.LessThan(-5f), "La cámara va detrás");
        }

        private IEnumerator WalkAndBoard()
        {
            yield return new WaitForSeconds(0.5f);
            for (var t = 0f; t < 12f && !Ship.CanBoard; t += Time.fixedDeltaTime)
            {
                // La sensibilidad por defecto es 0,1: 10 unidades = 1 grado.
                var toShip = Vector3.ProjectOnPlane(Ship.transform.position - Player.transform.position, Player.transform.up);
                Player.SetInput(Vector2.up, new Vector2(Vector3.SignedAngle(Player.transform.forward, toShip, Player.transform.up) * 10f, 0f), false, false, false);
                yield return new WaitForFixedUpdate();
            }

            Assert.That(Ship.Board(), Is.True, "Debería poder subir al llegar caminando");
            Assert.That(Player.IsAboard, Is.True);
        }
    }
}
