#nullable enable

using System;
using System.Collections.Generic;

namespace Astralware.Core.Mining
{
    /// <summary>Cantidad de un material.</summary>
    public readonly struct MaterialAmount
    {
        /// <summary>Crea la cantidad.</summary>
        public MaterialAmount(string material, int units)
        {
            Material = material;
            Units = units;
        }

        /// <summary>Material.</summary>
        public string Material { get; }

        /// <summary>Unidades.</summary>
        public int Units { get; }
    }

    /// <summary>
    /// Material extraído que lleva el jugador. Solo guarda cantidades: cada material ocupa celdas de 1×1 y se apila según su
    /// tier (GDD §8), así que alcanza con contar celdas. La etapa 6 lo reemplaza por el inventario en cuadrícula.
    /// </summary>
    public sealed class MinedLoad
    {
        private readonly List<MaterialAmount> _items = new List<MaterialAmount>();
        private readonly Dictionary<string, int> _stackSizes = new Dictionary<string, int>();

        /// <summary>Crea una carga vacía con una cantidad de celdas.</summary>
        public MinedLoad(int cells)
        {
            if (cells <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cells), cells, "Debe tener al menos una celda.");
            }

            Cells = cells;
        }

        /// <summary>Celdas en total.</summary>
        public int Cells { get; }

        /// <summary>Materiales, en el orden en que se consiguieron.</summary>
        public IReadOnlyList<MaterialAmount> Items => _items;

        /// <summary>Cambia cada vez que cambia el contenido.</summary>
        public int Version { get; private set; }

        /// <summary>Celdas ocupadas.</summary>
        public int UsedCells
        {
            get
            {
                var used = 0;
                foreach (var item in _items)
                {
                    used += CellsFor(item.Units, _stackSizes[item.Material]);
                }

                return used;
            }
        }

        /// <summary>Unidades entre todos los materiales.</summary>
        public int TotalUnits
        {
            get
            {
                var total = 0;
                foreach (var item in _items)
                {
                    total += item.Units;
                }

                return total;
            }
        }

        /// <summary>Unidades de un material.</summary>
        public int UnitsOf(string material)
        {
            var index = IndexOf(material);
            return index < 0 ? 0 : _items[index].Units;
        }

        /// <summary>Agrega lo que entre y devuelve cuánto entró.</summary>
        public int Add(string material, int stackSize, int units)
        {
            if (stackSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stackSize), stackSize, "Debe ser mayor que cero.");
            }

            if (units < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(units), units, "No puede ser negativo.");
            }

            var index = IndexOf(material);
            var current = index < 0 ? 0 : _items[index].Units;
            var room = (Cells - UsedCells + CellsFor(current, stackSize)) * (long)stackSize - current;
            var added = (int)Math.Min(units, room);
            if (added <= 0)
            {
                return 0;
            }

            _stackSizes[material] = stackSize;
            var item = new MaterialAmount(material, current + added);
            if (index < 0)
            {
                _items.Add(item);
            }
            else
            {
                _items[index] = item;
            }

            Version++;
            return added;
        }

        /// <summary>Vacía la carga.</summary>
        public void Clear()
        {
            _items.Clear();
            Version++;
        }

        private int IndexOf(string material) => _items.FindIndex(i => i.Material == material);

        private static int CellsFor(int units, int stackSize) => (units + stackSize - 1) / stackSize;
    }
}
