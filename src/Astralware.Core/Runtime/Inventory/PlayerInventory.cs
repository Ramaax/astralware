#nullable enable

using Astralware.Core.Data;

namespace Astralware.Core.Inventory
{
    /// <summary>Lo que lleva un jugador sin mochila equipada: inventario, Carga y barra rápida (DECISIONS #021 a #023).</summary>
    public sealed class PlayerInventory
    {
        /// <summary>Crea un inventario vacío.</summary>
        public PlayerInventory(StorageData data)
        {
            Items = GridInventory.Personal(data);
            Cargo = GridInventory.Cargo(data);
            Quickbar = new Quickbar(data.QuickbarSlots);
        }

        /// <summary>Inventario personal, la pestaña Mochila.</summary>
        public GridInventory Items { get; }

        /// <summary>Carga: solo minerales en bruto.</summary>
        public GridInventory Cargo { get; }

        /// <summary>Accesos directos.</summary>
        public Quickbar Quickbar { get; }
    }
}
