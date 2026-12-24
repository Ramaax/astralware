#nullable enable

using System.Collections.Generic;
using System.Linq;
using Astralware.Core.Inventory;
using Astralware.Game.Prototype;
using UnityEngine;
using UnityEngine.UIElements;

namespace Astralware.Game.Inventory
{
    /// <summary>
    /// Pantalla del inventario según la maqueta aprobada por rama (DECISIONS #023): caja a la izquierda, Mochila y Carga al centro,
    /// personaje y hueco de mochila a la derecha y barra rápida abajo.
    /// Arrastrar mueve, combina, asigna a la barra o tira al suelo; Shift+clic pasa entre la caja y el jugador; clic derecho divide.
    /// </summary>
    [RequireComponent(typeof(PlayerStorage))]
    [DefaultExecutionOrder(50)] // Después de que el personaje y su inventario arrancaron.
    public sealed class InventoryScreen : MonoBehaviour
    {
        private const float DragThreshold = 6f;
        private const float MessageSeconds = 5f;

        [SerializeField] private InventoryArt? art;

        private readonly List<VisualElement> _panels = new List<VisualElement>();
        private readonly List<VisualElement> _slots = new List<VisualElement>();
        private PlayerStorage? _storage;
        private PlanetaryCharacter? _character;
        private VisualElement? _root;
        private VisualElement? _boxSlot;
        private VisualElement? _itemsPage;
        private VisualElement? _cargoPage;
        private Button? _itemsTab;
        private Button? _cargoTab;
        private Button? _depositAll;
        private VisualElement? _ghost;
        private Image? _ghostImage;
        private Label? _ghostHint;
        private Label? _message;
        private Label? _plates;
        private VisualElement? _plateIcons;
        private Label? _boxCells;
        private GridView? _items;
        private GridView? _cargo;
        private GridView? _box;
        private StorageBox? _shownBox;
        private float _messageUntil;
        private Drag? _drag;

        /// <summary>Si se ve la pestaña Carga.</summary>
        public bool CargoSelected { get; private set; }

        /// <summary>Último aviso, o vacío.</summary>
        public string Message => _message?.text ?? string.Empty;

        /// <summary>Cuadrícula de la pestaña Mochila.</summary>
        public GridView ItemsView => _items!;

        /// <summary>Hueco de la Carga.</summary>
        public GridView CargoView => _cargo!;

        /// <summary>Cuadrícula de la caja abierta, o null.</summary>
        public GridView? BoxView => _box;

        /// <summary>Raíz de la pantalla.</summary>
        public VisualElement Root => _root!;

        /// <summary>Accesos de la barra rápida.</summary>
        public IReadOnlyList<VisualElement> Slots => _slots;

        /// <summary>Configura las imágenes y estilos (constructor de escena).</summary>
        public void Configure(InventoryArt inventoryArt) => art = inventoryArt;

        /// <summary>Cambia de pestaña.</summary>
        public void SelectTab(bool cargo)
        {
            CargoSelected = cargo;
            Show(_itemsPage!, !cargo);
            Show(_cargoPage!, cargo);
            _itemsTab!.EnableInClassList("tab--selected", !cargo);
            _cargoTab!.EnableInClassList("tab--selected", cargo);
        }

        /// <summary>Empieza a arrastrar una pila desde un punto de la pantalla.</summary>
        public void BeginDrag(GridView from, int stackId, Vector2 position)
        {
            var stack = from.Grid.Find(stackId);
            if (stack == null)
            {
                return;
            }

            var corner = from.LocalToWorld(new Vector2(stack.Column, stack.Row) * GridView.Cell);
            _drag = new Drag(from, stack, position, position - corner);
        }

        /// <summary>Sigue el arrastre.</summary>
        public void DragTo(Vector2 position)
        {
            if (_drag == null || (!_drag.Moving && Vector2.Distance(position, _drag.Start) < DragThreshold))
            {
                return;
            }

            if (!_drag.Moving)
            {
                _drag.Moving = true;
                _drag.From.SetDragged(_drag.Stack.Id);
                _ghostImage!.image = art!.ImageOf(_drag.Stack.Item.Id);
                _ghost!.style.width = _drag.Stack.Item.Columns * GridView.Cell;
                _ghost.style.height = _drag.Stack.Item.Rows * GridView.Cell;
                Show(_ghost, true);
            }

            var corner = _root!.WorldToLocal(position - _drag.Grip);
            _ghost!.style.left = corner.x;
            _ghost.style.top = corner.y;
            HideMarks();
            var target = FindTarget(position);
            Show(_ghostHint!, target.Kind == TargetKind.Ground);
            if (target.Kind == TargetKind.Grid)
            {
                target.View!.ShowMark(target.Column, target.Row, target.Columns, target.Rows, target.Valid);
            }
            else if (target.Kind == TargetKind.Slot)
            {
                _slots[target.Slot].AddToClassList("slot--target");
            }
        }

        /// <summary>Suelta lo que se arrastra. Sin haberlo movido, con Shift lo pasa al otro contenedor.</summary>
        public void EndDrag(Vector2 position, bool shift)
        {
            var drag = _drag;
            if (drag == null)
            {
                return;
            }

            var target = drag.Moving ? FindTarget(position) : default;
            CancelDrag();
            Say(string.Empty);
            if (!drag.Moving)
            {
                if (shift)
                {
                    QuickTransfer(drag.From.Grid, drag.Stack);
                }

                return;
            }

            switch (target.Kind)
            {
                case TargetKind.Grid:
                    if (!drag.From.Grid.Move(drag.Stack.Id, target.View!.Grid, target.Column, target.Row) && !target.SamePlace)
                    {
                        Say(target.View.Grid.Accepts != drag.Stack.Item.Kind ? WrongPlace(target.View.Grid) : "Esas celdas están ocupadas.");
                    }

                    break;
                case TargetKind.Slot:
                    if (drag.Stack.Item.Kind == ItemKind.RawMineral)
                    {
                        Say("Un mineral en bruto no va en la barra rápida.");
                        break;
                    }

                    _storage!.Inventory.Quickbar.Assign(target.Slot, drag.Stack.Item.Id);
                    break;
                case TargetKind.Ground:
                    if (_storage!.Drop(drag.From.Grid, drag.Stack.Id) != null)
                    {
                        Say($"En el suelo: {Describe(drag.Stack)}. Desaparece en 20 minutos.");
                    }

                    break;
            }
        }

        /// <summary>Cancela el arrastre: todo queda como estaba.</summary>
        public void CancelDrag()
        {
            if (_drag == null)
            {
                return;
            }

            _drag.From.SetDragged(null);
            _drag = null;
            Show(_ghost!, false);
            HideMarks();
        }

        /// <summary>Separa la mitad de una pila en otra nueva.</summary>
        public void SplitHalf(GridInventory grid, int stackId)
        {
            var stack = grid.Find(stackId);
            if (stack != null && stack.Units > 1)
            {
                Say(grid.Split(stackId, stack.Units / 2) ? string.Empty : "Hace falta una celda libre para dividir.");
            }
        }

        private void Start()
        {
            _storage = GetComponent<PlayerStorage>();
            _character = GetComponent<PlanetaryCharacter>();
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = art!.Panel;
            Build(document.rootVisualElement);
            SelectTab(false);
        }

        private void Update()
        {
            var open = _storage!.IsOpen;
            Show(_root!, open);
            if (!open)
            {
                CancelDrag();
                Say(string.Empty);
                return;
            }

            if (_shownBox != _storage.OpenBox)
            {
                ShowBox(_storage.OpenBox);
            }

            _items!.Refresh();
            _cargo!.Refresh();
            _box?.Refresh();
            if (_box != null)
            {
                _boxCells!.text = $"{_box.Grid.UsedCells} / {_box.Grid.Columns * _box.Grid.Rows} celdas";
            }

            if (_drag != null)
            {
                // Lo que se arrastra pudo cambiar por otro lado.
                if (_drag.From.Grid.Find(_drag.Stack.Id) == null)
                {
                    CancelDrag();
                }
                else if (_drag.Moving)
                {
                    _drag.From.SetDragged(_drag.Stack.Id);
                }
            }

            RefreshQuickbar();
            if (Time.unscaledTime >= _messageUntil)
            {
                Say(string.Empty);
            }
        }

        private void Build(VisualElement documentRoot)
        {
            documentRoot.styleSheets.Add(art!.Styles);
            documentRoot.pickingMode = PickingMode.Ignore;
            _root = Element("screen", documentRoot);
            var stage = Element("stage", _root);
            var row = Element("row", stage);
            _boxSlot = Element("box-slot", row);
            BuildInventory(row);
            BuildCharacter(Element("column", row));
            BuildQuickbar(stage);
            _message = Text("message", string.Empty, stage);
            BuildGhost(_root);
            _root.RegisterCallback<PointerMoveEvent>(e => DragTo(e.position));
            _root.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.button == 0)
                {
                    EndDrag(e.position, e.shiftKey);
                    _root.ReleasePointer(e.pointerId);
                }
            });
            _root.RegisterCallback<PointerCaptureOutEvent>(_ => CancelDrag());
            Show(_root, false);
        }

        private void BuildInventory(VisualElement parent)
        {
            var panel = Panel("inventory", parent);
            var tabs = Element("tabs", panel);
            _itemsTab = Click("tab", "MOCHILA", tabs, () => SelectTab(false));
            _cargoTab = Click("tab", "CARGA", tabs, () => SelectTab(true));
            _itemsPage = Element("page", panel);
            _items = AddGrid(_storage!.Inventory.Items, _itemsPage, null);
            var actions = Element("actions", _itemsPage);
            Click("action", "Ordenar", actions, () => Sort(_storage.Inventory.Items));
            _depositAll = Click("action", "Depositar todo", actions, () => MoveAll(_storage.Inventory.Items, _storage.OpenBox?.Contents));
            Show(_depositAll, false);
            _cargoPage = Element("page", panel);
            _cargo = AddGrid(_storage.Inventory.Cargo, _cargoPage, art!.MineralShadow);
        }

        private void BuildCharacter(VisualElement parent)
        {
            var suit = Panel("suit", parent);
            var stand = Element("stand", suit);
            Element("disc", stand);
            Picture("character", art!.Suit, stand);
            var line = Element("plates", suit);
            Text("plates__title", "Placas", line);
            _plates = Text("plates__count", string.Empty, line);
            _plateIcons = Element("plates__icons", suit);

            var backpack = Panel("backpack", parent);
            Text("title", "MOCHILA", backpack);
            Picture("backpack__icon", art.BackpackShadow, Element("backpack__slot", backpack));
            ShowPlates();
        }

        // Los huecos de placa salen del traje. Todavía no se pueden poner placas, así que están vacíos.
        private void ShowPlates()
        {
            var slots = _character!.PlateSlots;
            _plates!.text = $"0 / {slots}";
            for (var i = 0; i < slots; i++)
            {
                Element("plate", _plateIcons!);
            }
        }

        private void BuildQuickbar(VisualElement parent)
        {
            var bar = Element("quickbar", parent);
            _panels.Add(bar);
            for (var i = 0; i < _storage!.Inventory.Quickbar.Slots.Count; i++)
            {
                var index = i;
                var slot = Element("slot", bar);
                Picture("slot__image", null, slot);
                Text("slot__key", (i + 1).ToString(), slot);
                Text("units", string.Empty, slot);
                slot.RegisterCallback<ClickEvent>(_ => _storage.Inventory.Quickbar.Clear(index));
                _slots.Add(slot);
            }
        }

        private void BuildGhost(VisualElement parent)
        {
            _ghost = Element("ghost", parent);
            _ghost.pickingMode = PickingMode.Ignore;
            _ghostImage = Picture("fill", null, _ghost);
            _ghostHint = Text("ghost__hint", "Tirar al suelo", _ghost);
            Show(_ghost, false);
        }

        private void ShowBox(StorageBox? box)
        {
            CancelDrag();
            _shownBox = box;
            _box = null;
            _panels.RemoveAll(p => p.parent == _boxSlot);
            _boxSlot!.Clear();
            Show(_depositAll!, box != null);
            if (box == null)
            {
                return;
            }

            var panel = Panel("box", _boxSlot);
            var header = Element("header", panel);
            Text("title", $"CAJA {box.Number}", header);
            _boxCells = Text("cells", string.Empty, header);
            _box = AddGrid(box.Contents, panel, null);
            var actions = Element("actions", panel);
            Click("action", "Ordenar", actions, () => Sort(box.Contents));
            Click("action", "Saquear todo", actions, () => MoveAll(box.Contents, _storage!.Inventory.Items));
        }

        private void RefreshQuickbar()
        {
            var inventory = _storage!.Inventory;
            for (var i = 0; i < _slots.Count; i++)
            {
                var id = inventory.Quickbar.Slots[i];
                var units = id == null ? 0 : inventory.Items.UnitsOf(id);
                var image = _slots[i].Q<Image>();
                image.image = id == null ? null : art!.ImageOf(id);
                image.EnableInClassList("slot__image--missing", units == 0);
                _slots[i].Q<Label>(className: "units").text = id != null && _storage.Catalog.Get(id).MaxStack > 1 ? units.ToString() : string.Empty;
            }
        }

        private void QuickTransfer(GridInventory from, ItemStack stack)
        {
            var box = _storage!.OpenBox?.Contents;
            var target = from != box ? box : stack.Item.Kind == ItemKind.RawMineral ? _storage.Inventory.Cargo : _storage.Inventory.Items;
            if (box == null || target == null)
            {
                return;
            }

            var moved = from.Transfer(stack.Id, target);
            if (moved == 0)
            {
                Say(target.Accepts != stack.Item.Kind ? WrongPlace(target) : NoRoom(stack.Item));
            }
            else if (moved < stack.Units)
            {
                Say("Pasó una parte. El resto no entra.");
            }
        }

        private void MoveAll(GridInventory from, GridInventory? to)
        {
            if (to == null)
            {
                return;
            }

            from.TransferAll(to);
            var left = from.Stacks.Count;
            Say(left == 0 ? string.Empty : left == 1 ? "1 objeto no entró." : $"{left} objetos no entraron.");
        }

        private void Sort(GridInventory grid) => Say(grid.Sort() ? string.Empty : "No hay una forma mejor de ordenarlo.");

        private Target FindTarget(Vector2 position)
        {
            foreach (var view in new[] { CargoSelected ? _cargo : _items, _box })
            {
                if (view != null && view.worldBound.Contains(position))
                {
                    return TargetIn(view, view.WorldToLocal(position));
                }
            }

            for (var i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].worldBound.Contains(position))
                {
                    return new Target { Kind = TargetKind.Slot, Slot = i };
                }
            }

            return new Target { Kind = _panels.Any(p => p.worldBound.Contains(position)) ? TargetKind.None : TargetKind.Ground };
        }

        private Target TargetIn(GridView view, Vector2 point)
        {
            var stack = _drag!.Stack;
            var grid = view.Grid;
            var under = new Vector2Int(
                Mathf.Clamp((int)(point.x / GridView.Cell), 0, grid.Columns - 1), Mathf.Clamp((int)(point.y / GridView.Cell), 0, grid.Rows - 1));
            var same = ReferenceEquals(grid, _drag.From.Grid);

            // Sobre otra pila del mismo material, la suma aunque el ratón no esté justo en la esquina.
            if (grid.Stacks.FirstOrDefault(s => Covers(s, under)) is { } other && other.Item.Id == stack.Item.Id
                && other.Units < other.Item.MaxStack && !(same && other.Id == stack.Id))
            {
                return new Target
                {
                    Kind = TargetKind.Grid, View = view, Column = other.Column, Row = other.Row, Columns = other.Item.Columns, Rows = other.Item.Rows,
                    Valid = true,
                };
            }

            var corner = (point - _drag.Grip) / GridView.Cell;
            var column = Mathf.Clamp(Mathf.RoundToInt(corner.x), 0, Mathf.Max(0, grid.Columns - stack.Item.Columns));
            var row = Mathf.Clamp(Mathf.RoundToInt(corner.y), 0, Mathf.Max(0, grid.Rows - stack.Item.Rows));
            return new Target
            {
                Kind = TargetKind.Grid, View = view, Column = column, Row = row, Columns = stack.Item.Columns, Rows = stack.Item.Rows,
                Valid = grid.Fits(stack.Item, column, row, same ? stack.Id : 0),
                SamePlace = same && column == stack.Column && row == stack.Row,
            };
        }

        private static bool Covers(ItemStack stack, Vector2Int cell) =>
            cell.x >= stack.Column && cell.x < stack.Column + stack.Item.Columns && cell.y >= stack.Row && cell.y < stack.Row + stack.Item.Rows;

        private string Describe(ItemStack stack) => _storage!.Catalog.NameOf(stack.Item.Id) + (stack.Units > 1 ? $" ×{stack.Units}" : string.Empty);

        private string NoRoom(ItemDefinition item) => item.Columns * item.Rows > 1
            ? $"{_storage!.Catalog.NameOf(item.Id)} necesita {item.Columns}×{item.Rows} celdas juntas."
            : "No queda espacio.";

        private static string WrongPlace(GridInventory target) => target.Accepts == ItemKind.RawMineral
            ? "La carga es solo para minerales en bruto."
            : "Los minerales en bruto van en la carga.";

        private void Say(string text)
        {
            if (text.Length > 0)
            {
                _messageUntil = Time.unscaledTime + MessageSeconds;
            }

            _message!.text = text;
            Show(_message, text.Length > 0);
        }

        private void HideMarks()
        {
            _items!.HideMark();
            _cargo!.HideMark();
            _box?.HideMark();
            foreach (var slot in _slots)
            {
                slot.RemoveFromClassList("slot--target");
            }
        }

        private GridView AddGrid(GridInventory grid, VisualElement parent, Texture2D? emptyShadow)
        {
            var view = new GridView(grid, art!.ImageOf, emptyShadow);
            view.StackPressed += (from, id, e) =>
            {
                if (e.button == 0)
                {
                    BeginDrag(from, id, e.position);
                    _root!.CapturePointer(e.pointerId);
                }
                else if (e.button == 1 && _drag == null)
                {
                    SplitHalf(from.Grid, id);
                }
            };
            parent.Add(view);
            return view;
        }

        private VisualElement Panel(string className, VisualElement parent)
        {
            var panel = Element("panel", parent);
            panel.AddToClassList("panel--" + className);
            _panels.Add(panel);
            return panel;
        }

        private static VisualElement Element(string className, VisualElement parent)
        {
            var element = new VisualElement();
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        private static Label Text(string className, string text, VisualElement parent)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        private static Image Picture(string className, Texture2D? texture, VisualElement parent)
        {
            var image = new Image { image = texture, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            image.AddToClassList(className);
            parent.Add(image);
            return image;
        }

        private static Button Click(string className, string text, VisualElement parent, System.Action action)
        {
            // Sin foco: si no, Espacio o Enter volverían a apretar el último botón.
            var button = new Button(action) { text = text, focusable = false };
            button.AddToClassList(className);
            parent.Add(button);
            return button;
        }

        private static void Show(VisualElement element, bool visible) => element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        private enum TargetKind
        {
            None,
            Grid,
            Slot,
            Ground,
        }

        private struct Target
        {
            public TargetKind Kind;
            public GridView? View;
            public int Column;
            public int Row;
            public int Columns;
            public int Rows;
            public int Slot;
            public bool Valid;
            public bool SamePlace;
        }

        private sealed class Drag
        {
            public Drag(GridView from, ItemStack stack, Vector2 start, Vector2 grip)
            {
                From = from;
                Stack = stack;
                Start = start;
                Grip = grip;
            }

            public GridView From { get; }

            public ItemStack Stack { get; }

            public Vector2 Start { get; }

            // Del borde de la pila al ratón.
            public Vector2 Grip { get; }

            public bool Moving { get; set; }
        }
    }
}
