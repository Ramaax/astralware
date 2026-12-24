#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Characters;
using Astralware.Core.Data;
using Astralware.Core.Inventory;
using Astralware.Core.Time;
using Astralware.Game.Prototype;
using Astralware.Game.Survival;
using UnityEngine;

namespace Astralware.Game.Inventory
{
    /// <summary>
    /// Inventario del jugador en la escena sin red (etapa 6): qué lleva, qué caja tiene abierta y qué tiró al suelo. Las reglas están en
    /// Astralware.Core.Inventory, las mismas que usará el servidor.
    /// </summary>
    [RequireComponent(typeof(PlanetaryCharacter))]
    public sealed class PlayerStorage : MonoBehaviour, IServerClock
    {
        // Lejos de la caja se cierra sola: el personaje pudo caerse o moverse.
        private const float CloseMargin = 1f;

        [Tooltip("Alcance para abrir cajas y levantar cosas, m. Valor de prueba.")]
        [SerializeField] private float reach = 2.5f;

        [Tooltip("Empieza con ítems de prueba. En el juego se empieza sin nada.")]
        [SerializeField] private bool withTestItems;

        [SerializeField] private StorageBox? testBox;

        private readonly List<GroundItem> _ground = new List<GroundItem>();
        private PlanetaryCharacter? _character;
        private StorageData? _data;
        private DateTimeOffset _now = DateTimeOffset.UnixEpoch;

        /// <summary>Inventario, Carga y barra rápida.</summary>
        public PlayerInventory Inventory { get; private set; } = null!;

        /// <summary>Ítems que existen.</summary>
        public ItemCatalog Catalog { get; private set; } = null!;

        /// <summary>Si la pantalla está abierta.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Caja abierta, o null.</summary>
        public StorageBox? OpenBox { get; private set; }

        /// <summary>Cosas tiradas que siguen en el suelo.</summary>
        public IReadOnlyList<GroundItem> Ground => _ground;

        /// <inheritdoc />
        public DateTimeOffset UtcNow => _now;

        /// <summary>Si puede usar el inventario: a pie y sin estar herido ni muerto. Es provisional.</summary>
        public bool CanUse => !_character!.IsAboard && _character.Condition == CharacterCondition.Active;

        /// <summary>Configura el contenido de prueba (constructor de escena).</summary>
        public void Configure(StorageBox filledBox)
        {
            withTestItems = true;
            testBox = filledBox;
        }

        /// <summary>Abre o cierra el inventario, sin caja.</summary>
        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open(null);
            }
        }

        /// <summary>Usa lo que tiene delante: abre una caja o levanta algo del suelo. Devuelve si hizo algo.</summary>
        public bool Interact()
        {
            if (FindBox() is { } box)
            {
                return Open(box);
            }

            return FindGroundItem() is { } item && PickUp(item);
        }

        /// <summary>Cierra la pantalla.</summary>
        public void Close()
        {
            IsOpen = false;
            OpenBox = null;
            _character!.InterfaceOpen = false;
        }

        /// <summary>Tira una pila entera delante del personaje. Devuelve lo que quedó en el suelo, o null.</summary>
        public GroundItem? Drop(GridInventory source, int stackId)
        {
            var stack = DroppedStack.From(source, stackId, _data!, _now);
            if (stack == null)
            {
                return null;
            }

            var up = transform.up;
            var position = transform.position + transform.forward * 0.8f;

            // Contra una pared queda a los pies.
            if (Physics.Raycast(transform.position + up, transform.forward, 1f, Mask, QueryTriggerInteraction.Ignore))
            {
                position = transform.position;
            }

            if (Physics.Raycast(position + up, -up, out var hit, 50f, Mask, QueryTriggerInteraction.Ignore))
            {
                position = hit.point;
            }

            var item = GroundItem.Create(stack, _character!.Planet!.transform, position, up);
            _ground.Add(item);
            return item;
        }

        /// <summary>Caja a la que apunta, o null.</summary>
        public StorageBox? FindBox() => LookingAt<StorageBox>(QueryTriggerInteraction.Ignore);

        /// <summary>Cosa tirada a la que apunta, o null.</summary>
        public GroundItem? FindGroundItem() => LookingAt<GroundItem>(QueryTriggerInteraction.Collide);

        private static int Mask => ~((1 << UnityMotorWorld.CharacterLayer) | (1 << UnityMotorWorld.ShipBarrierLayer));

        private void Awake()
        {
            var data = BalanceSource.Load();
            _character = GetComponent<PlanetaryCharacter>();
            _data = data.Storage;
            Catalog = new ItemCatalog(data);
            Inventory = new PlayerInventory(data.Storage);
        }

        private void Start()
        {
            if (!withTestItems)
            {
                return;
            }

            Fill(Inventory.Items, ("pistol", 1), ("ammo", 250), ("medkit", 3), ("plate", 2), ("iron", 1640), ("copper", 1000), ("silicon", 212),
                ("carbon", 380));
            Inventory.Quickbar.Assign(0, "pistol");
            Inventory.Quickbar.Assign(1, "medkit");
            Inventory.Quickbar.Assign(2, "plate");
            if (testBox != null)
            {
                Fill(testBox.Contents, ("miner", 1), ("rifle", 1), ("solarPanel", 1), ("smg", 1), ("pistol", 1), ("sulfur", 1320),
                    ("aluminium", 1455), ("iron", 2000), ("copper", 1000), ("ammo", 370), ("medkit", 10));
            }
        }

        private void Update()
        {
            if (IsOpen && (!CanUse || (OpenBox != null && !InReach(OpenBox))))
            {
                Close();
            }
        }

        private void FixedUpdate()
        {
            _now += TimeSpan.FromSeconds(Time.fixedDeltaTime);
            for (var i = _ground.Count - 1; i >= 0; i--)
            {
                if (_ground[i].Stack!.IsGone(_now))
                {
                    Destroy(_ground[i].gameObject);
                    _ground.RemoveAt(i);
                }
            }
        }

        private void OnDisable()
        {
            if (IsOpen)
            {
                Close();
            }
        }

        private bool Open(StorageBox? box)
        {
            if (!CanUse)
            {
                return false;
            }

            IsOpen = true;
            OpenBox = box;
            _character!.InterfaceOpen = true;
            return true;
        }

        private bool PickUp(GroundItem item)
        {
            var target = item.Stack!.Item.Kind == Inventory.Cargo.Accepts ? Inventory.Cargo : Inventory.Items;
            return item.Stack.PickUp(target, _now) > 0;
        }

        private bool InReach(StorageBox box)
        {
            var eyes = _character!.CameraPivot!.position;
            return Vector3.Distance(box.GetComponent<Collider>().ClosestPoint(eyes), eyes) <= reach + CloseMargin;
        }

        private T? LookingAt<T>(QueryTriggerInteraction triggers) where T : Component
        {
            var eyes = _character!.CameraPivot;
            if (!CanUse || eyes == null || !Physics.Raycast(eyes.position, eyes.forward, out var hit, reach, Mask, triggers))
            {
                return null;
            }

            return hit.collider.TryGetComponent<T>(out var found) ? found : null;
        }

        private void Fill(GridInventory target, params (string Id, int Units)[] items)
        {
            foreach (var (id, units) in items)
            {
                target.Add(Catalog.Get(id), units);
            }
        }
    }
}
