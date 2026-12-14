using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rubaska.Core.Config;

/// <summary>
/// Loads gameplay balance settings (player and enemy types) from JSON files in the
/// "Config" directory next to the executable. Missing or invalid files fall back to
/// the default values defined in <see cref="PlayerConfig"/> and <see cref="EnemyConfig"/>.
/// Reloading copies values into the existing config instances, so live game objects
/// pick up changes without a restart.
/// </summary>
static class GameConfig
{
    public const string DefaultEnemyType = "monsterA";
    public const string DefaultCharacterType = "rubaska";

    internal static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static readonly Dictionary<string, EnemyConfig> enemies = new Dictionary<string, EnemyConfig>();
    private static readonly Dictionary<string, WeaponConfig> weapons = new Dictionary<string, WeaponConfig>();
    private static readonly Dictionary<string, ItemConfig> items = new Dictionary<string, ItemConfig>();
    private static readonly Dictionary<string, UpgradeDefinition> upgrades = new Dictionary<string, UpgradeDefinition>();
    private static readonly Dictionary<string, CharacterConfig> characters = new Dictionary<string, CharacterConfig>();
    private static readonly Dictionary<string, MissionConfig> missions = new Dictionary<string, MissionConfig>();
    private static readonly List<UpgradeShape> shapes = new List<UpgradeShape>();

    public static PlayerConfig Player { get; } = new PlayerConfig();
    public static ExperienceConfig Experience { get; } = new ExperienceConfig();
    public static IReadOnlyDictionary<string, EnemyConfig> Enemies => enemies;
    public static IReadOnlyDictionary<string, WeaponConfig> Weapons => weapons;
    public static IReadOnlyDictionary<string, ItemConfig> Items => items;
    public static IReadOnlyDictionary<string, UpgradeDefinition> Upgrades => upgrades;
    public static IReadOnlyDictionary<string, CharacterConfig> Characters => characters;
    public static IReadOnlyDictionary<string, MissionConfig> Missions => missions;

    /// <summary>Shape pool for level-up cards, loaded from Config/shapes.json.</summary>
    public static IReadOnlyList<UpgradeShape> Shapes => shapes;

    private static string ConfigDirectory => Path.Combine(AppContext.BaseDirectory, "Config");

    public static void Load()
    {
        Player.CopyFrom(LoadFile(Path.Combine(ConfigDirectory, "player.json"), new PlayerConfig()));
        Experience.CopyFrom(LoadFile(Path.Combine(ConfigDirectory, "experience.json"), new ExperienceConfig()));

        string enemiesDirectory = Path.Combine(ConfigDirectory, "enemies");
        if (Directory.Exists(enemiesDirectory))
        {
            foreach (string file in Directory.GetFiles(enemiesDirectory, "*.json"))
            {
                string type = Path.GetFileNameWithoutExtension(file);
                EnemyConfig loaded = LoadFile(file, new EnemyConfig());

                if (enemies.TryGetValue(type, out EnemyConfig existing))
                    existing.CopyFrom(loaded);
                else
                    enemies[type] = loaded;
            }
        }

        if (!enemies.ContainsKey(DefaultEnemyType))
            enemies.Add(DefaultEnemyType, new EnemyConfig());

        upgrades.Clear();
        Dictionary<string, UpgradeDefinition> loadedUpgrades =
            LoadFile(Path.Combine(ConfigDirectory, "upgrades.json"), new Dictionary<string, UpgradeDefinition>());
        foreach (KeyValuePair<string, UpgradeDefinition> pair in loadedUpgrades)
        {
            pair.Value.Id = pair.Key;
            upgrades.Add(pair.Key, pair.Value);
        }

        shapes.Clear();
        Dictionary<string, string[]> loadedShapes =
            LoadFile(Path.Combine(ConfigDirectory, "shapes.json"), new Dictionary<string, string[]>());
        foreach (KeyValuePair<string, string[]> pair in loadedShapes)
        {
            if (UpgradeShape.TryParse(pair.Key, pair.Value, out UpgradeShape shape))
                shapes.Add(shape);
            else
                Console.WriteLine($"Invalid shape '{pair.Key}' in shapes.json. Entry skipped.");
        }

        string weaponsDirectory = Path.Combine(ConfigDirectory, "weapons");
        if (Directory.Exists(weaponsDirectory))
        {
            foreach (string file in Directory.GetFiles(weaponsDirectory, "*.json"))
            {
                string type = Path.GetFileNameWithoutExtension(file);
                WeaponConfig loaded = LoadFile(file, new WeaponConfig());

                if (weapons.TryGetValue(type, out WeaponConfig existing))
                    existing.CopyFrom(loaded);
                else
                    weapons[type] = loaded;
            }
        }

        string itemsDirectory = Path.Combine(ConfigDirectory, "items");
        if (Directory.Exists(itemsDirectory))
        {
            foreach (string file in Directory.GetFiles(itemsDirectory, "*.json"))
            {
                string type = Path.GetFileNameWithoutExtension(file);
                ItemConfig loaded = LoadFile(file, new ItemConfig());

                if (items.TryGetValue(type, out ItemConfig existing))
                    existing.CopyFrom(loaded);
                else
                    items[type] = loaded;
            }
        }

        string charactersDirectory = Path.Combine(ConfigDirectory, "characters");
        if (Directory.Exists(charactersDirectory))
        {
            foreach (string file in Directory.GetFiles(charactersDirectory, "*.json"))
            {
                string type = Path.GetFileNameWithoutExtension(file);
                CharacterConfig loaded = LoadFile(file, new CharacterConfig());

                if (characters.TryGetValue(type, out CharacterConfig existing))
                    existing.CopyFrom(loaded);
                else
                    characters[type] = loaded;
            }
        }

        if (!characters.ContainsKey(DefaultCharacterType))
            characters.Add(DefaultCharacterType, new CharacterConfig());

        string missionsDirectory = Path.Combine(ConfigDirectory, "missions");
        if (Directory.Exists(missionsDirectory))
        {
            foreach (string file in Directory.GetFiles(missionsDirectory, "*.json"))
            {
                string id = Path.GetFileNameWithoutExtension(file);
                MissionConfig loaded = LoadFile(file, new MissionConfig());

                if (missions.TryGetValue(id, out MissionConfig existing))
                    existing.CopyFrom(loaded);
                else
                    missions[id] = loaded;
            }
        }

        if (missions.Count == 0)
            missions.Add("mission1", new MissionConfig { Name = "Mission 1" });
    }

    public static EnemyConfig GetEnemy(string type)
    {
        if (type != null && enemies.TryGetValue(type, out EnemyConfig config))
            return config;

        return enemies[DefaultEnemyType];
    }

    public static WeaponConfig GetWeapon(string type)
    {
        if (type != null && weapons.TryGetValue(type, out WeaponConfig config))
            return config;

        return null;
    }

    public static ItemConfig GetItem(string type)
    {
        if (type != null && items.TryGetValue(type, out ItemConfig config))
            return config;

        return null;
    }

    public static CharacterConfig GetCharacter(string type)
    {
        if (type != null && characters.TryGetValue(type, out CharacterConfig config))
            return config;

        return characters[DefaultCharacterType];
    }

    public static MissionConfig GetMission(string id)
    {
        if (id != null && missions.TryGetValue(id, out MissionConfig config))
            return config;

        return null;
    }

    private static T LoadFile<T>(string path, T fallback) where T : new()
    {
        try
        {
            if (!File.Exists(path))
                return fallback;

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<T>(json, JsonOptions) ?? fallback;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Failed to load config '{path}': {ex.Message}. Using default values.");
            return fallback;
        }
    }
}