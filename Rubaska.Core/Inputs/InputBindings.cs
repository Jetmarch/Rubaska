using System;
using Rubaska.Core.Settings;
using Microsoft.Xna.Framework.Input;

namespace Rubaska.Core.Inputs;

/// <summary>
/// The rebindable input actions of the game.
/// </summary>
public enum InputAction
{
    MoveUp,
    MoveDown,
    MoveLeft,
    MoveRight,
    Confirm,
    Cancel,
    Pause,
    Attack,
    Reload,
    Dash,
    UseItem,
}

/// <summary>
/// Resolves the key bound to each <see cref="InputAction"/>. Custom bindings are read from
/// <see cref="RubaskaSettings.Bindings"/>; actions without a stored binding fall back to
/// <see cref="GetDefault"/>.
/// </summary>
public static class InputBindings
{
    private static RubaskaSettings settings;

    /// <summary>
    /// The number of rebindable actions, used for display lists.
    /// </summary>
    public static readonly int ActionCount = Enum.GetValues<InputAction>().Length;

    /// <summary>
    /// Supplies the settings instance bindings are read from and written to. Must be called once
    /// before any binding is queried.
    /// </summary>
    public static void Initialize(RubaskaSettings rubaskaSettings)
    {
        settings = rubaskaSettings;
    }

    /// <summary>
    /// Returns the key currently bound to the given action (custom binding or default).
    /// </summary>
    public static Keys Get(InputAction action)
    {
        if (settings?.Bindings != null &&
            settings.Bindings.TryGetValue(action.ToString(), out string keyName) &&
            Enum.TryParse(keyName, out Keys key) &&
            key != Keys.None)
        {
            return key;
        }

        return GetDefault(action);
    }

    /// <summary>
    /// Returns the built-in default key for the given action.
    /// </summary>
    public static Keys GetDefault(InputAction action) => action switch
    {
        InputAction.MoveUp => Keys.W,
        InputAction.MoveDown => Keys.S,
        InputAction.MoveLeft => Keys.A,
        InputAction.MoveRight => Keys.D,
        InputAction.Confirm => Keys.Enter,
        InputAction.Cancel => Keys.Escape,
        InputAction.Pause => Keys.Escape,
        InputAction.Attack => Keys.Space,
        InputAction.Reload => Keys.T,
        InputAction.Dash => Keys.LeftShift,
        InputAction.UseItem => Keys.E,
        _ => Keys.None,
    };

    /// <summary>
    /// Assigns a custom key to the action, persisting it in the settings. If another action was
    /// already bound to the key, the two bindings are swapped so the key stays in use exactly once.
    /// </summary>
    public static void Set(InputAction action, Keys key)
    {
        if (settings == null || key == Keys.None)
        {
            return;
        }

        settings.Bindings ??= new System.Collections.Generic.Dictionary<string, string>();

        foreach (InputAction other in Enum.GetValues<InputAction>())
        {
            if (other != action && Get(other) == key)
            {
                Keys displaced = Get(action);
                if (displaced == GetDefault(other))
                {
                    settings.Bindings.Remove(other.ToString());
                }
                else
                {
                    settings.Bindings[other.ToString()] = displaced.ToString();
                }
            }
        }

        if (key == GetDefault(action))
        {
            settings.Bindings.Remove(action.ToString());
        }
        else
        {
            settings.Bindings[action.ToString()] = key.ToString();
        }
    }

    /// <summary>
    /// Removes all custom bindings, returning every action to its default key.
    /// </summary>
    public static void ResetToDefaults()
    {
        settings?.Bindings?.Clear();
    }

    /// <summary>
    /// Returns the localized display name for the action.
    /// </summary>
    public static string GetDisplayName(InputAction action) => action switch
    {
        InputAction.MoveUp => Localization.Resources.ActionMoveUp,
        InputAction.MoveDown => Localization.Resources.ActionMoveDown,
        InputAction.MoveLeft => Localization.Resources.ActionMoveLeft,
        InputAction.MoveRight => Localization.Resources.ActionMoveRight,
        InputAction.Confirm => Localization.Resources.ActionConfirm,
        InputAction.Cancel => Localization.Resources.ActionCancel,
        InputAction.Pause => Localization.Resources.ActionPause,
        InputAction.Attack => Localization.Resources.ActionAttack,
        InputAction.Reload => Localization.Resources.ActionReload,
        InputAction.Dash => Localization.Resources.ActionDash,
        InputAction.UseItem => Localization.Resources.ActionUseItem,
        _ => action.ToString(),
    };
}
