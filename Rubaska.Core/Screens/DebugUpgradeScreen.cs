using System;
using System.Collections.Generic;
using Gum.Forms.Controls;
using Rubaska.Core;
using Rubaska.Core.Config;

namespace Rubaska.Screens;

/// <summary>
/// Scrollable list of every upgrade in Config/upgrades.json. Selecting an entry
/// applies the upgrade immediately (bypassing the upgrade board) and keeps the
/// list open so multiple upgrades can be granted in one visit.
/// </summary>
class DebugUpgradeScreen : DebugScreen
{
    private readonly UpgradeManager upgrades;
    private readonly List<UpgradeDefinition> upgradeList;
    private Label detailsLabel;

    public DebugUpgradeScreen(UpgradeManager upgrades, Action closeAll)
        : base("GRANT UPGRADE", closeAll)
    {
        this.upgrades = upgrades;
        upgradeList = new List<UpgradeDefinition>(GameConfig.Upgrades.Values);
    }

    protected override void BuildUi()
    {
        var scrollViewer = new ScrollViewer
        {
            X = 90,
            Y = 60,
            Width = 620,
            Height = 320,
        };
        RootPanel.AddChild(scrollViewer);

        Button firstButton = null;
        foreach (UpgradeDefinition upgrade in upgradeList)
        {
            UpgradeDefinition captured = upgrade;
            var button = new Button
            {
                Width = 560,
                Height = 32,
                Text = FormatButtonText(captured),
            };
            button.Click += (s, e) =>
            {
                upgrades.Apply(captured);
                button.Text = FormatButtonText(captured);
                ShowDetails(captured);
            };
            button.FocusUpdate += _ =>
            {
                ScrollIntoView(scrollViewer, button);
                ShowDetails(captured);
            };
            scrollViewer.InnerPanel.AddChild(button);
            firstButton ??= button;
        }

        detailsLabel = new Label
        {
            X = 90,
            Y = 392,
            Width = 620,
            Height = 48,
            Text = "",
        };
        RootPanel.AddChild(detailsLabel);

        if (firstButton != null)
        {
            firstButton.IsFocused = true;
            ShowDetails(upgradeList[0]);
        }
        else
        {
            detailsLabel.Text = "No upgrades loaded.";
        }
    }

    private string FormatButtonText(UpgradeDefinition upgrade)
    {
        int stacks = upgrades.GetStackCount(upgrade.Id);
        string stackSuffix = stacks > 0 ? $"  (owned: {stacks})" : "";
        return $"[{upgrade.Target}] {upgrade.Name}{stackSuffix}";
    }

    private void ShowDetails(UpgradeDefinition upgrade)
    {
        string weapon = upgrade.Weapon != null ? $" | weapon: {upgrade.Weapon}" : "";
        detailsLabel.Text = $"{upgrade.Id} ({upgrade.Effect}{weapon})\n{upgrade.Description}";
    }
}
