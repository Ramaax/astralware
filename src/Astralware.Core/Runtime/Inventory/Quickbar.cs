#nullable enable

using System;
using System.Collections.Generic;

namespace Astralware.Core.Inventory
{
    /// <summary>Barra rápida: accesos directos a ítems, sin almacenamiento propio (GDD §8).</summary>
    public sealed class Quickbar
    {
        private readonly string?[] _slots;

        /// <summary>Crea una barra vacía.</summary>
        public Quickbar(int slots)
        {
            _slots = slots > 0 ? new string?[slots] : throw new ArgumentOutOfRangeException(nameof(slots), slots, "Debe ser mayor que cero.");
        }

        /// <summary>Ítem de cada acceso, o null si está libre.</summary>
        public IReadOnlyList<string?> Slots => _slots;

        /// <summary>Asigna un ítem. Si ya estaba en otro acceso, se muda.</summary>
        public void Assign(int slot, string itemId)
        {
            CheckSlot(slot);
            var previous = Array.IndexOf(_slots, itemId);
            if (previous >= 0)
            {
                _slots[previous] = null;
            }

            _slots[slot] = itemId;
        }

        /// <summary>Libera un acceso.</summary>
        public void Clear(int slot)
        {
            CheckSlot(slot);
            _slots[slot] = null;
        }

        private void CheckSlot(int slot)
        {
            if (slot < 0 || slot >= _slots.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, "No existe ese acceso.");
            }
        }
    }
}
