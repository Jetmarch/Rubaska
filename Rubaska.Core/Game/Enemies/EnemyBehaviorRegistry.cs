using System;
using System.Collections.Generic;
using System.Reflection;

namespace Rubaska.Core.Enemies;

/// <summary>
/// Maps movement/attack keys to behavior types. The core assembly is scanned
/// lazily on first use; a future plugin loader can pass additional assemblies
/// to <see cref="RegisterAssembly"/> so plugins contribute new behaviors
/// without changes to this project. Behaviors are stateful, so the registry
/// stores types and creates a fresh instance per enemy; unknown keys fall
/// back to the defaults (walk / contact).
/// </summary>
static class EnemyBehaviorRegistry
{
    private const string DefaultMovement = "walk";
    private const string DefaultAttack = "contact";

    private static readonly Dictionary<string, Type> movements = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Type> attacks = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);

    private static bool coreAssemblyScanned;

    public static IEnemyMovement CreateMovement(string key)
    {
        EnsureScanned();

        if (key != null && movements.TryGetValue(key, out Type type))
            return (IEnemyMovement)Activator.CreateInstance(type);

        if (!string.Equals(key, DefaultMovement, StringComparison.OrdinalIgnoreCase))
            Console.WriteLine($"Unknown enemy movement '{key}', falling back to '{DefaultMovement}'.");

        return (IEnemyMovement)Activator.CreateInstance(movements[DefaultMovement]);
    }

    public static IEnemyAttack CreateAttack(string key)
    {
        EnsureScanned();

        if (key != null && attacks.TryGetValue(key, out Type type))
            return (IEnemyAttack)Activator.CreateInstance(type);

        if (!string.Equals(key, DefaultAttack, StringComparison.OrdinalIgnoreCase))
            Console.WriteLine($"Unknown enemy attack '{key}', falling back to '{DefaultAttack}'.");

        return (IEnemyAttack)Activator.CreateInstance(attacks[DefaultAttack]);
    }

    /// <summary>
    /// Registers every concrete <see cref="IEnemyMovement"/> and
    /// <see cref="IEnemyAttack"/> implementation found in the assembly under
    /// its key. A later registration replaces an earlier one with the same
    /// key, so plugins may override built-in behaviors.
    /// </summary>
    public static void RegisterAssembly(Assembly assembly)
    {
        foreach (Type type in GetLoadableTypes(assembly))
        {
            if (type.IsAbstract || type.IsInterface)
                continue;

            if (typeof(IEnemyMovement).IsAssignableFrom(type)
                && Activator.CreateInstance(type) is IEnemyMovement movement)
                Register(movements, type, movement.Movement);

            if (typeof(IEnemyAttack).IsAssignableFrom(type)
                && Activator.CreateInstance(type) is IEnemyAttack attack)
                Register(attacks, type, attack.Attack);
        }
    }

    private static void Register(Dictionary<string, Type> behaviors, Type type, string key)
    {
        if (behaviors.ContainsKey(key))
            Console.WriteLine($"Enemy behavior '{key}' is already registered; '{type.Name}' replaces it.");

        behaviors[key] = type;
    }

    private static void EnsureScanned()
    {
        if (coreAssemblyScanned)
            return;

        coreAssemblyScanned = true;
        RegisterAssembly(Assembly.GetExecutingAssembly());
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            Console.WriteLine($"Failed to load some types from assembly '{assembly.GetName().Name}': {ex.Message}");
            return Array.FindAll(ex.Types, type => type != null);
        }
    }
}
