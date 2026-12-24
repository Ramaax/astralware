#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Inventory;
using UnityEngine;
using UnityEngine.UIElements;

namespace Astralware.Game.Inventory
{
    /// <summary>Dibujo de un contenedor en cuadrícula. Solo presenta: mover lo decide <see cref="InventoryScreen"/>.</summary>
    public sealed class GridView : VisualElement
    {
        /// <summary>Lado de una celda, en píxeles de 1920×1080.</summary>
        public const float Cell = 62f;

        private readonly VisualElement _items = new VisualElement();
        private readonly VisualElement _mark = new VisualElement();
        private readonly Dictionary<int, VisualElement> _views = new Dictionary<int, VisualElement>();
        private readonly Func<string, Texture2D?> _imageOf;
        private int _version = -1;

        /// <summary>
        /// Crea el dibujo. Con <paramref name="emptyShadow"/> no se ven los cuadros, sino un solo hueco con esa sombra (la Carga,
        /// DECISIONS #023).
        /// </summary>
        public GridView(GridInventory grid, Func<string, Texture2D?> imageOf, Texture2D? emptyShadow = null)
        {
            Grid = grid;
            _imageOf = imageOf;
            AddToClassList("grid");
            style.width = grid.Columns * Cell;
            style.height = grid.Rows * Cell;
            if (emptyShadow != null)
            {
                AddToClassList("grid--plain");
                Add(new Image { image = emptyShadow, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore });
                this.Q<Image>().AddToClassList("shadow");
            }
            else
            {
                generateVisualContent += DrawLines;
            }

            _items.pickingMode = PickingMode.Ignore;
            _items.AddToClassList("fill");
            Add(_items);
            _mark.pickingMode = PickingMode.Ignore;
            _mark.AddToClassList("mark");
            _mark.style.display = DisplayStyle.None;
            Add(_mark);
        }

        /// <summary>Contenedor.</summary>
        public GridInventory Grid { get; }

        /// <summary>Se apretó un botón del ratón sobre una pila.</summary>
        public event Action<GridView, int, PointerDownEvent>? StackPressed;

        /// <summary>Vuelve a dibujar si el contenido cambió.</summary>
        public void Refresh()
        {
            if (_version == Grid.Version)
            {
                return;
            }

            _version = Grid.Version;
            _items.Clear();
            _views.Clear();
            var shadow = this.Q<Image>(className: "shadow");
            if (shadow != null)
            {
                shadow.style.display = Grid.Stacks.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }

            foreach (var stack in Grid.Stacks)
            {
                var view = CreateItem(stack);
                _views.Add(stack.Id, view);
                _items.Add(view);
            }
        }

        /// <summary>Atenúa la pila que se está arrastrando. Null: ninguna.</summary>
        public void SetDragged(int? stackId)
        {
            foreach (var pair in _views)
            {
                pair.Value.EnableInClassList("item--dragged", pair.Key == stackId);
            }
        }

        /// <summary>Marca las celdas donde caería lo que se arrastra.</summary>
        public void ShowMark(int column, int row, int columns, int rows, bool valid)
        {
            _mark.style.display = DisplayStyle.Flex;
            _mark.style.left = column * Cell;
            _mark.style.top = row * Cell;
            _mark.style.width = columns * Cell;
            _mark.style.height = rows * Cell;
            _mark.EnableInClassList("mark--invalid", !valid);
        }

        /// <summary>Saca la marca.</summary>
        public void HideMark() => _mark.style.display = DisplayStyle.None;

        private VisualElement CreateItem(ItemStack stack)
        {
            var view = new VisualElement();
            view.AddToClassList("item");
            view.style.left = stack.Column * Cell + 2f;
            view.style.top = stack.Row * Cell + 2f;
            view.style.width = stack.Item.Columns * Cell - 3f;
            view.style.height = stack.Item.Rows * Cell - 3f;
            var image = new Image { image = _imageOf(stack.Item.Id), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            image.AddToClassList("item__image");
            view.Add(image);
            if (stack.Item.MaxStack > 1)
            {
                var units = new Label(stack.Units.ToString()) { pickingMode = PickingMode.Ignore };
                units.AddToClassList("units");
                view.Add(units);
            }

            var id = stack.Id;
            view.RegisterCallback<PointerDownEvent>(e => StackPressed?.Invoke(this, id, e));
            return view;
        }

        private void DrawLines(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            painter.strokeColor = new Color32(0x3b, 0x5b, 0x9e, 0xff);
            painter.lineWidth = 2f;
            var width = Grid.Columns * Cell;
            var height = Grid.Rows * Cell;
            painter.BeginPath();
            for (var column = 0; column <= Grid.Columns; column++)
            {
                var x = Mathf.Clamp(column * Cell, 1f, width - 1f);
                painter.MoveTo(new Vector2(x, 0f));
                painter.LineTo(new Vector2(x, height));
            }

            for (var row = 0; row <= Grid.Rows; row++)
            {
                var y = Mathf.Clamp(row * Cell, 1f, height - 1f);
                painter.MoveTo(new Vector2(0f, y));
                painter.LineTo(new Vector2(width, y));
            }

            painter.Stroke();
        }
    }
}
