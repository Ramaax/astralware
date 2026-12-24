#nullable enable

using System.Collections.Generic;

namespace Astralware.Core.Data
{
    /// <summary>
    /// Todos los datos de balance cargados desde data/balance/.
    /// </summary>
    public sealed class BalanceData
    {
        /// <summary>universe.json</summary>
        public UniverseData Universe { get; }

        /// <summary>resources.json</summary>
        public ResourcesData Resources { get; }

        /// <summary>suits.json</summary>
        public SuitsData Suits { get; }

        /// <summary>storage.json</summary>
        public StorageData Storage { get; }

        /// <summary>character.json</summary>
        public CharacterData Character { get; }

        /// <summary>ships.json</summary>
        public ShipsData Ships { get; }

        /// <summary>bases.json</summary>
        public BasesData Bases { get; }

        /// <summary>items.json</summary>
        public ItemsData Items { get; }

        /// <summary>Crea el conjunto de datos.</summary>
        public BalanceData(UniverseData universe, ResourcesData resources, SuitsData suits, StorageData storage, CharacterData character,
            ShipsData ships, BasesData bases, ItemsData items)
        {
            Universe = universe;
            Resources = resources;
            Suits = suits;
            Storage = storage;
            Character = character;
            Ships = ships;
            Bases = bases;
            Items = items;
        }
    }

    /// <summary>
    /// Base de todos los archivos: cada campo lleva su estado de diseño y su referencia al GDD.
    /// </summary>
    public abstract class DataFile
    {
        /// <summary>Sección del GDD de la que salen los valores.</summary>
        public string Source { get; set; } = "";

        /// <summary>Estado de diseño de cada campo, por nombre de campo JSON.</summary>
        public Dictionary<string, DesignStatus> Status { get; set; } = new Dictionary<string, DesignStatus>();

        /// <summary>Notas libres sobre los valores.</summary>
        public List<string> Notes { get; set; } = new List<string>();

        /// <summary>Estado de un campo. Lanza si el archivo no lo declara.</summary>
        public DesignStatus StatusOf(string field)
        {
            if (Status.TryGetValue(field, out var status))
            {
                return status;
            }

            throw new BalanceDataException($"El campo '{field}' no declara su estado de diseño.");
        }
    }

    /// <summary>Universo y ciclo estelar (GDD §3, §4, §20).</summary>
    public sealed class UniverseData : DataFile
    {
        /// <summary>Vida de cada estrella en horas reales.</summary>
        public int StarLifetimeHours { get; set; }

        /// <summary>Avisos de muerte estelar, en horas antes de la muerte.</summary>
        public List<int> DeathWarningHours { get; set; } = new List<int>();

        /// <summary>Intervalo entre nacimientos de sistemas en régimen estable.</summary>
        public int SystemBirthIntervalHours { get; set; }

        /// <summary>Máximo de sistemas por galaxia.</summary>
        public int MaxSystemsPerGalaxy { get; set; }

        /// <summary>Planetas por sistema.</summary>
        public int PlanetsPerSystem { get; set; }

        /// <summary>Slots fijos de bases flotantes por sistema.</summary>
        public int BaseSlotsPerSystem { get; set; }

        /// <summary>Máximo de jugadores conectados por sistema.</summary>
        public int MaxPlayersPerSystem { get; set; }

        /// <summary>Duración del ciclo día/noche. Pendiente [P].</summary>
        public int? DayNightCycleMinutes { get; set; }
    }

    /// <summary>Tiers de recursos (GDD §4).</summary>
    public sealed class ResourcesData : DataFile
    {
        /// <summary>Un elemento por tier, T1 a T4.</summary>
        public List<ResourceTierData> Tiers { get; set; } = new List<ResourceTierData>();
    }

    /// <summary>Reglas de un tier de recurso.</summary>
    public sealed class ResourceTierData
    {
        /// <summary>Número de tier, de 1 a 4.</summary>
        public int Tier { get; set; }

        /// <summary>Unidades máximas por stack.</summary>
        public int StackSize { get; set; }

        /// <summary>
        /// Horas restantes de vida de la estrella a partir de las cuales aparece el tier.
        /// Null: disponible desde el nacimiento.
        /// </summary>
        public int? AppearsAtRemainingHours { get; set; }

        /// <summary>Si se puede extraer a mano (si no, solo automática).</summary>
        public bool ManualExtraction { get; set; }
    }

    /// <summary>Trajes (GDD §7).</summary>
    public sealed class SuitsData : DataFile
    {
        /// <summary>HP que aporta cada placa.</summary>
        public int PlateHp { get; set; }

        /// <summary>Un elemento por tier, T1 a T10.</summary>
        public List<SuitTierData> Tiers { get; set; } = new List<SuitTierData>();
    }

    /// <summary>Valores de un tier de traje.</summary>
    public sealed class SuitTierData
    {
        /// <summary>Número de tier, de 1 a 10.</summary>
        public int Tier { get; set; }

        /// <summary>Integridad base (la salud del jugador).</summary>
        public int Hp { get; set; }

        /// <summary>Slots de placa.</summary>
        public int Plates { get; set; }

        /// <summary>Columnas del inventario personal.</summary>
        public int InventoryColumns { get; set; }

        /// <summary>Filas del inventario personal.</summary>
        public int InventoryRows { get; set; }
    }

    /// <summary>Personaje y minería manual (GDD §4 y §6).</summary>
    public sealed class CharacterData : DataFile
    {
        /// <summary>Segundos que dura el estado herido.</summary>
        public int DownedSeconds { get; set; }

        /// <summary>Velocidad arrastrándose herido, m/s. Pendiente.</summary>
        public double? CrawlSpeed { get; set; }

        /// <summary>Velocidad de impacto que no hace daño, m/s. Pendiente.</summary>
        public double? FallSafeSpeed { get; set; }

        /// <summary>HP por cada m/s por encima de la velocidad segura. Pendiente.</summary>
        public double? FallDamagePerSpeed { get; set; }

        /// <summary>Alcance de la herramienta desde los ojos, m. Pendiente.</summary>
        public double? MiningReachMeters { get; set; }

        /// <summary>Segundos de extracción por entrega. Pendiente.</summary>
        public double? MiningIntervalSeconds { get; set; }

        /// <summary>Unidades por entrega. Pendiente.</summary>
        public int? MiningUnitsPerInterval { get; set; }
    }

    /// <summary>Naves (GDD §4, §12, §13).</summary>
    public sealed class ShipsData : DataFile
    {
        /// <summary>Ocupantes como máximo, contando al piloto.</summary>
        public int MaxOccupants { get; set; }

        /// <summary>Velocidad normal de la nave básica, m/s. Pendiente.</summary>
        public double? BasicCruiseSpeed { get; set; }

        /// <summary>Velocidad de choque que destruye la nave, m/s. Pendiente.</summary>
        public double? DestroyImpactSpeed { get; set; }
    }

    /// <summary>Ítems que ocupan lugar en el inventario (GDD §8).</summary>
    public sealed class ItemsData : DataFile
    {
        /// <summary>Un elemento por ítem.</summary>
        public List<ItemData> Items { get; set; } = new List<ItemData>();
    }

    /// <summary>Tamaño y límite de pila de un ítem.</summary>
    public sealed class ItemData
    {
        /// <summary>Identificador.</summary>
        public string Id { get; set; } = "";

        /// <summary>Nombre para mostrar.</summary>
        public string Name { get; set; } = "";

        /// <summary>Ancho en celdas.</summary>
        public int Columns { get; set; }

        /// <summary>Alto en celdas.</summary>
        public int Rows { get; set; }

        /// <summary>Unidades por pila. Null en los materiales, que usan la de su tier.</summary>
        public int? MaxStack { get; set; }

        /// <summary>Tier de recurso, solo en los materiales.</summary>
        public int? ResourceTier { get; set; }
    }

    /// <summary>Bases espaciales (GDD §9).</summary>
    public sealed class BasesData : DataFile
    {
        /// <summary>Slots de tanque, iguales en todos los tiers.</summary>
        public int Tanks { get; set; }

        /// <summary>Un elemento por tier, T1 a T10.</summary>
        public List<BaseTierData> Tiers { get; set; } = new List<BaseTierData>();
    }

    /// <summary>Contenido de un tier de base.</summary>
    public sealed class BaseTierData
    {
        /// <summary>Número de tier, de 1 a 10.</summary>
        public int Tier { get; set; }

        /// <summary>Puertas de habitación.</summary>
        public int Doors { get; set; }

        /// <summary>Cajas integradas.</summary>
        public int Boxes { get; set; }

        /// <summary>Lugares de estacionamiento.</summary>
        public int ParkingSlots { get; set; }

        /// <summary>Torretas exteriores.</summary>
        public int Turrets { get; set; }

        /// <summary>Tier más alto de procesador de materiales que habilita.</summary>
        public int MaxProcessorTier { get; set; }
    }

    /// <summary>Almacenamiento (GDD §8).</summary>
    public sealed class StorageData : DataFile
    {
        /// <summary>Columnas del inventario personal sin mochila.</summary>
        public int PersonalColumns { get; set; }

        /// <summary>Filas del inventario personal sin mochila.</summary>
        public int PersonalRows { get; set; }

        /// <summary>Columnas de la Carga sin mochila.</summary>
        public int CargoColumns { get; set; }

        /// <summary>Filas de la Carga sin mochila.</summary>
        public int CargoRows { get; set; }

        /// <summary>Columnas de la caja estándar integrada de base.</summary>
        public int BaseBoxColumns { get; set; }

        /// <summary>Filas de la caja estándar integrada de base.</summary>
        public int BaseBoxRows { get; set; }

        /// <summary>Accesos directos de la barra rápida.</summary>
        public int QuickbarSlots { get; set; }

        /// <summary>Minutos que tarda en desaparecer un objeto tirado al suelo.</summary>
        public int DroppedItemLifetimeMinutes { get; set; }
    }
}
