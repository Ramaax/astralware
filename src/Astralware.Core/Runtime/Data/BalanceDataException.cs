#nullable enable

using System;

namespace Astralware.Core.Data
{
    /// <summary>
    /// Los archivos de datos de balance no se pueden leer o no son coherentes.
    /// </summary>
    public sealed class BalanceDataException : Exception
    {
        /// <summary>Crea la excepción con un mensaje.</summary>
        public BalanceDataException(string message) : base(message) { }

        /// <summary>Crea la excepción con un mensaje y su causa.</summary>
        public BalanceDataException(string message, Exception inner) : base(message, inner) { }
    }
}
