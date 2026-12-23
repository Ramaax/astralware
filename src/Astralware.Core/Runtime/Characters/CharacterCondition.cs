#nullable enable

namespace Astralware.Core.Characters
{
    /// <summary>Estado del personaje (GDD §6).</summary>
    public enum CharacterCondition : byte
    {
        /// <summary>En pie, con integridad.</summary>
        Active = 0,

        /// <summary>Herido: sin integridad, solo puede arrastrarse, hasta que se agota el tiempo.</summary>
        Downed = 1,

        /// <summary>Muerto, a la espera de reaparecer.</summary>
        Dead = 2,
    }
}
