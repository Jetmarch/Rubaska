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

    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static readonly Dictionary<string, EnemyConfig> enemies = new Dictionary<string, EnemyConfig>();
    private static readonly Dictionary<string, WeaponConfig> weapons = new Dictionary<string, WeaponConfig>();
    private static readonly Dictionary<string, UpgradeDefinition> upgrades = new Dictionary<string, UpgradeDefinition>();

    public static PlayerConfig Player { get; } = new PlayerConfig();
    public static ExperienceConfig Experience { get; } = new ExperienceConfig();
    public static IReadOnlyDictionary<string, EnemyConfig> Enemies => enemies;
    public static IReadOnlyDictionary<string, WeaponConfig> Weapons => weapons;
    public static IReadOnlyDictionary<string, UpgradeDefinition> Upgrades => upgrades;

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