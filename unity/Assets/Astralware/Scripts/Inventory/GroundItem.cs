#nullable enable

using Astralware.Core.Inventory;
using UnityEngine;

namespace Astralware.Game.Inventory
{
    /// <summary>
    /// Pila tirada al suelo. Se ve como un cubo liso hasta que se diseñen los ítems (DECISIONS #023). No estorba al caminar.
    /// </summary>
    public sealed class GroundItem : MonoBehaviour
    {
        private const float Size = 0.3f;

        /// <summary>Lo que hay en el suelo.</summary>
        public DroppedStack? Stack { get; private set; }

        /// <summary>Lo pone en el suelo, unido a <paramref name="ground"/> para seguir al origen flotante.</summary>
        public static GroundItem Create(DroppedStack stack, Transform ground, Vector3 position, Vector3 up)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "En el suelo: " + stack.Item.Id;
            go.transform.SetParent(ground, true);
            go.transform.SetPositionAndRotation(position + up * (Size * 0.5f), Quaternion.FromToRotation(Vector3.up, up));
            go.transform.localScale = Vector3.one * Size;
            go.GetComponent<Collider>().isTrigger = true;
            var item = go.AddComponent<GroundItem>();
            item.Stack = stack;
            return item;
        }
    }
}
