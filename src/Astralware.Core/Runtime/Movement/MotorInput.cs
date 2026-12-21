#nullable enable

using Astralware.Core.Mathematics;

namespace Astralware.Core.Movement
{
    /// <summary>
    /// Entrada de movimiento de un paso de simulación. Es lo único que el cliente envía al servidor:
    /// la posición la calcula siempre el servidor (autoritativo).
    /// </summary>
    public readonly struct MotorInput
    {
        /// <summary>Crea una entrada.</summary>
        public MotorInput(double moveX, double moveY, Vector3d lookForward, bool run, bool crouch, bool jump)
        {
            MoveX = moveX;
            MoveY = moveY;
            LookForward = lookForward;
            Run = run;
            Crouch = crouch;
            Jump = jump;
        }

        /// <summary>Lateral: -1 izquierda, 1 derecha.</summary>
        public double MoveX { get; }

        /// <summary>Frontal: -1 atrás, 1 adelante.</summary>
        public double MoveY { get; }

        /// <summary>Dirección hacia la que mira el jugador, en coordenadas locales del planeta.</summary>
        public Vector3d LookForward { get; }

        /// <summary>Correr.</summary>
        public bool Run { get; }

        /// <summary>Agacharse.</summary>
        public bool Crouch { get; }

        /// <summary>Saltar (se mantiene mientras la tecla esté apretada; DECISIONS #010).</summary>
        public bool Jump { get; }

        /// <summary>
        /// Entrada saneada: el servidor la aplica a todo lo que recibe. Una dirección de movimiento de longitud
        /// mayor que 1 se reduce a 1 (no se puede correr más rápido mandando valores grandes) y los valores
        /// no finitos se anulan.
        /// </summary>
        public MotorInput Sanitized()
        {
            var x = IsFinite(MoveX) ? MoveX : 0;
            var y = IsFinite(MoveY) ? MoveY : 0;
            var length = System.Math.Sqrt(x * x + y * y);
            if (length > 1)
            {
                x /= length;
                y /= length;
            }

            var look = LookForward.IsFinite ? LookForward : Vector3d.Zero;
            return new MotorInput(x, y, look, Run, Crouch, Jump);
        }

        private static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }
}
