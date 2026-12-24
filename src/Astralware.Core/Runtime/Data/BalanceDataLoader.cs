#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Astralware.Core.Data
{
    /// <summary>
    /// Carga y valida los archivos JSON de data/balance/.
    /// Solo valida estructura y estados de diseño; los valores confirmados se protegen con tests.
    /// </summary>
    public static class BalanceDataLoader
    {
        // Sin campos estáticos: Unity 6.7 exige atributos propios del motor en clases con estado
        // estático (UAL0010/UAL0013) y esta biblioteca no depende de Unity.
        private static JsonSerializerSettings CreateSettings() => new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy() },
            Converters = { new StringEnumConverter(new CamelCaseNamingStrategy()) },
            MissingMemberHandling = MissingMemberHandling.Error,
        };

        /// <summary>Carga todos los archivos de un directorio de balance.</summary>
        public static BalanceData LoadFromDirectory(string directory)
        {
            if (!Directory.Exists(directory))
            {
                throw new BalanceDataException($"No existe el directorio de datos '{directory}'.");
            }

            string Read(string file)
            {
                var path = Path.Combine(directory, file);
                if (!File.Exists(path))
                {
                    throw new BalanceDataException($"Falta el archivo de datos '{file}'.");
                }

                return File.ReadAllText(path);
            }

            return Load(
                Read("universe.json"),
                Read("resources.json"),
                Read("suits.json"),
                Read("storage.json"),
                Read("character.json"),
                Read("ships.json"),
                Read("bases.json"),
                Read("items.json"));
        }

        /// <summary>Carga a partir del contenido JSON de cada archivo.</summary>
        public static BalanceData Load(string universeJson, string resourcesJson, string suitsJson, string storageJson, string characterJson,
            string shipsJson, string basesJson, string itemsJson)
        {
            var universe = Parse<UniverseData>(universeJson, "universe.json");
            var resources = Parse<ResourcesData>(resourcesJson, "resources.json");
            var suits = Parse<SuitsData>(suitsJson, "suits.json");
            var storage = Parse<StorageData>(storageJson, "storage.json");
            var character = Parse<CharacterData>(characterJson, "character.json");
            var ships = Parse<ShipsData>(shipsJson, "ships.json");
            var bases = Parse<BasesData>(basesJson, "bases.json");
            var items = Parse<ItemsData>(itemsJson, "items.json");

            ValidateStatusKeys(universe, "universe.json", new[]
            {
                "starLifetimeHours", "deathWarningHours", "systemBirthIntervalHours", "maxSystemsPerGalaxy",
                "planetsPerSystem", "baseSlotsPerSystem", "maxPlayersPerSystem", "dayNightCycleMinutes",
            });
            ValidatePendingIsNull(universe, "universe.json", "dayNightCycleMinutes", universe.DayNightCycleMinutes);
            ValidateStatusKeys(resources, "resources.json", new[]
            {
                "stackSize", "appearsAtRemainingHours", "manualExtraction",
            });
            ValidateStatusKeys(suits, "suits.json", new[]
            {
                "plateHp", "hp", "plates", "inventoryColumns", "inventoryRows",
            });
            ValidateStatusKeys(storage, "storage.json", new[]
            {
                "personalColumns", "personalRows", "cargoColumns", "cargoRows",
                "baseBoxColumns", "baseBoxRows", "quickbarSlots", "droppedItemLifetimeMinutes",
            });

            ValidateStatusKeys(character, "character.json", new[]
            {
                "downedSeconds", "crawlSpeed", "fallSafeSpeed", "fallDamagePerSpeed",
                "miningReachMeters", "miningIntervalSeconds", "miningUnitsPerInterval",
            });
            ValidatePendingIsNull(character, "character.json", "crawlSpeed", character.CrawlSpeed);
            ValidatePendingIsNull(character, "character.json", "fallSafeSpeed", character.FallSafeSpeed);
            ValidatePendingIsNull(character, "character.json", "fallDamagePerSpeed", character.FallDamagePerSpeed);
            ValidatePendingIsNull(character, "character.json", "miningReachMeters", character.MiningReachMeters);
            ValidatePendingIsNull(character, "character.json", "miningIntervalSeconds", character.MiningIntervalSeconds);
            ValidatePendingIsNull(character, "character.json", "miningUnitsPerInterval", character.MiningUnitsPerInterval);

            ValidateStatusKeys(ships, "ships.json", new[] { "maxOccupants", "basicCruiseSpeed", "destroyImpactSpeed" });
            ValidatePendingIsNull(ships, "ships.json", "basicCruiseSpeed", ships.BasicCruiseSpeed);
            ValidatePendingIsNull(ships, "ships.json", "destroyImpactSpeed", ships.DestroyImpactSpeed);

            ValidateStatusKeys(bases, "bases.json", new[] { "tanks", "doors", "boxes", "parkingSlots", "turrets", "maxProcessorTier" });

            ValidateStatusKeys(items, "items.json", new[] { "columns", "rows", "maxStack", "resourceTier" });

            ValidateTiers(resources.Tiers.Select(t => t.Tier), 4, "resources.json");
            ValidateTiers(suits.Tiers.Select(t => t.Tier), 10, "suits.json");
            ValidateTiers(bases.Tiers.Select(t => t.Tier), 10, "bases.json");

            return new BalanceData(universe, resources, suits, storage, character, ships, bases, items);
        }

        private static T Parse<T>(string json, string file) where T : class
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(json, CreateSettings())
                    ?? throw new BalanceDataException($"'{file}' está vacío.");
            }
            catch (JsonException ex)
            {
                throw new BalanceDataException($"'{file}' no es válido: {ex.Message}", ex);
            }
        }

        private static void ValidateStatusKeys(DataFile data, string file, IReadOnlyCollection<string> fields)
        {
            var missing = fields.Where(f => !data.Status.ContainsKey(f)).ToList();
            if (missing.Count > 0)
            {
                throw new BalanceDataException($"'{file}' no declara el estado de: {string.Join(", ", missing)}.");
            }

            var unknown = data.Status.Keys.Where(k => !fields.Contains(k)).ToList();
            if (unknown.Count > 0)
            {
                throw new BalanceDataException($"'{file}' declara estado de campos desconocidos: {string.Join(", ", unknown)}.");
            }
        }

        private static void ValidatePendingIsNull(DataFile data, string file, string field, object? value)
        {
            var status = data.StatusOf(field);
            if (status == DesignStatus.Pending && value != null)
            {
                throw new BalanceDataException(
                    $"'{file}': '{field}' está pendiente [P]; al decidirlo, cambia también su estado.");
            }

            if (status != DesignStatus.Pending && value == null)
            {
                throw new BalanceDataException($"'{file}': '{field}' no está pendiente y no tiene valor.");
            }
        }

        private static void ValidateTiers(IEnumerable<int> tiers, int expected, string file)
        {
            var list = tiers.ToList();
            if (!list.SequenceEqual(Enumerable.Range(1, expected)))
            {
                throw new BalanceDataException(
                    $"'{file}' debe definir los tiers 1 a {expected} en orden; tiene: {string.Join(", ", list)}.");
            }
        }
    }
}
