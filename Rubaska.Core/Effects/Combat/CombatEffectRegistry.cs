using System;
using System.Collections.Generic;
using System.Reflection;

namespace Rubaska.Core.Effects;

static class CombatEffectRegistry<THandler> where THandler : class
{
    private static readonly Dictionary<string, THandler> handlers =
        new Dictionary<string, THandler>(StringComparer.OrdinalIgnoreCase);

    private static bool scanned;
    private static THandler fallback;

    public static THandler Resolve(string key)
    {
        EnsureScanned();

        if (!string.IsNullOrEmpty(key) && handlers.TryGetValue(key, out THandler handler))
            return handler;

        return fallback;
    }

    private static void EnsureScanned()
    {
        if (scanned)
            return;

        scanned = true;
        RegisterAssembly(Assembly.GetExecutingAssembly());

        handlers.TryGetValue("default", out fallback);
    }

    private static void RegisterAssembly(Assembly assembly)
    {
        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            Console.WriteLine($"Failed to load some effect types: {ex.Message}");
            types = Array.FindAll(ex.Types, type => type != null);
        }

        foreach (Type type in types)
        {
            if (!typeof(THandler).IsAssignableFrom(type) || type.IsAbstract || type.IsInterface)
                continue;
            if (Activator.CreateInstance(type) is not THandler handler)
                continue;

            string key = GetKey(handler);
            if (string.IsNullOrEmpty(key))
                continue;

            if (handlers.ContainsKey(key))
                Console.WriteLine($"Combat effect '{key}' is already registered; '{type.Name}' replaces it.");

            handlers[key] = handler;
        }
    }

    private static string GetKey(THandler handler)
    {
        return handler switch
        {
            IHitEffect hit => hit.Key,
            IDeathEffect death => death.Key,
            _ => null,
        };
    }
}
