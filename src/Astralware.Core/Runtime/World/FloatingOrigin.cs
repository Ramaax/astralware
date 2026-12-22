#nullable enable

using System;
using Astralware.Core.Mathematics;

namespace Astralware.Core.World
{
    /// <summary>
    /// Origen flotante: el motor trabaja con coordenadas locales pequeñas (float) relativas a un origen
    /// guardado en doble precisión. Cuando el foco (el jugador local) se aleja más de un umbral,
    /// el origen se desplaza hasta él y todo el mundo visible se recoloca.
    /// Solo afecta a la presentación en cliente; el servidor razona en coordenadas de mundo (doble).
    /// </summary>
    public sealed class FloatingOrigin
    {
        /// <summary>Distancia local a partir de la cual se recentra.</summary>
        public double RebaseThreshold { get; }

        /// <summary>Posición de mundo del origen local actual.</summary>
        public Vector3d Origin { get; private set; }

        /// <summary>Veces que se ha recentrado.</summary>
        public int RebaseCount { get; private set; }

        /// <summary>Crea el origen flotante.</summary>
        public FloatingOrigin(Vector3d initialOrigin, double rebaseThreshold)
        {
            if (rebaseThreshold <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rebaseThreshold), "El umbral debe ser positivo.");
            }

            Origin = initialOrigin;
            RebaseThreshold = rebaseThreshold;
        }

        /// <summary>Convierte una posición de mundo a coordenadas locales.</summary>
        public Vector3d ToLocal(Vector3d world) => world - Origin;

        /// <summary>Convierte coordenadas locales a posición de mundo.</summary>
        public Vector3d ToWorld(Vector3d local) => Origin + local;

        /// <summary>Si la posición local del foco exige recentrar.</summary>
        public bool ShouldRebase(Vector3d focusLocal) => focusLocal.SqrMagnitude > RebaseThreshold * RebaseThreshold;

        /// <summary>
        /// Recentra en la posición local del foco. Devuelve el desplazamiento que hay que restar
        /// a todas las posiciones locales del motor.
        /// </summary>
        public Vector3d Rebase(Vector3d focusLocal)
        {
            Origin += focusLocal;
            RebaseCount++;
            return focusLocal;
        }
    }
}
