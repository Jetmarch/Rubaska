using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Rubaska.Core;
using Rubaska.Core.Config;
using Rubaska.Core.Localization;

namespace Rubaska.Screens;

/// <summary>
/// Lists the playable characters loaded from Config/characters/ and shows
/// the highlighted character's description, starting weapon and stats.
/// Selecting a character opens the mission select screen.
/// </summary>
class CharacterSelectScreen : MenuScreen
{
    private readonly List<string> characterTypes;

    public CharacterSelectScreen()
        : base(Resources.SelectCharacter)
    {
        characterTypes = GameConfig.Characters
            .OrderBy(pair => pair.Value.Name)
            .Select(pair => pair.Key)
            .ToList();

        foreach (string type in characterTypes)
        {
            CharacterConfig character = GameConfig.GetCharacter(type);

            MenuEntry entry = new MenuEntry(string.IsNullOrEmpty(character.Name) ? type : character.Name);
            entry.Selected += CharacterSelected;
            MenuEntries.Add(entry);
        }
    }

    private void CharacterSelected(object sender, PlayerIndexEventArgs e)
    {
        string characterType = characterTypes[MenuEntries.IndexOf((MenuEntry)sender)];
        ScreenManager.AddScreen(new MissionSelectScreen(characterType), e.PlayerIndex);
    }

    public override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);

        CharacterConfig character = GameConfig.GetCharacter(characterTypes[SelectedEntry]);
        DrawEntryDetails(BuildDetails(character));
    }

    private static List<string> BuildDetails(CharacterConfig character)
    {
        List<string> lines = new List<string>();

        if (!string.IsNullOrEmpty(character.Description))
            lines.Add(character.Description);

        string weaponName = GameConfig.GetWeapon(character.StartingPassiveWeapon)?.Name;
        if (weaponName != null)
            lines.Add($"{Resources.Weapon}: {weaponName}");

        string activeWeaponName = GameConfig.GetWeapon(character.StartingActiveWeapon)?.Name;
        if (activeWeaponName != null)
            lines.Add($"{Resources.ActiveWeapon}: {activeWeaponName}");

        float speed = character.Speed ?? GameConfig.Player.Speed;
        float maxHealth = character.MaxHealth ?? GameConfig.Player.MaxHealth;
        lines.Add($"{Resources.Speed}: {speed:0}   {Resources.Health}: {maxHealth:0}");

        PlayerStats stats = character.Stats;
        AddMultiplierLine(lines, Resources.Damage, stats.DamageMultiplier);
        AddMultiplierLine(lines, Resources.Cooldown, stats.CooldownMultiplier);
        AddMultiplierLine(lines, Resources.Area, stats.AreaMultiplier);
        AddMultiplierLine(lines, Resources.MoveSpeed, stats.MoveSpeedMultiplier);
        AddMultiplierLine(lines, Resources.ProjectileSpeed, stats.ProjectileSpeedMultiplier);

        if (stats.ProjectileCountBonus != 0)
            lines.Add($"{Resources.Projectiles} {FormatSigned(stats.ProjectileCountBonus)}");
        if (stats.MaxHealthBonus != 0)
            lines.Add($"{Resources.Health} {FormatSigned(stats.MaxHealthBonus)}");

        return lines;
    }

    private static void AddMultiplierLine(List<string> lines, string label, float multiplier)
    {
        float percent = (multiplier - 1f) * 100f;
        if (Math.Abs(percent) < 0.01f)
            return;

        lines.Add($"{label} {FormatSigned(percent)}%");
    }

    private static string FormatSigned(float value)
    {
        return value > 0 ? $"+{value:0}" : $"{value:0}";
    }
}
