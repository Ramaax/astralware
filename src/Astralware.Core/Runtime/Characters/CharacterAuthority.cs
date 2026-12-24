#nullable enable

using System;
using Astralware.Core.Mining;
using Astralware.Core.Movement;
using Astralware.Core.Time;

namespace Astralware.Core.Characters
{
    /// <summary>
    /// Personaje visto por el servidor: integridad, estado herido, muerte y minería manual (GDD §4, §6 y §7).
    /// Solo existe en el servidor (o en la escena sin red). El cliente manda entradas y recibe el resultado; nunca informa
    /// daño ni material extraído.
    /// </summary>
    public sealed class CharacterAuthority
    {
        private readonly SurvivalSettings _settings;
        private readonly CharacterMovement _movement;
        private readonly IServerClock _clock;
        private readonly ManualMining _mining;
        private DateTimeOffset _changedAt;

        /// <summary>Crea el personaje con la integridad completa y sin carga.</summary>
        public CharacterAuthority(SurvivalSettings settings, CharacterMovement movement, IServerClock clock)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _movement = movement ?? throw new ArgumentNullException(nameof(movement));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _mining = new ManualMining(settings);
            Load = new MinedLoad(settings.LoadCells);
            Integrity = settings.MaxIntegrity;
        }

        /// <summary>Integridad del traje.</summary>
        public int Integrity { get; private set; }

        /// <summary>Estado.</summary>
        public CharacterCondition Condition { get; private set; }

        /// <summary>Material extraído que lleva encima.</summary>
        public MinedLoad Load { get; }

        /// <summary>Tiempo que le queda herido; cero en otro estado.</summary>
        public TimeSpan DownedRemaining
        {
            get
            {
                var left = _changedAt + _settings.DownedDuration - _clock.UtcNow;
                return Condition == CharacterCondition.Downed && left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        /// <summary>Tiempo que lleva muerto; cero en otro estado.</summary>
        public TimeSpan DeadFor => Condition == CharacterCondition.Dead ? _clock.UtcNow - _changedAt : TimeSpan.Zero;

        /// <summary>
        /// Avanza un paso y aplica sus consecuencias. Con <paramref name="inputReceived"/> en falso (la entrada de este paso
        /// se perdió en la red) no se mina, pero tampoco se pierde el avance de la extracción.
        /// </summary>
        public MotorState Step(MotorState state, CharacterInput input, IMotorWorld world, IMiningWorld? deposits, double dt, bool inputReceived = true)
        {
            if (Condition == CharacterCondition.Downed && DownedRemaining == TimeSpan.Zero)
            {
                Die();
            }

            state = _movement.Step(state, input.Motor, Condition, world, dt);
            if (Condition == CharacterCondition.Active)
            {
                TakeDamage(_settings.FallDamage(state.LandingSpeed));
            }

            if (Condition != CharacterCondition.Active)
            {
                _mining.Stop();
            }
            else if (inputReceived)
            {
                if (input.Mine && deposits != null)
                {
                    var target = deposits.FindDeposit(_movement.EyesOf(state), CharacterInput.AimDirection(state, input.Pitch), _settings.MiningReach);
                    _mining.Step(target, Load, dt);
                }
                else
                {
                    _mining.Stop();
                }
            }

            return state;
        }

        /// <summary>El herido elige morir (GDD §6). En otro estado no hace nada: esa duda está abierta (OPEN_QUESTIONS #9).</summary>
        public void GiveUp()
        {
            if (Condition == CharacterCondition.Downed)
            {
                Die();
            }
        }

        /// <summary>Muerte instantánea, sin pasar por herido: la explosión de la nave (GDD §6).</summary>
        public void Kill()
        {
            if (Condition != CharacterCondition.Dead)
            {
                Integrity = 0;
                Die();
            }
        }

        /// <summary>Vuelve con la integridad completa después de morir (GDD §6).</summary>
        public void Respawn()
        {
            if (Condition != CharacterCondition.Dead)
            {
                throw new InvalidOperationException("Solo reaparece un personaje muerto.");
            }

            Integrity = _settings.MaxIntegrity;
            Condition = CharacterCondition.Active;
        }

        private void TakeDamage(int damage)
        {
            if (damage <= 0)
            {
                return;
            }

            Integrity = Math.Max(0, Integrity - damage);
            if (Integrity == 0)
            {
                Condition = CharacterCondition.Downed;
                _changedAt = _clock.UtcNow;
            }
        }

        private void Die()
        {
            // Al morir se pierde el inventario personal. La caja de muerte llega con el inventario (fase 2 del roadmap).
            Condition = CharacterCondition.Dead;
            _changedAt = _clock.UtcNow;
            Load.Clear();
        }
    }
}
