using System;
using Gum.Forms.Controls;
using Rubaska.Core;
using Rubaska.Core.Config;

namespace Rubaska.Screens;

/// <summary>
/// Picks an enemy type and batch size to spawn on a ring around the player via
/// <see cref="SpawnRequest"/>, then closes the debug menu so the wave is visible.
/// </summary>
class DebugWaveScreen : DebugScreen
{
    private static readonly int[] BatchSizes = { 10, 25, 50, 100 };

    public DebugWaveScreen(Action closeAll)
        : base("SPAWN ENEMY WAVE", closeAll)
    {
    }

    protected override void BuildUi()
    {
        var scrollViewer = new ScrollViewer
        {
            X = 120,
            Y = 60,
            Width = 560,
            Height = 376,
        };
        RootPanel.AddChild(scrollViewer);

        Button firstButton = null;
        foreach (string enemyType in GameConfig.Enemies.Keys)
        {
            string capturedType = enemyType;

            foreach (int count in BatchSizes)
            {
                int capturedCount = count;
                var button = new Button
                {
                    Width = 500,
                    Height = 34,
                    Text = $"{capturedType} x{capturedCount}",
                };
                button.Click += (s, e) =>
                {
                    EventBus.Raise(new SpawnRequest(capturedType, capturedCount, null));
                    RequestCloseAll();
                };
                button.FocusUpdate += _ => ScrollIntoView(scrollViewer, button);
                scrollViewer.InnerPanel.AddChild(button);
                firstButton ??= button;
            }
        }

        if (firstButton != null)
            firstButton.IsFocused = true;
    }
}
