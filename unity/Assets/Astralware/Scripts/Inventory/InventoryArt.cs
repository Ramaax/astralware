#nullable enable

using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Astralware.Game.Inventory
{
    /// <summary>
    /// Imágenes y estilos de la pantalla del inventario. Lo arma InventoryBuilder. Los dibujos de los ítems son provisorios: todavía
    /// no se diseñan (DECISIONS #023).
    /// </summary>
    public sealed class InventoryArt : ScriptableObject
    {
        [SerializeField] private PanelSettings? panel;
        [SerializeField] private StyleSheet? styles;
        [SerializeField] private Texture2D? suit;
        [SerializeField] private Texture2D? mineralShadow;
        [SerializeField] private Texture2D? backpackShadow;

        [Tooltip("Una imagen por ítem, con el nombre de su identificador.")]
        [SerializeField] private Texture2D[] items = Array.Empty<Texture2D>();

        /// <summary>Panel de la interfaz.</summary>
        public PanelSettings Panel => panel!;

        /// <summary>Estilos.</summary>
        public StyleSheet Styles => styles!;

        /// <summary>Personaje con el traje.</summary>
        public Texture2D Suit => suit!;

        /// <summary>Sombra de un mineral, para la Carga vacía.</summary>
        public Texture2D MineralShadow => mineralShadow!;

        /// <summary>Silueta del hueco de mochila.</summary>
        public Texture2D BackpackShadow => backpackShadow!;

        /// <summary>Configura las referencias (InventoryBuilder).</summary>
        public void Configure(PanelSettings panelSettings, StyleSheet styleSheet, Texture2D suitImage, Texture2D mineral, Texture2D backpack,
            Texture2D[] itemImages)
        {
            panel = panelSettings;
            styles = styleSheet;
            suit = suitImage;
            mineralShadow = mineral;
            backpackShadow = backpack;
            items = itemImages;
        }

        /// <summary>Imagen de un ítem, o null si no tiene.</summary>
        public Texture2D? ImageOf(string itemId) => Array.Find(items, t => t.name == itemId);
    }
}
