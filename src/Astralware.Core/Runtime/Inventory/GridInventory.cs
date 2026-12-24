#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Astralware.Core.Data;

namespace Astralware.Core.Inventory
{
    /// <summary>
    /// Contenedor en cuadrícula de orientación fija, sin rotación ni peso (GDD §8): inventario personal, Carga o caja de base.
    /// Una operación rechazada no cambia nada, y las unidades nunca se crean ni se pierden al mover.
    /// </summary>
    public sealed class GridInventory
    {
        private readonly List<ItemStack> _stacks = new List<ItemStack>();
        private int _nextId = 1;

        /// <summary>Crea un contenedor vacío que admite una sola clase de ítem.</summary>
        public GridInventory(int columns, int rows, ItemKind accepts = ItemKind.Standard)
        {
            if (columns <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), columns, "Debe ser mayor que cero.");
            }

            if (rows <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rows), rows, "Debe ser mayor que cero.");
            }

            Columns = columns;
            Rows = rows;
            Accepts = accepts;
        }

        /// <summary>Columnas.</summary>
        public int Columns { get; }

        /// <summary>Filas.</summary>
        public int Rows { get; }

        /// <summary>Clase de ítem que admite.</summary>
        public ItemKind Accepts { get; }

        /// <summary>Pilas colocadas.</summary>
        public IReadOnlyList<ItemStack> Stacks => _stacks;

        /// <summary>Cambia cada vez que cambia el contenido.</summary>
        public int Version { get; private set; }

        /// <summary>Celdas ocupadas.</summary>
        public int UsedCells => _stacks.Sum(s => s.Item.Columns * s.Item.Rows);

        /// <summary>Inventario personal sin mochila equipada (DECISIONS #022).</summary>
        public static GridInventory Personal(StorageData data) => new GridInventory(data.PersonalColumns, data.PersonalRows);

        /// <summary>Carga sin mochila equipada: solo minerales en bruto (DECISIONS #021).</summary>
        public static GridInventory Cargo(StorageData data) =>
            new GridInventory(data.CargoColumns, data.CargoRows, ItemKind.RawMineral);

        /// <summary>Caja integrada de base (DECISIONS #022).</summary>
        public static GridInventory BaseBox(StorageData data) => new GridInventory(data.BaseBoxColumns, data.BaseBoxRows);

        /// <summary>Pila por identificador, o null si no está.</summary>
        public ItemStack? Find(int stackId) => _stacks.Find(s => s.Id == stackId);

        /// <summary>Unidades de un ítem entre todas sus pilas.</summary>
        public int UnitsOf(string itemId) => _stacks.Where(s => s.Item.Id == itemId).Sum(s => s.Units);

        /// <summary>Agrega lo que entre, primero a las pilas empezadas, y devuelve cuánto entró.</summary>
        public int Add(ItemDefinition item, int units)
        {
            if (units < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(units), units, "No puede ser negativo.");
            }

            if (item.Kind != Accepts)
            {
                return 0;
            }

            var left = units;
            for (var i = 0; i < _stacks.Count && left > 0; i++)
            {
                if (_stacks[i].Item.Id == item.Id)
                {
                    left -= Fill(_stacks[i], left);
                }
            }

            while (left > 0 && FindSpace(item, out var column, out var row))
            {
                var placed = Math.Min(left, item.MaxStack);
                Place(item, placed, column, row);
                left -= placed;
            }

            return units - left;
        }

        /// <summary>Saca unidades de una pila y devuelve cuántas salieron.</summary>
        public int Remove(int stackId, int units)
        {
            if (units < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(units), units, "No puede ser negativo.");
            }

            var stack = Find(stackId);
            if (stack == null || units == 0)
            {
                return 0;
            }

            var removed = Math.Min(units, stack.Units);
            SetUnits(stack, stack.Units - removed);
            return removed;
        }

        /// <summary>
        /// Arrastra una pila a una celda de este contenedor o de otro. Sobre una pila del mismo ítem las combina, y lo que no
        /// entra queda en su lugar. Devuelve si algo se movió.
        /// </summary>
        public bool Move(int stackId, GridInventory target, int column, int row)
        {
            var stack = Find(stackId);
            if (stack == null || stack.Item.Kind != target.Accepts)
            {
                return false;
            }

            var sameGrid = ReferenceEquals(this, target);
            if (target.IsFree(stack.Item, column, row, sameGrid ? stackId : 0))
            {
                if (!sameGrid)
                {
                    _stacks.Remove(stack);
                    Version++;
                    target.Place(stack.Item, stack.Units, column, row);
                }
                else if (stack.Column != column || stack.Row != row)
                {
                    Replace(stack, stack.Units, column, row);
                }
                else
                {
                    return false;
                }

                return true;
            }

            var other = target._stacks.Find(s => s.Overlaps(column, row, 1, 1));
            if (other == null || ReferenceEquals(other, stack) || other.Item.Id != stack.Item.Id)
            {
                return false;
            }

            var moved = target.Fill(other, stack.Units);
            Remove(stackId, moved);
            return moved > 0;
        }

        /// <summary>Pasa una pila a otro contenedor, donde entre (Shift+clic). Devuelve las unidades que pasaron.</summary>
        public int Transfer(int stackId, GridInventory target)
        {
            var stack = Find(stackId);
            if (stack == null || ReferenceEquals(this, target))
            {
                return 0;
            }

            var moved = target.Add(stack.Item, stack.Units);
            Remove(stackId, moved);
            return moved;
        }

        /// <summary>Pasa todo lo que entre a otro contenedor (depositar o saquear todo). Devuelve las unidades que pasaron.</summary>
        public int TransferAll(GridInventory target) => _stacks.ToArray().Sum(s => Transfer(s.Id, target));

        /// <summary>Separa unidades de una pila en otra nueva, en el primer lugar libre. Devuelve si se pudo.</summary>
        public bool Split(int stackId, int units)
        {
            var stack = Find(stackId);
            if (stack == null || units <= 0 || units >= stack.Units || !FindSpace(stack.Item, out var column, out var row))
            {
                return false;
            }

            SetUnits(stack, stack.Units - units);
            Place(stack.Item, units, column, row);
            return true;
        }

        /// <summary>
        /// Junta las pilas del mismo ítem y las acomoda desde arriba a la izquierda, primero las más grandes. Si acomodadas así no
        /// entraran, no cambia nada. Devuelve si quedó ordenado.
        /// </summary>
        public bool Sort()
        {
            var sorted = new GridInventory(Columns, Rows, Accepts);
            var items = _stacks
                .GroupBy(s => s.Item.Id)
                .Select(g => (g.First().Item, Units: g.Sum(s => s.Units)))
                .OrderByDescending(g => g.Item.Columns * g.Item.Rows)
                .ThenByDescending(g => g.Item.Rows)
                .ThenBy(g => g.Item.Id, StringComparer.Ordinal);
            foreach (var (item, units) in items)
            {
                if (sorted.Add(item, units) != units)
                {
                    return false;
                }
            }

            _stacks.Clear();
            foreach (var stack in sorted._stacks)
            {
                Place(stack.Item, stack.Units, stack.Column, stack.Row);
            }

            Version++;
            return true;
        }

        /// <summary>
        /// Si el ítem entra con su esquina superior izquierda en esa celda: hacen falta todas sus celdas libres. No cuenta las que
        /// ocupa <paramref name="movingStackId"/>, la pila que se está moviendo.
        /// </summary>
        public bool Fits(ItemDefinition item, int column, int row, int movingStackId = 0) =>
            item.Kind == Accepts && IsFree(item, column, row, movingStackId);

        private bool IsFree(ItemDefinition item, int column, int row, int ignoredStackId) =>
            column >= 0 && row >= 0 && column <= Columns - item.Columns && row <= Rows - item.Rows
            && !_stacks.Exists(s => s.Id != ignoredStackId && s.Overlaps(column, row, item.Columns, item.Rows));

        private bool FindSpace(ItemDefinition item, out int column, out int row)
        {
            for (row = 0; row <= Rows - item.Rows; row++)
            {
                for (column = 0; column <= Columns - item.Columns; column++)
                {
                    if (IsFree(item, column, row, 0))
                    {
                        return true;
                    }
                }
            }

            column = -1;
            row = -1;
            return false;
        }

        private void Place(ItemDefinition item, int units, int column, int row)
        {
            _stacks.Add(new ItemStack(_nextId++, item, units, column, row));
            Version++;
        }

        private int Fill(ItemStack stack, int units)
        {
            var added = Math.Min(units, stack.Item.MaxStack - stack.Units);
            if (added > 0)
            {
                SetUnits(stack, stack.Units + added);
            }

            return added;
        }

        private void SetUnits(ItemStack stack, int units)
        {
            if (units == 0)
            {
                _stacks.Remove(stack);
                Version++;
            }
            else
            {
                Replace(stack, units, stack.Column, stack.Row);
            }
        }

        private void Replace(ItemStack stack, int units, int column, int row)
        {
            _stacks[_stacks.IndexOf(stack)] = new ItemStack(stack.Id, stack.Item, units, column, row);
            Version++;
        }
    }
}
