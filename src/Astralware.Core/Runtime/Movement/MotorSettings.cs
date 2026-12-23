#nullable enable

namespace Astralware.Core.Movement
{
    /// <summary>
    /// Parámetros del movimiento en primera persona (GDD §6: caminar, correr, saltar, agacharse).
    /// El GDD no fija velocidades: todos los valores por defecto son de prueba de la etapa 1.
    /// </summary>
    public sealed class MotorSettings
    {
        /// <summary>Velocidad al caminar, m/s.</summary>
        public double WalkSpeed { get; set; } = 4.5;

        /// <summary>Velocidad al correr, m/s.</summary>
        public double RunSpeed { get; set; } = 7.5;

        /// <summary>Velocidad agachado, m/s.</summary>
        public double CrouchSpeed { get; set; } = 2;

        /// <summary>Velocidad vertical inicial del salto, m/s.</summary>
        public double JumpSpeed { get; set; } = 5;

        /// <summary>Gravedad del planeta, m/s². Igual en todos los planetas (GDD §4); el valor está pendiente.</summary>
        public double Gravity { get; set; } = 9.81;

        /// <summary>Velocidad máxima de caída, m/s.</summary>
        public double MaxFallSpeed { get; set; } = 50;

        /// <summary>Radio del cuerpo, m.</summary>
        public double BodyRadius { get; set; } = 0.35;

        /// <summary>Altura de pie, m.</summary>
        public double StandingHeight { get; set; } = 1.8;

        /// <summary>Altura agachado, m.</summary>
        public double CrouchHeight { get; set; } = 1.1;

        /// <summary>Distancia bajo los pies dentro de la cual se considera que pisa suelo, m.</summary>
        public double GroundSnapDistance { get; set; } = 0.1;

        /// <summary>Distancia de los ojos a la parte de arriba de la cabeza, m.</summary>
        public double EyeOffset { get; set; } = 0.15;

        /// <summary>Altura de los ojos sobre los pies, m.</summary>
        public double EyeHeight(bool crouching) => (crouching ? CrouchHeight : StandingHeight) - EyeOffset;

        /// <summary>Copia con una única velocidad sobre el suelo (el herido se arrastra).</summary>
        public MotorSettings WithGroundSpeed(double speed)
        {
            var copy = (MotorSettings)MemberwiseClone();
            copy.WalkSpeed = speed;
            copy.RunSpeed = speed;
            copy.CrouchSpeed = speed;
            return copy;
        }
    }
}
