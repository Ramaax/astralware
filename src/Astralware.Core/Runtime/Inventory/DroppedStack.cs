#nullable enable

using System;
using Astralware.Core.Data;

namespace Astralware.Core.Inventory
{
    /// <summary>Pila tirada al suelo. Desaparece a los 20 minutos (GDD §8).</summary>
    public sealed class DroppedStack
    {
        private readonly DateTimeOffset _expiresAt;

        private DroppedStack(ItemDefinition item, int units, DateTimeOffset expiresAt)
        {
            Item = item;
            Units = units;
            _expiresAt = expiresAt;
        }

        /// <summary>Ítem.</summary>
        public ItemDefinition Item { get; }

        /// <summary>Unidades que quedan en el suelo.</summary>
        public int Units { get; private set; }

        /// <summary>Saca una pila entera de un contenedor y la deja en el suelo. Null si la pila no está.</summary>
        public static DroppedStack? From(GridInventory source, int stackId, StorageData data, DateTimeOffset now)
        {
            var stack = source.Find(stackId);
            if (stack == null)
            {
                return null;
            }

            source.Remove(stackId, stack.Units);
            return new DroppedStack(stack.Item, stack.Units, now + TimeSpan.FromMinutes(data.DroppedItemLifetimeMinutes));
        }

        /// <summary>Si ya no existe: venció o se la llevaron entera.</summary>
        public bool IsGone(DateTimeOffset now) => Units == 0 || now >= _expiresAt;

        /// <summary>Levanta lo que entre en un contenedor y devuelve cuánto entró. El resto queda en el suelo.</summary>
        public int PickUp(GridInventory target, DateTimeOffset now)
        {
            if (IsGone(now))
            {
                return 0;
            }

            var taken = target.Add(Item, Units);
            Units -= taken;
            return taken;
        }
    }
}
