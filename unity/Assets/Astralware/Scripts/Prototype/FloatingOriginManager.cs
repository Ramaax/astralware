#nullable enable

using Astralware.Core.Mathematics;
using Astralware.Core.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Astralware.Game.Prototype
{
    /// <summary>
    /// Mantiene el mundo visible cerca del origen de Unity. Cuando el foco se aleja más del umbral,
    /// desplaza todos los objetos raíz de la escena y acumula el desplazamiento en doble precisión.
    /// Etapa 1a: prueba técnica, no sistema final.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class FloatingOriginManager : MonoBehaviour
    {
        [Tooltip("Objeto que se mantiene cerca del origen (el jugador local).")]
        [SerializeField] private Transform? focus;

        [Tooltip("Distancia local, en metros, a partir de la cual se recentra. Valor de prueba.")]
        [SerializeField] private float rebaseThreshold = 1000f;

        [Tooltip("Posición de mundo inicial del origen local, en metros (X, Y, Z).")]
        [SerializeField] private double initialOriginX;
        [SerializeField] private double initialOriginY;
        [SerializeField] private double initialOriginZ;

        private FloatingOrigin? _origin;

        /// <summary>Estado del origen flotante.</summary>
        public FloatingOrigin Origin => _origin ??= new FloatingOrigin(
            new Vector3d(initialOriginX, initialOriginY, initialOriginZ), rebaseThreshold);

        /// <summary>Configura el gestor (usado por la fábrica de la escena y los tests).</summary>
        public void Configure(Transform focusTransform, Vector3d initialOrigin, float threshold)
        {
            focus = focusTransform;
            initialOriginX = initialOrigin.X;
            initialOriginY = initialOrigin.Y;
            initialOriginZ = initialOrigin.Z;
            rebaseThreshold = threshold;
            _origin = null;
        }

        /// <summary>Posición de mundo (doble precisión) de un transform.</summary>
        public Vector3d WorldPositionOf(Transform t) => Origin.ToWorld(t.position.ToDouble());

        /// <summary>Convierte una posición de mundo a posición local de Unity.</summary>
        public Vector3 ToLocal(Vector3d world) => Origin.ToLocal(world).ToUnity();

        private void FixedUpdate()
        {
            if (focus == null)
            {
                return;
            }

            var focusLocal = focus.position.ToDouble();
            if (!Origin.ShouldRebase(focusLocal))
            {
                return;
            }

            var shift = Origin.Rebase(focusLocal).ToUnity();
            ShiftScene(shift);
        }

        private void ShiftScene(Vector3 shift)
        {
            var scene = gameObject.scene;
            if (!scene.IsValid())
            {
                scene = SceneManager.GetActiveScene();
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root == gameObject)
                {
                    continue;
                }

                root.transform.position -= shift;
            }

            Physics.SyncTransforms();
        }
    }
}
