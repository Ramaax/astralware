#nullable enable

using UnityEngine;

namespace Astralware.Game.Characters
{
    /// <summary>
    /// Traje visible de un personaje: traduce el movimiento ya simulado a los parámetros del Animator.
    /// Es solo presentación. Las animaciones son en el sitio y nunca mueven al personaje: la posición la decide PlanetaryMotor.
    /// </summary>
    public sealed class SuitAnimator : MonoBehaviour
    {
        /// <summary>Parámetro: velocidad lateral, m/s (positiva a la derecha).</summary>
        public const string VelocityXName = "VelocityX";
        /// <summary>Parámetro: velocidad frontal, m/s.</summary>
        public const string VelocityZName = "VelocityZ";
        /// <summary>Parámetro: velocidad horizontal total, m/s, sin suavizar.</summary>
        public const string SpeedName = "Speed";
        /// <summary>Parámetro: velocidad vertical, m/s.</summary>
        public const string VerticalSpeedName = "VerticalSpeed";
        /// <summary>Parámetro: apoyado en el suelo.</summary>
        public const string GroundedName = "Grounded";
        /// <summary>Parámetro: agachado.</summary>
        public const string CrouchingName = "Crouching";

        // Suaviza los cambios de dirección y las instantáneas de red (10 por segundo).
        private const float DampTime = 0.08f;

        [SerializeField] private Animator? animator;

        private readonly int _velocityX = Animator.StringToHash(VelocityXName);
        private readonly int _velocityZ = Animator.StringToHash(VelocityZName);
        private readonly int _speed = Animator.StringToHash(SpeedName);
        private readonly int _verticalSpeed = Animator.StringToHash(VerticalSpeedName);
        private readonly int _grounded = Animator.StringToHash(GroundedName);
        private readonly int _crouching = Animator.StringToHash(CrouchingName);

        /// <summary>Animator del modelo.</summary>
        public Animator? Animator => animator;

        /// <summary>Configura la referencia (constructor del prefab).</summary>
        public void Configure(Animator modelAnimator) => animator = modelAnimator;

        private void Awake()
        {
            // El servidor sin ventana no dibuja a nadie: no gasta CPU en animar.
            if (Application.isBatchMode && SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null && animator != null)
            {
                animator.enabled = false;
            }
        }

        /// <summary>
        /// Aplica el movimiento actual. <paramref name="localVelocity"/> va en ejes del personaje
        /// (x derecha, y arriba, z adelante), en m/s.
        /// </summary>
        public void SetMotion(Vector3 localVelocity, bool grounded, bool crouching, float deltaTime)
        {
            if (animator == null || !animator.isActiveAndEnabled)
            {
                return;
            }

            animator.SetFloat(_velocityX, localVelocity.x, DampTime, deltaTime);
            animator.SetFloat(_velocityZ, localVelocity.z, DampTime, deltaTime);
            animator.SetFloat(_speed, new Vector2(localVelocity.x, localVelocity.z).magnitude);
            animator.SetFloat(_verticalSpeed, localVelocity.y, DampTime, deltaTime);
            animator.SetBool(_grounded, grounded);
            animator.SetBool(_crouching, crouching);
        }
    }
}
