using System;
using Rubaska.Core.Config;

namespace Rubaska.Core.Items;

/// <summary>
/// Creates item instances from a config, picking the behavior class by the
/// config's "behavior" field. Unknown behaviors are rejected (return null).
/// </summary>
static class ItemFactory
{
    public static Item Create(string type, ItemConfig config)
    {
        switch (config.Behavior)
        {
            case "shield":
                return new ShieldItem(type, config);
            case "medCapsule":
                return new MedCapsuleItem(type, config);
            default:
                Console.WriteLine($"Unknown item behavior '{config.Behavior}' for item '{type}'.");
                return null;
        }
    }
}
