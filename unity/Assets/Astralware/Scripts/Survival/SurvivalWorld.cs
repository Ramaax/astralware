#nullable enable

using Astralware.Core.Characters;
using UnityEngine;

namespace Astralware.Game.Survival
{
    /// <summary>
    /// Activa en la escena la integridad, el daño por caída y la minería manual (etapa 3). Las escenas sin este objeto se
    /// comportan como antes. Los números son de prueba: el GDD no los define. Si se decide uno en character.json, manda ese.
    /// </summary>
    public sealed class SurvivalWorld : MonoBehaviour
    {
        // Único traje que existe hasta que haya progresión (GDD §6: el jugador nuevo empieza con el T1).
        private const int StartingSuitTier = 1;

        [Tooltip("Velocidad arrastrándose herido, m/s.")]
        [SerializeField] private float crawlSpeed = 0.8f;

        [Tooltip("Velocidad de impacto que no hace daño, m/s. 12 son unos 7 m de caída.")]
        [SerializeField] private float fallSafeSpeed = 12f;

        [Tooltip("HP perdidos por cada m/s de más. Con 12 y 10, una caída de unos 25 m vacía el traje T1.")]
        [SerializeField] private float fallDamagePerSpeed = 10f;

        [Tooltip("Alcance de la herramienta desde los ojos, m.")]
        [SerializeField] private float miningReach = 3f;

        [Tooltip("Segundos de extracción por entrega.")]
        [SerializeField] private float miningInterval = 0.5f;

        [Tooltip("Unidades por entrega.")]
        [SerializeField] private int miningUnits = 5;

        [Tooltip("Segundos muerto antes de reaparecer. Solo para la prueba: elegir base de reaparición llega en la etapa 5.")]
        [SerializeField] private float respawnDelay = 3f;

        private SurvivalSettings? _settings;

        /// <summary>Reglas para el traje inicial.</summary>
        public SurvivalSettings Settings => _settings ??= SurvivalSettings.ForSuit(BalanceSource.Load(), StartingSuitTier, new SurvivalPrototypeValues
        {
            CrawlSpeed = crawlSpeed,
            FallSafeSpeed = fallSafeSpeed,
            FallDamagePerSpeed = fallDamagePerSpeed,
            MiningReachMeters = miningReach,
            MiningIntervalSeconds = miningInterval,
            MiningUnitsPerInterval = miningUnits,
        });

        /// <summary>Si el personaje ya puede reaparecer.</summary>
        public bool CanRespawn(CharacterAuthority character) =>
            character.Condition == CharacterCondition.Dead && character.DeadFor.TotalSeconds >= respawnDelay;
    }
}
