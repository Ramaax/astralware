#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Astralware.Game.Bases;
using Astralware.Game.Planets;
using UnityEngine;

namespace Astralware.Game.Inventory
{
    /// <summary>Piezas de la escena de la etapa 6.</summary>
    public sealed class InventoryTestScene
    {
        /// <summary>Crea el resultado.</summary>
        public InventoryTestScene(BaseTestScene bases, PlayerStorage storage, InventoryScreen screen, IReadOnlyList<StorageBox> boxes)
        {
            Bases = bases;
            Storage = storage;
            Screen = screen;
            Boxes = boxes;
        }

        /// <summary>Escena de la etapa 5.</summary>
        public BaseTestScene Bases { get; }

        /// <summary>Inventario del jugador.</summary>
        public PlayerStorage Storage { get; }

        /// <summary>Pantalla del inventario.</summary>
        public InventoryScreen Screen { get; }

        /// <summary>Cajas de la base propia, en orden.</summary>
        public IReadOnlyList<StorageBox> Boxes { get; }
    }

    /// <summary>
    /// Arma la escena de la etapa 6: la de la etapa 5 con inventario y cajas que se abren. El jugador y la caja 3 empiezan con ítems de
    /// prueba.
    /// </summary>
    public static class InventoryTestWorld
    {
        private const string BoxPrefix = "Storage_";
        private const int FilledBox = 3;

        /// <summary>Escena de un jugador, sin red.</summary>
        public static InventoryTestScene Build(RockyPlanetWorldSettings settings, Material? rampMaterial, GameObject shipPrefab, GameObject basePrefab,
            InventoryArt art)
        {
            var bases = BaseTestWorld.Build(settings, rampMaterial, shipPrefab, basePrefab);
            var boxes = AddBoxes(bases.Home);
            AddBoxes(bases.Other);
            var player = bases.World.Player.gameObject;
            var storage = player.AddComponent<PlayerStorage>();
            storage.Configure(boxes.Single(b => b.Number == FilledBox));
            var screen = player.AddComponent<InventoryScreen>();
            screen.Configure(art);
            if (settings.WithPlayerControls)
            {
                player.AddComponent<InventoryControls>();
            }

            return new InventoryTestScene(bases, storage, screen, boxes);
        }

        // Las cajas de colisión del prefab llevan el nombre de la pieza: Storage_1 a Storage_4.
        private static StorageBox[] AddBoxes(SpaceBase spaceBase)
        {
            var boxes = new List<StorageBox>();
            foreach (var collider in spaceBase.GetComponentsInChildren<BoxCollider>())
            {
                if (collider.name.StartsWith(BoxPrefix, StringComparison.Ordinal))
                {
                    var box = collider.gameObject.AddComponent<StorageBox>();
                    box.Configure(int.Parse(collider.name.Substring(BoxPrefix.Length)));
                    boxes.Add(box);
                }
            }

            return boxes.OrderBy(b => b.Number).ToArray();
        }
    }
}
