#nullable enable

namespace Astralware.Core.Data
{
    /// <summary>
    /// Estado de diseño de un valor, según las marcas del GDD.
    /// </summary>
    public enum DesignStatus
    {
        /// <summary>Regla confirmada (sin marca en el GDD). Cambiarla requiere aprobación del diseñador.</summary>
        Confirmed,

        /// <summary>[B] Valor inicial de balance o decisión delegada. Se puede ajustar en datos.</summary>
        Balance,

        /// <summary>[P] Propuesta o cuestión pendiente. El valor es un stub y no se debe usar como definitivo.</summary>
        Pending,
    }
}
