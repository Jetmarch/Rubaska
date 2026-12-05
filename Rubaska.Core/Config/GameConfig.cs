using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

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
    };

    private static readonly Dictionary<string, EnemyConfig> enemies = new Dictionary<string, EnemyConfig>();

    public static PlayerConfig Player { get; } = new PlayerConfig();
    public static IReadOnlyDictionary<string, EnemyConfig> Enemies => enemies;

    private static string ConfigDirectory => Path.Combine(AppContext.BaseDirectory, "Config");

    public static void Load()
    {
        Player.CopyFrom(LoadFile(Path.Combine(ConfigDirectory, "player.json"), new PlayerConfig()));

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
    }

    public static EnemyConfig GetEnemy(string type)
    {
        if (type != null && enemies.TryGetValue(type, out EnemyConfig config))
            return config;

        return enemies[DefaultEnemyType];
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