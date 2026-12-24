#nullable enable

using System;
using System.Collections;
using System.Linq;
using Astralware.Core.Inventory;
using Astralware.Game.Inventory;
using Astralware.Game.Planets;
using Astralware.Game.Prototype;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Astralware.Game.Tests
{
    /// <summary>Verificación de la etapa 6 en Unity: abrir el inventario y las cajas, arrastrar, tirar y levantar.</summary>
    public sealed class InventoryTests
    {
        private Scene _scene;
        private InventoryTestScene? _world;
        private PanelSettings? _panel;
        private RenderTexture? _display;

        private PlanetaryCharacter Player => _world!.Bases.World.Player;

        private PlayerStorage Storage => _world!.Storage;

        private InventoryScreen Screen => _world!.Screen;

        private GridInventory Items => Storage.Inventory.Items;

        private StorageBox Box => _world!.Boxes[2];

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _scene = SceneManager.CreateScene("Etapa6_Test_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(_scene);
            _world = InventoryTestWorld.Build(new RockyPlanetWorldSettings
            {
                PlanetMaterial = SphereTestWorld.DefaultMaterial(),
                WithPlayerControls = false,
            }, null, Load<GameObject>("Ship/NaveBasica.prefab"), Load<GameObject>("Base/BaseT1.prefab"),
                Load<InventoryArt>("Inventory/InventoryArt.asset"));
            yield return new WaitForSeconds(0.5f);
            UseMockupResolution();
            yield return Frames();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.UnloadSceneAsync(_scene);
            UnityEngine.Object.Destroy(_panel);
            UnityEngine.Object.Destroy(_display);
        }

        [UnityTest]
        public IEnumerator Abre_sin_caja_con_mochila_y_carga()
        {
            Assert.That(Screen.Root.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Storage.Toggle();
            yield return Frames();

            Assert.That(Screen.Root.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Player.InterfaceOpen, Is.True);
            Assert.That(Screen.BoxView, Is.Null);
            Assert.That(Screen.ItemsView.worldBound.width, Is.EqualTo(8 * GridView.Cell).Within(1f));
            Assert.That(Screen.ItemsView.worldBound.height, Is.EqualTo(3 * GridView.Cell).Within(1f));
            Assert.That(Screen.Slots.Count, Is.EqualTo(8));

            Screen.SelectTab(true);
            yield return Frames();
            Assert.That(Screen.CargoView.worldBound.width, Is.EqualTo(3 * GridView.Cell).Within(1f));
            Assert.That(Storage.Inventory.Cargo.Stacks, Is.Empty);

            Storage.Toggle();
            yield return Frames();
            Assert.That(Screen.Root.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(Player.InterfaceOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator Arrastrar_mueve_combina_y_rechaza_lo_que_no_entra()
        {
            Storage.Toggle();
            yield return Frames();

            var ammo = Stack("ammo");
            yield return DragTo(Screen.ItemsView, ammo, Center(Screen.ItemsView, 7, 2));
            Assert.That(Items.Find(ammo.Id)!.Column, Is.EqualTo(7));
            Assert.That(Items.Find(ammo.Id)!.Row, Is.EqualTo(2));

            // Dos pilas de hierro, de 1000 y 640: al juntarlas, una queda llena y la otra con el resto.
            var iron = Items.Stacks.Where(s => s.Item.Id == "iron").OrderBy(s => s.Units).ToArray();
            Assert.That(iron.Select(s => s.Units), Is.EqualTo(new[] { 640, 1000 }));
            yield return DragTo(Screen.ItemsView, iron[1], Center(Screen.ItemsView, iron[0].Column, iron[0].Row));
            Assert.That(Items.Find(iron[0].Id)!.Units, Is.EqualTo(1000));
            Assert.That(Items.Find(iron[1].Id)!.Units, Is.EqualTo(640));

            var pistol = Stack("pistol");
            yield return DragTo(Screen.ItemsView, pistol, Center(Screen.ItemsView, iron[0].Column, iron[0].Row));
            Assert.That(Items.Find(pistol.Id)!.Column, Is.EqualTo(pistol.Column), "Sobre celdas ocupadas no se mueve");
            Assert.That(Screen.Message, Is.EqualTo("Esas celdas están ocupadas."));
        }

        [UnityTest]
        public IEnumerator La_carga_no_acepta_objetos()
        {
            Storage.Toggle();
            yield return Frames();
            var ammo = Stack("ammo");
            Screen.BeginDrag(Screen.ItemsView, ammo.Id, Center(Screen.ItemsView, ammo.Column, ammo.Row));
            Screen.SelectTab(true);
            yield return Frames();
            Screen.DragTo(Screen.CargoView.worldBound.center);
            Screen.EndDrag(Screen.CargoView.worldBound.center, false);
            Assert.That(Storage.Inventory.Cargo.Stacks, Is.Empty);
            Assert.That(Items.UnitsOf("ammo"), Is.EqualTo(250));
            Assert.That(Screen.Message, Is.EqualTo("La carga es solo para minerales en bruto."));
        }

        [UnityTest]
        public IEnumerator Tirar_al_suelo_deja_un_objeto_que_se_levanta()
        {
            Storage.Toggle();
            yield return Frames();
            yield return DragTo(Screen.ItemsView, Stack("copper"), new Vector2(20f, 20f));
            Assert.That(Items.UnitsOf("copper"), Is.Zero);
            Assert.That(Storage.Ground, Has.Count.EqualTo(1));
            var item = Storage.Ground[0];
            Assert.That(Vector3.Distance(item.transform.position, Player.transform.position), Is.LessThan(1.5f));
            Storage.Close();

            yield return LookAt(item.transform.position);
            Assert.That(Storage.FindGroundItem(), Is.EqualTo(item));
            Assert.That(Storage.Interact(), Is.True);
            yield return new WaitForSeconds(0.1f);
            Assert.That(Items.UnitsOf("copper"), Is.EqualTo(1000));
            Assert.That(Storage.Ground, Is.Empty);
        }

        [UnityTest]
        public IEnumerator Abrir_una_caja_depositar_y_pasar_con_shift()
        {
            yield return OpenBox();
            Assert.That(Screen.BoxView!.worldBound.height, Is.EqualTo(12 * GridView.Cell).Within(1f));

            var rifle = Box.Contents.Stacks.Single(s => s.Item.Id == "rifle");
            var point = Center(Screen.BoxView, rifle.Column, rifle.Row);
            Items.TransferAll(Box.Contents);
            yield return Frames();
            Assert.That(Items.Stacks, Is.Empty);
            Screen.BeginDrag(Screen.BoxView, rifle.Id, point);
            Screen.EndDrag(point, true);
            Assert.That(Items.UnitsOf("rifle"), Is.EqualTo(1));

            var miner = Box.Contents.Stacks.Single(s => s.Item.Id == "miner");
            yield return DragTo(Screen.BoxView, miner, Center(Screen.ItemsView, 5, 0));
            Assert.That(Items.UnitsOf("miner"), Is.EqualTo(1), "Un 3×3 entra en las celdas libres de la derecha");
        }

        [UnityTest]
        public IEnumerator La_caja_se_cierra_al_alejarse()
        {
            yield return OpenBox();
            var away = Player.Planet!.transform.InverseTransformPoint(_world!.Bases.Home.transform.TransformPoint(new Vector3(-3f, 0f, -8f)));
            Player.ExitShip(Player.Planet, away.ToDouble(), _world.Bases.Home.transform.forward.ToDouble());
            yield return new WaitForSeconds(0.2f);
            Assert.That(Storage.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator Asignar_a_la_barra_rapida()
        {
            Storage.Toggle();
            yield return Frames();
            yield return DragTo(Screen.ItemsView, Stack("iron"), Screen.Slots[5].worldBound.center);
            Assert.That(Storage.Inventory.Quickbar.Slots[5], Is.EqualTo("iron"));
            Assert.That(Items.UnitsOf("iron"), Is.EqualTo(1640), "Es un acceso directo: no mueve nada");
        }

        private static T Load<T>(string name) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>("Assets/Astralware/Art/" + name);

        // Las medidas se redondean a píxeles de la pantalla. La de los tests puede ser chica (640×480), donde un píxel son 3 unidades de la
        // maqueta: se dibuja en 1920×1080, la medida de la maqueta.
        private void UseMockupResolution()
        {
            var document = Screen.GetComponent<UIDocument>();
            _display = new RenderTexture(1920, 1080, 24);
            _panel = UnityEngine.Object.Instantiate(document.panelSettings);
            _panel.targetTexture = _display;
            document.panelSettings = _panel;
        }

        // La disposición de los elementos se calcula recién al dibujar el cuadro.
        private static IEnumerator Frames()
        {
            yield return null;
            yield return null;
            yield return null;
        }

        private ItemStack Stack(string id) => Items.Stacks.First(s => s.Item.Id == id);

        private static Vector2 Center(GridView view, int column, int row) =>
            view.LocalToWorld(new Vector2(column + 0.5f, row + 0.5f) * GridView.Cell);

        private IEnumerator DragTo(GridView from, ItemStack stack, Vector2 to)
        {
            Screen.BeginDrag(from, stack.Id, Center(from, stack.Column, stack.Row));
            Screen.DragTo(to);
            yield return null;
            Screen.EndDrag(to, false);
            yield return null;
        }

        private IEnumerator OpenBox()
        {
            // Frente a la caja, a un paso.
            var home = _world!.Bases.Home.transform;
            var center = Box.GetComponent<BoxCollider>().bounds.center;
            var place = home.InverseTransformPoint(center);
            var feet = home.TransformPoint(new Vector3(place.x - 2f, 0f, place.z)) - Player.Planet!.transform.position;
            Player.ExitShip(Player.Planet, feet.ToDouble(), home.right.ToDouble());
            yield return new WaitForSeconds(0.2f);
            yield return LookAt(center);
            Assert.That(Storage.FindBox(), Is.EqualTo(Box));
            Assert.That(Storage.Interact(), Is.True);
            yield return Frames();
            Assert.That(Storage.OpenBox, Is.EqualTo(Box));
        }

        private IEnumerator LookAt(Vector3 point)
        {
            var eyes = Player.CameraPivot!;
            for (var i = 0; i < 3; i++)
            {
                var to = point - eyes.position;
                var flat = Vector3.ProjectOnPlane(to, Player.transform.up);
                var yaw = Vector3.SignedAngle(Player.transform.forward, flat, Player.transform.up);
                var pitch = Vector3.SignedAngle(eyes.forward, Quaternion.AngleAxis(-yaw, Player.transform.up) * to, Player.transform.right);

                // La sensibilidad por defecto es 0,1: 10 unidades = 1 grado. Hacia abajo es negativo.
                Player.SetInput(Vector2.zero, new Vector2(yaw, -pitch) * 10f, false, false, false);
                yield return new WaitForFixedUpdate();
                yield return null;
            }

            Player.SetInput(Vector2.zero, Vector2.zero, false, false, false);
        }
    }
}
