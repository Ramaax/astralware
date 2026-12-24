#nullable enable

using Astralware.Core.Inventory;
using Astralware.Game.Survival;
using UnityEngine;

namespace Astralware.Game.Inventory
{
    /// <summary>Caja integrada de una base, de 8×12 celdas (DECISIONS #022).</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class StorageBox : MonoBehaviour
    {
        [SerializeField] private int number;

        private GridInventory? _contents;

        /// <summary>Número de caja dentro de la base, desde 1.</summary>
        public int Number => number;

        /// <summary>Contenido.</summary>
        public GridInventory Contents => _contents ??= GridInventory.BaseBox(BalanceSource.Load().Storage);

        /// <summary>Configura la caja (constructor de escena).</summary>
        public void Configure(int boxNumber) => number = boxNumber;
    }
}
