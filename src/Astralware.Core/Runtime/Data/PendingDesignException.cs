#nullable enable

using System;

namespace Astralware.Core.Data
{
    /// <summary>
    /// Se lanza cuando el código necesita un valor que el GDD marca como pendiente [P] y que aún no tiene valor.
    /// </summary>
    public sealed class PendingDesignException : Exception
    {
        /// <summary>Clave del valor pendiente, por ejemplo "universe.dayNightCycleMinutes".</summary>
        public string Key { get; }

        /// <summary>Crea la excepción para la clave indicada.</summary>
        public PendingDesignException(string key)
            : base($"El valor '{key}' está pendiente de diseño [P] y no tiene valor definido.")
        {
            Key = key;
        }

        /// <summary>Devuelve el valor o lanza si sigue pendiente.</summary>
        public static T Require<T>(T? value, string key) where T : struct
        {
            if (value.HasValue)
            {
                return value.Value;
            }

            throw new PendingDesignException(key);
        }
    }
}
