#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Characters;
using Astralware.Core.Time;

namespace Astralware.Core.Ships
{
    /// <summary>
    /// Nave vista por el servidor: quién va a bordo, vuelo y destrucción por choque (GDD §4 y §12). El asiento 0 es el del piloto.
    /// Solo existe en el servidor (o en la escena sin red).
    /// </summary>
    public sealed class ShipAuthority
    {
        private readonly ShipSettings _settings;
        private readonly IServerClock _clock;
        private readonly CharacterAuthority?[] _seats;
        private DateTimeOffset _destroyedAt;

        /// <summary>Crea la nave vacía.</summary>
        public ShipAuthority(ShipSettings settings, IServerClock clock)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _seats = new CharacterAuthority?[settings.MaxOccupants];
        }

        /// <summary>Si está destruida.</summary>
        public bool Destroyed { get; private set; }

        /// <summary>Tiempo que lleva destruida; cero si no lo está.</summary>
        public TimeSpan DestroyedFor => Destroyed ? _clock.UtcNow - _destroyedAt : TimeSpan.Zero;

        /// <summary>Asientos: null si están libres.</summary>
        public IReadOnlyList<CharacterAuthority?> Seats => _seats;

        /// <summary>Quien pilota, o null.</summary>
        public CharacterAuthority? Pilot => _seats[0];

        /// <summary>
        /// Sube a alguien al primer asiento libre, empezando por el del piloto. Devuelve el asiento, o -1 si no puede subir: nave
        /// llena, destruida o en vuelo, o personaje herido, muerto o ya a bordo.
        /// </summary>
        public int Board(CharacterAuthority character, ShipState state)
        {
            if (character == null)
            {
                throw new ArgumentNullException(nameof(character));
            }

            if (Destroyed || !state.Landed || character.Condition != CharacterCondition.Active || Array.IndexOf(_seats, character) >= 0)
            {
                return -1;
            }

            var seat = Array.IndexOf(_seats, null);
            if (seat >= 0)
            {
                _seats[seat] = character;
            }

            return seat;
        }

        /// <summary>Baja a alguien. Solo con la nave posada.</summary>
        public bool Leave(CharacterAuthority character, ShipState state)
        {
            var seat = Array.IndexOf(_seats, character);
            if (seat < 0 || !state.Landed)
            {
                return false;
            }

            _seats[seat] = null;
            return true;
        }

        /// <summary>Avanza un paso. Sin piloto, los mandos no hacen nada. Un choque fuerte destruye la nave y mata a todos a bordo.</summary>
        public ShipState Step(ShipState state, ShipInput input, IShipWorld world, double dt)
        {
            if (Destroyed)
            {
                return state;
            }

            state = ShipMotor.Step(state, Pilot != null ? input : default, _settings, world, dt);
            if (state.ImpactSpeed >= _settings.DestroyImpactSpeed)
            {
                Destroyed = true;
                _destroyedAt = _clock.UtcNow;
                for (var i = 0; i < _seats.Length; i++)
                {
                    _seats[i]?.Kill();
                    _seats[i] = null;
                }
            }

            return state;
        }

        /// <summary>Vuelve a dejarla entera y vacía. La nave básica siempre se recupera (GDD §12).</summary>
        public void Recover()
        {
            if (!Destroyed)
            {
                throw new InvalidOperationException("Solo se recupera una nave destruida.");
            }

            Destroyed = false;
        }
    }
}
