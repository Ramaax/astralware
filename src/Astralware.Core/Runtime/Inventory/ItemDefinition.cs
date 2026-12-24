#nullable enable

using System;

namespace Astralware.Core.Inventory
{
    /// <summary>Qué clase de contenedor admite un ítem.</summary>
    public enum ItemKind
    {
        /// <summary>Va en el inventario y en las cajas.</summary>
        Standard,

        /// <summary>Mineral en bruto: una roca entera que solo va en la Carga (DECISIONS #021).</summary>
        RawMineral,
    }

    /// <summary>Lo que el inventario necesita saber de un ítem: tamaño en celdas y límite de pila (GDD §8).</summary>
    public sealed class ItemDefinition
    {
        /// <summary>Crea la definición.</summary>
        public ItemDefinition(string id, int columns, int rows, int maxStack, ItemKind kind = ItemKind.Standard)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("El ítem necesita un identificador.", nameof(id));
            }

            Id = id;
            Columns = Positive(columns, nameof(columns));
            Rows = Positive(rows, nameof(rows));
            MaxStack = Positive(maxStack, nameof(maxStack));
            Kind = kind;
        }

        /// <summary>Identificador único. Dos definiciones con el mismo identificador son el mismo ítem.</summary>
        public string Id { get; }

        /// <summary>Ancho en celdas. La orientación es fija.</summary>
        public int Columns { get; }

        /// <summary>Alto en celdas.</summary>
        public int Rows { get; }

        /// <summary>Unidades máximas por pila.</summary>
        public int MaxStack { get; }

        /// <summary>Clase de contenedor que lo admite.</summary>
        public ItemKind Kind { get; }

        private static int Positive(int value, string name) =>
            value > 0 ? value : throw new ArgumentOutOfRangeException(name, value, "Debe ser mayor que cero.");
    }

    /// <summary>Una pila colocada en la cuadrícula. No cambia: cada operación la reemplaza.</summary>
    public sealed class ItemStack
    {
        internal ItemStack(int id, ItemDefinition item, int units, int column, int row)
        {
            Id = id;
            Item = item;
            Units = units;
            Column = column;
            Row = row;
        }

        /// <summary>Identificador dentro de su contenedor. Cambia al pasar a otro.</summary>
        public int Id { get; }

        /// <summary>Ítem.</summary>
        public ItemDefinition Item { get; }

        /// <summary>Unidades.</summary>
        public int Units { get; }

        /// <summary>Columna de la esquina superior izquierda, desde 0.</summary>
        public int Column { get; }

        /// <summary>Fila de la esquina superior izquierda, desde 0.</summary>
        public int Row { get; }

        internal bool Overlaps(int column, int row, int columns, int rows) =>
            column < Column + Item.Columns && Column < column + columns && row < Row + Item.Rows && Row < row + rows;
    }
}
