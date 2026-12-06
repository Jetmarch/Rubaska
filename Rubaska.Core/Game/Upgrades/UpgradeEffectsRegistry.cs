using System;
using System.Collections.Generic;
using System.Reflection;

namespace Rubaska.Core.Upgrades;

/// <summary>
/// Maps upgrade effect keys to <see cref="IUpgradeEffect"/> handlers. The core
/// assembly is scanned lazily on first use; a future plugin loader can pass
/// additional assemblies to <see cref="RegisterAssembly"/> so plugins
/// contribute new effects without changes to this project.
/// </summary>
static class UpgradeEffectsRegistry
{
    private static readonly Dictionary<string, IUpgradeEffect> effects =
        new Dictionary<string, IUpgradeEffect>(StringComparer.OrdinalIgnoreCase);

    private static bool coreAssemblyScanned;

    public static bool TryGetEffect(string effectKey, out IUpgradeEffect effect)
    {
        if (!coreAssemblyScanned)
        {
            coreAssemblyScanned = true;
            RegisterAssembly(Assembly.GetExecutingAssembly());
        }

        return effects.TryGetValue(effectKey, out effect);
    }

    /// <summary>
    /// Instantiates every concrete <see cref="IUpgradeEffect"/> implementation
    /// found in the assembly and registers it under its effect key.
    /// A later registration replaces an earlier one with the same key,
    /// so plugins may override built-in effects.
    /// </summary>
    public static void RegisterAssembly(Assembly assembly)
    {
        foreach (Type type in GetLoadableTypes(assembly))
        {
            if (!typeof(IUpgradeEffect).IsAssignableFrom(type) || type.IsAbstract || type.IsInterface)
                continue;
            if (Activator.CreateInstance(type) is not IUpgradeEffect effect)
                continue;

            if (effects.ContainsKey(effect.Effect))
                Console.WriteLine($"Upgrade effect '{effect.Effect}' is already registered; '{type.Name}' replaces it.");

            effects[effect.Effect] = effect;
        }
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