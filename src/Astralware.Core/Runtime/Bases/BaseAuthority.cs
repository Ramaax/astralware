#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Data;
using Astralware.Core.Ships;

namespace Astralware.Core.Bases
{
    /// <summary>Respuesta de una base a una nave que se acerca.</summary>
    public enum DockResult
    {
        /// <summary>Entra y queda con un lugar reservado.</summary>
        Accepted,

        /// <summary>La base no es de quien pilota.</summary>
        NoAccess,

        /// <summary>No hay lugar: la nave queda flotando afuera (GDD §9).</summary>
        Full,
    }

    /// <summary>
    /// Base vista por el servidor: quién entra, estacionamiento y puertas (GDD §9 y §12). Solo existe en el servidor (o en la
    /// escena sin red). Los compañeros de equipo también tienen acceso según el GDD; se suma cuando existan los equipos.
    /// </summary>
    public sealed class BaseAuthority
    {
        private readonly ShipAuthority?[] _parking;
        private readonly bool[] _openDoors;

        /// <summary>Crea la base vacía, con las puertas cerradas.</summary>
        public BaseAuthority(BaseTierData tier, int ownerId)
        {
            if (tier == null)
            {
                throw new ArgumentNullException(nameof(tier));
            }

            OwnerId = ownerId;
            _parking = new ShipAuthority?[tier.ParkingSlots];
            _openDoors = new bool[tier.Doors];
        }

        /// <summary>Jugador dueño.</summary>
        public int OwnerId { get; }

        /// <summary>Lugares de estacionamiento: null si están libres.</summary>
        public IReadOnlyList<ShipAuthority?> Parking => _parking;

        /// <summary>Puertas: verdadero si están abiertas.</summary>
        public IReadOnlyList<bool> OpenDoors => _openDoors;

        /// <summary>Si un jugador puede usar la base.</summary>
        public bool HasAccess(int playerId) => playerId == OwnerId;

        /// <summary>Reserva un lugar para una nave que llega.</summary>
        public DockResult TryDock(ShipAuthority ship, int pilotId)
        {
            if (ship == null)
            {
                throw new ArgumentNullException(nameof(ship));
            }

            if (!HasAccess(pilotId))
            {
                return DockResult.NoAccess;
            }

            return Park(ship) ? DockResult.Accepted : DockResult.Full;
        }

        /// <summary>Libera el lugar de una nave que sale. Falso si no estaba.</summary>
        public bool Undock(ShipAuthority ship)
        {
            var slot = Array.IndexOf(_parking, ship);
            if (slot < 0)
            {
                return false;
            }

            _parking[slot] = null;
            return true;
        }

        /// <summary>
        /// Trae la nave propia desde donde esté, entera y vacía (GDD §12). Falso si no hay lugar, si ya está aquí, si quien la pide
        /// no tiene acceso o si hay alguien a bordo (qué pasa con una nave ocupada está pendiente en el GDD).
        /// </summary>
        public bool RequestShip(ShipAuthority ship, int playerId)
        {
            if (ship == null)
            {
                throw new ArgumentNullException(nameof(ship));
            }

            if (!HasAccess(playerId) || Array.IndexOf(_parking, ship) >= 0)
            {
                return false;
            }

            foreach (var seat in ship.Seats)
            {
                if (seat != null)
                {
                    return false;
                }
            }

            if (!Park(ship))
            {
                return false;
            }

            if (ship.Destroyed)
            {
                ship.Recover();
            }

            return true;
        }

        /// <summary>Abre o cierra una puerta a mano. Nadie la cierra solo: si queda abierta, queda abierta (GDD §16).</summary>
        public bool ToggleDoor(int door, int playerId)
        {
            if (door < 0 || door >= _openDoors.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(door), door, "La base no tiene esa puerta.");
            }

            if (!HasAccess(playerId))
            {
                return false;
            }

            _openDoors[door] = !_openDoors[door];
            return true;
        }

        private bool Park(ShipAuthority ship)
        {
            if (Array.IndexOf(_parking, ship) >= 0)
            {
                return true;
            }

            var slot = Array.IndexOf(_parking, null);
            if (slot < 0)
            {
                return false;
            }

            _parking[slot] = ship;
            return true;
        }
    }
}
