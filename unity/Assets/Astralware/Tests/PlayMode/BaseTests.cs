#nullable enable

using System;
using System.Collections;
using Astralware.Core.Bases;
using Astralware.Core.Characters;
using Astralware.Core.Mathematics;
using Astralware.Core.Ships;
using Astralware.Game.Bases;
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
    /// <summary>Verificación de la etapa 5 en Unity: caminar por la base, salir, volver a entrar y la base ajena.</summary>
    public sealed class BaseTests
    {
        private Scene _scene;
        private BaseTestScene? _world;

        private PlayerShip Ship => _world!.Ship;

        private SpaceBase Home => _world!.Home;

        private PlanetaryCharacter Player => _world!.World.Player;

        private Vector3 InBase => Home.transform.InverseTransformPoint(Player.transform.position);

        [SetUp]
        public void SetUp()
        {
            _scene = SceneManager.CreateScene("Etapa5_Test_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(_scene);
            _world = BaseTestWorld.Build(new RockyPlanetWorldSettings
            {
                PlanetMaterial = SphereTestWorld.DefaultMaterial(),
                WithPlayerControls = false,
            }, null, Load("Ship/NaveBasica"), Load("Base/BaseT1"));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        [UnityTest]
        public IEnumerator Se_empieza_parado_en_la_sala_con_la_nave_estacionada()
        {
            yield return new WaitForSeconds(2f);

            Assert.That(Player.IsGrounded, Is.True);
            Assert.That(Player.Integrity, Is.EqualTo(100));
            Assert.That(InBase.y, Is.EqualTo(0f).Within(0.1f));
            Assert.That(InBase.z, Is.InRange(-18.6f, -5f), "En la sala");
            Assert.That(Ship.Docked, Is.True);
            Assert.That(Home.Authority!.Parking, Has.Member(Ship.Authority));
            Assert.That(Home.transform.InverseTransformPoint(Ship.transform.position).z, Is.InRange(5f, 10f), "En el hangar");
            Assert.That(Vector3.Angle(Ship.transform.forward, Home.transform.forward), Is.LessThan(0.5f), "Mirando a la salida");
            Assert.That(Home.CanRequestShip, Is.False, "Ya está acá");
        }

        [UnityTest]
        public IEnumerator La_puerta_cerrada_frena_y_abierta_deja_llegar_a_la_nave()
        {
            yield return new WaitForSeconds(0.5f);
            yield return WalkTo(new Vector3(0f, 0f, -6f), 6f);
            yield return WalkTo(new Vector3(0f, 0f, 0f), 2f);
            Assert.That(InBase.z, Is.LessThan(-3.9f), "La puerta cerrada no deja pasar");

            Assert.That(Home.ToggleDoor(), Is.True);
            yield return WalkToShipAndBoard();
        }

        [UnityTest]
        public IEnumerator Salir_volver_y_bajar_en_el_hangar()
        {
            yield return new WaitForSeconds(0.5f);
            yield return OpenDoorAndBoard();
            yield return Depart();
            Assert.That(Home.Authority!.Parking, Has.No.Member(Ship.Authority), "El lugar queda libre");

            // Se aleja, da marcha atrás y la base la vuelve a entrar.
            Ship.SetInput(new ShipInput(1, 0, 0, 0, 0, 0));
            yield return new WaitForSeconds(2f);
            Ship.SetInput(new ShipInput(-1, 0, 0, 0, 0, 0));
            yield return Until(() => Ship.InManeuver, 30f);
            Assert.That(Ship.InManeuver, Is.True, "Al acercarse empieza la entrada");
            yield return Until(() => Ship.Docked, 30f);
            Assert.That(Ship.Docked, Is.True);
            Assert.That(Ship.Destroyed, Is.False);

            Ship.SetInput(default);
            yield return new WaitForSeconds(0.2f);
            Assert.That(Ship.Leave(), Is.True);
            yield return new WaitForSeconds(1f);
            Assert.That(Player.IsGrounded, Is.True);
            Assert.That(Player.Integrity, Is.EqualTo(100));
            Assert.That(InBase.y, Is.EqualTo(0f).Within(0.1f), "En el piso del hangar");
        }

        [UnityTest]
        public IEnumerator En_la_base_ajena_no_se_entra()
        {
            yield return new WaitForSeconds(0.5f);
            yield return OpenDoorAndBoard();
            yield return Depart();

            // Aparece saliendo de la otra, de espaldas a su entrada, y retrocede despacio hacia ella.
            var other = _world!.Other;
            var arrived = false;
            Ship.BeginManeuver(DockingManeuver.Departure(other.Pose, other.Layout), () => arrived = true);
            yield return Until(() => arrived, 20f);
            for (var t = 0f; t < 25f; t += Time.fixedDeltaTime)
            {
                var speed = Vector3d.Dot(Ship.State.Velocity, Ship.State.Forward);
                Ship.SetInput(new ShipInput(speed > -9 ? -0.3 : 0.1, 0, 0, 0, 0, 0));
                yield return new WaitForFixedUpdate();
                Assert.That(Ship.InManeuver, Is.False, "La base ajena no hace entrar la nave");
            }

            var place = other.transform.InverseTransformPoint(Ship.transform.position);
            Assert.That(place.z, Is.InRange(18f, 100f), "Se acerca y queda afuera de la entrada");
            Assert.That(other.Authority!.Parking, Has.No.Member(Ship.Authority));
        }

        [UnityTest]
        public IEnumerator Estrellarse_reaparece_en_la_base_y_la_nave_se_pide_desde_ahi()
        {
            yield return new WaitForSeconds(0.5f);
            yield return OpenDoorAndBoard();
            yield return Depart();
            for (var t = 0f; t < 40f && !Ship.Destroyed; t += Time.fixedDeltaTime)
            {
                var down = -(float)Vector3d.Dot(Ship.State.Forward, Ship.State.Position.Normalized);
                Ship.SetInput(new ShipInput(1, 0, 0, down < 0.9f ? -1 : 0, 0, 0));
                yield return new WaitForFixedUpdate();
            }

            Assert.That(Ship.Destroyed, Is.True);
            Assert.That(Player.Condition, Is.EqualTo(CharacterCondition.Dead));
            yield return new WaitForSeconds(6f);

            Assert.That(Player.Condition, Is.EqualTo(CharacterCondition.Active));
            Assert.That(Player.IsGrounded, Is.True);
            Assert.That(InBase.z, Is.InRange(-18.6f, -5f), "Reaparece en la sala");
            Assert.That(Ship.Destroyed, Is.True, "La nave no vuelve sola");

            Assert.That(Home.RequestShip(), Is.True);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Ship.Destroyed, Is.False);
            Assert.That(Ship.Docked, Is.True);
            Assert.That(Home.DoorOpen, Is.True, "La puerta quedó como la dejó");
            yield return WalkToShipAndBoard();
        }

        [UnityTest]
        public IEnumerator Saltar_al_vacio_termina_en_el_planeta_y_reaparece_en_la_base()
        {
            yield return new WaitForSeconds(0.5f);
            var over = Home.transform.TransformPoint(new Vector3(45f, 0f, 0f)) - Home.Ground.transform.position;
            Player.ExitShip(Home.Ground, over.ToDouble(), Home.transform.forward.ToDouble());

            // La caída lo deja herido, y el estado herido dura 60 s (GDD §6).
            yield return Until(() => Player.Condition == CharacterCondition.Dead, 110f);
            Assert.That(Player.Condition, Is.EqualTo(CharacterCondition.Dead));
            Assert.That(_world!.World.Planet.AltitudeAt(Player.transform.position), Is.LessThan(5f));

            yield return new WaitForSeconds(5f);
            Assert.That(Player.Condition, Is.EqualTo(CharacterCondition.Active));
            Assert.That(InBase.z, Is.InRange(-18.6f, -5f));
        }

        private static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Astralware/Art/{name}.prefab");

        private static IEnumerator Until(Func<bool> done, float seconds)
        {
            for (var t = 0f; t < seconds && !done(); t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        private IEnumerator OpenDoorAndBoard()
        {
            yield return WalkTo(new Vector3(0f, 0f, -6f), 6f);
            Assert.That(Home.ToggleDoor(), Is.True);
            yield return WalkToShipAndBoard();
        }

        private IEnumerator WalkToShipAndBoard()
        {
            yield return WalkTo(new Vector3(0f, 0f, -6f), 6f);
            yield return new WaitForSeconds(0.7f);
            yield return WalkTo(new Vector3(0f, 0f, -1.5f), 6f);
            yield return Until(() => Ship.CanBoard, 1f);
            Assert.That(Ship.Board(), Is.True, "Debería poder subir al llegar caminando");
        }

        private IEnumerator Depart()
        {
            yield return new WaitForSeconds(0.1f);
            Ship.SetInput(new ShipInput(0, 0, 1, 0, 0, 0));
            yield return Until(() => Ship.InManeuver, 1f);
            Assert.That(Ship.InManeuver, Is.True, "Al pedir subir, la base la saca");
            Ship.SetInput(default);
            yield return Until(() => !Ship.InManeuver, 20f);
            var place = Home.transform.InverseTransformPoint(Ship.transform.position);
            Assert.That(place.z, Is.GreaterThan(100f), "Termina afuera");
            Assert.That(Ship.Destroyed, Is.False);
            yield return new WaitForSeconds(0.2f);
            Assert.That(Ship.InManeuver, Is.False);
        }

        private IEnumerator WalkTo(Vector3 place, float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                var to = Vector3.ProjectOnPlane(Home.transform.TransformPoint(place) - Player.transform.position, Player.transform.up);
                if (to.magnitude < 0.3f)
                {
                    break;
                }

                // La sensibilidad por defecto es 0,1: 10 unidades = 1 grado.
                Player.SetInput(Vector2.up, new Vector2(Vector3.SignedAngle(Player.transform.forward, to, Player.transform.up) * 10f, 0f), false, false, false);
                yield return new WaitForFixedUpdate();
            }

            Player.SetInput(Vector2.zero, Vector2.zero, false, false, false);
        }
    }
}
