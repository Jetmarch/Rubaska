using System;
using Gum.Forms.Controls;
using Rubaska.Core;

namespace Rubaska.Screens;

/// <summary>
/// Root debug menu opened with F1 during gameplay (the game is paused while it
/// is on the screen stack): toggles invulnerability, grants a level-up, opens
/// the upgrade grant list or the enemy wave spawner.
/// </summary>
class DebugMenuScreen : DebugScreen
{
    private const float Spacing = 12f;

    private readonly Player player;
    private readonly UpgradeManager upgrades;
    private Button invulnerabilityButton;
    private DebugScreen activeSubmenu;

    public DebugMenuScreen(Player player, UpgradeManager upgrades)
        : base("DEBUG MENU")
    {
        this.player = player;
        this.upgrades = upgrades;
    }

    protected override void BuildUi()
    {
        const float buttonWidth = 320f;
        const float buttonHeight = 40f;
        float x = (ScreenWidth - buttonWidth) / 2f;
        float y = 100f;

        invulnerabilityButton = AddMenuButton(ref y, x, buttonWidth, buttonHeight, GetInvulnerabilityText(), ToggleInvulnerability);
        AddMenuButton(ref y, x, buttonWidth, buttonHeight, "Level Up", TriggerLevelUp);
        AddMenuButton(ref y, x, buttonWidth, buttonHeight, "Upgrades...", () => OpenSubmenu(new DebugUpgradeScreen(upgrades, CloseAll)));
        AddMenuButton(ref y, x, buttonWidth, buttonHeight, "Enemy Wave...", () => OpenSubmenu(new DebugWaveScreen(CloseAll)));
        AddMenuButton(ref y, x, buttonWidth, buttonHeight, "Close", ExitScreen);

        invulnerabilityButton.IsFocused = true;
    }

    private Button AddMenuButton(ref float y, float x, float width, float height, string text, Action onClick)
    {
        var button = new Button
        {
            X = x,
            Y = y,
            Width = width,
            Height = height,
            Text = text,
        };
        button.Click += (s, e) => onClick();
        RootPanel.AddChild(button);
        y += height + Spacing;
        return button;
    }

    private string GetInvulnerabilityText()
    {
        return $"Invulnerability: {(player.DebugInvulnerable ? "ON" : "OFF")}";
    }

    private void ToggleInvulnerability()
    {
        player.DebugInvulnerable = !player.DebugInvulnerable;
        invulnerabilityButton.Text = GetInvulnerabilityText();
    }

    private void TriggerLevelUp()
    {
        player.AddExperience(player.ExperienceToNextLevel - player.Experience);
        CloseAll();
    }

    private void OpenSubmenu(DebugScreen submenu)
    {
        activeSubmenu = submenu;
        submenu.Closed += () =>
        {
            if (ReferenceEquals(activeSubmenu, submenu))
                activeSubmenu = null;
        };

        SetCovered(true);
        ScreenManager.AddScreen(submenu, ControllingPlayer);
    }

    private void CloseAll()
    {
        activeSubmenu?.ExitScreen();
        activeSubmenu = null;
        ExitScreen();
    }
}
