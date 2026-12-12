using System.Collections.Generic;

namespace Rubaska.Core;

/// <summary>
/// Named movement-speed multipliers from external sources (e.g. an equipped
/// weapon). Kept separate from <see cref="PlayerStats.MoveSpeedMultiplier"/>
/// so temporary or equipment-based slows stack cleanly with upgrades and are
/// removed when their source goes away. Distinct sources multiply together.
/// </summary>
class SpeedModifierSet
{
    private readonly Dictionary<object, float> modifiers = new Dictionary<object, float>();

    public float CombinedMultiplier { get; private set; } = 1f;

    public void Set(object source, float multiplier)
    {
        modifiers[source] = multiplier;
        Recalculate();
    }

    public void Remove(object source)
    {
        if (modifiers.Remove(source))
            Recalculate();
    }

    public void Clear()
    {
        modifiers.Clear();
        CombinedMultiplier = 1f;
    }

    private void Recalculate()
    {
        float result = 1f;
        foreach (float multiplier in modifiers.Values)
            result *= multiplier;
        CombinedMultiplier = result;
    }
}
