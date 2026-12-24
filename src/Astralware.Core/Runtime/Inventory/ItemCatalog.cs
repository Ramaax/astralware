#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Data;

namespace Astralware.Core.Inventory
{
    /// <summary>Definiciones de los ítems de items.json, por identificador.</summary>
    public sealed class ItemCatalog
    {
        private readonly Dictionary<string, ItemDefinition> _items = new Dictionary<string, ItemDefinition>();
        private readonly Dictionary<string, string> _names = new Dictionary<string, string>();

        /// <summary>Arma el catálogo. Los materiales toman el límite de pila de su tier.</summary>
        public ItemCatalog(BalanceData data)
        {
            foreach (var item in data.Items.Items)
            {
                if (item.MaxStack.HasValue == item.ResourceTier.HasValue)
                {
                    throw new BalanceDataException($"El ítem '{item.Id}' debe declarar maxStack o resourceTier, y solo uno.");
                }

                if (item.ResourceTier is int tier && (tier < 1 || tier > data.Resources.Tiers.Count))
                {
                    throw new BalanceDataException($"El ítem '{item.Id}' usa un tier de recurso que no existe: {tier}.");
                }

                if (_items.ContainsKey(item.Id))
                {
                    throw new BalanceDataException($"El ítem '{item.Id}' está repetido.");
                }

                var stack = item.MaxStack ?? data.Resources.Tiers[item.ResourceTier!.Value - 1].StackSize;
                _items.Add(item.Id, new ItemDefinition(item.Id, item.Columns, item.Rows, stack));
                _names.Add(item.Id, item.Name);
            }
        }

        /// <summary>Todos los ítems.</summary>
        public IReadOnlyCollection<ItemDefinition> All => _items.Values;

        /// <summary>Definición de un ítem.</summary>
        public ItemDefinition Get(string id) =>
            _items.TryGetValue(id, out var item) ? item : throw new ArgumentException($"No existe el ítem '{id}'.", nameof(id));

        /// <summary>Nombre para mostrar.</summary>
        public string NameOf(string id) =>
            _names.TryGetValue(id, out var name) ? name : throw new ArgumentException($"No existe el ítem '{id}'.", nameof(id));
    }
}
