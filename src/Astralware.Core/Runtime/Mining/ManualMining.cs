#nullable enable

using Astralware.Core.Characters;
using Astralware.Core.Planets;

namespace Astralware.Core.Mining
{
    /// <summary>
    /// Extracción con la herramienta (GDD §4 y §6): mientras se apunta al mismo yacimiento, entrega unidades a intervalos
    /// fijos. Los yacimientos son inagotables, así que no se les descuenta nada.
    /// </summary>
    public sealed class ManualMining
    {
        // Margen para que sumar pasos de 1/30 s no retrase una entrega un paso entero.
        private const double Tolerance = 1e-9;

        private readonly SurvivalSettings _settings;
        private int _target = -1;
        private double _elapsed;

        /// <summary>Crea la extracción.</summary>
        public ManualMining(SurvivalSettings settings)
        {
            _settings = settings;
        }

        /// <summary>Avanza un paso y devuelve las unidades que entraron en la carga.</summary>
        public int Step(ResourceDeposit? deposit, MinedLoad load, double dt)
        {
            if (deposit == null || !_settings.CanMineByHand(deposit.Tier))
            {
                Stop();
                return 0;
            }

            if (deposit.Id != _target)
            {
                _target = deposit.Id;
                _elapsed = 0;
            }

            _elapsed += dt;
            var mined = 0;
            while (_elapsed >= _settings.MiningInterval - Tolerance)
            {
                _elapsed -= _settings.MiningInterval;
                mined += load.Add(deposit.Material, _settings.StackSize(deposit.Tier), _settings.MiningUnits);
            }

            return mined;
        }

        /// <summary>Deja de extraer: se pierde lo avanzado hacia la próxima entrega.</summary>
        public void Stop()
        {
            _target = -1;
            _elapsed = 0;
        }
    }
}
