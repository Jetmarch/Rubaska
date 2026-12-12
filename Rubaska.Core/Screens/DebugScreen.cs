using System;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RenderingLibrary.Graphics;
using Rubaska.Core.Inputs;
using ScreenManager = Rubaska.ScreenManagers.ScreenManager;

namespace Rubaska.Screens;

/// <summary>
/// Base class for code-only Gum debug screens: owns the dimmed root panel,
/// title and bottom hint, hides and disables itself while covered by another
/// screen (Gum processes input outside the screen stack), and handles Back/F1.
/// </summary>
abstract class DebugScreen : GameScreen
{
    protected const float ScreenWidth = 800f;

    private readonly string title;
    private readonly Action closeAll;

    protected Panel RootPanel { get; private set; }

    public event Action Closed;

    protected DebugScreen(string title, Action closeAll = null)
    {
        this.title = title;
        this.closeAll = closeAll;

        TransitionOnTime = TimeSpan.Zero;
        TransitionOffTime = TimeSpan.Zero;
    }

    public override void LoadContent()
    {
        base.LoadContent();

        RootPanel = new Panel
        {
            Width = ScreenManager.BASE_BUFFER_WIDTH,
            Height = ScreenManager.BASE_BUFFER_HEIGHT,
        };

        RootPanel.AddChild(new RectangleRuntime
        {
            Width = ScreenManager.BASE_BUFFER_WIDTH,
            Height = ScreenManager.BASE_BUFFER_HEIGHT,
            FillColor = new Color(0, 0, 0, 210),
            IsFilled = true,
        });

        RootPanel.AddChild(CreateCenteredLabel(title, 14f, 36f));

        BuildUi();

        RootPanel.AddChild(CreateCenteredLabel(
            "F1 / Esc: Back    Arrows / Stick: Navigate    Enter / A: Select", 450f, 24f));

        RootPanel.AddToRoot();
    }

    protected abstract void BuildUi();

    protected static Label CreateCenteredLabel(string text, float y, float height)
    {
        var label = new Label
        {
            X = 0,
            Y = y,
            Width = ScreenWidth,
            Height = height,
            Text = text,
        };
        if (label.TextComponent is TextRuntime textRuntime)
            textRuntime.HorizontalAlignment = HorizontalAlignment.Center;
        return label;
    }

    protected static void ScrollIntoView(ScrollViewer scrollViewer, FrameworkElement element)
    {
        double viewportHeight = scrollViewer.Height - 24f;
        double rowTop = element.Visual.Y;
        double rowBottom = rowTop + element.Visual.Height;
        double current = scrollViewer.VerticalScrollBarValue;

        if (rowTop < current)
            scrollViewer.VerticalScrollBarValue = rowTop;
        else if (rowBottom > current + viewportHeight)
            scrollViewer.VerticalScrollBarValue = rowBottom - viewportHeight;
    }

    protected void SetCovered(bool covered)
    {
        if (RootPanel == null)
            return;

        RootPanel.IsVisible = !covered;
        RootPanel.IsEnabled = !covered;
    }

    protected void RequestCloseAll()
    {
        if (closeAll != null)
            closeAll();
        else
            ExitScreen();
    }

    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);

        if (RootPanel == null)
            return;

        bool visible = !coveredByOtherScreen && !IsExiting && ScreenState != ScreenState.Hidden;
        RootPanel.IsVisible = visible;
        RootPanel.IsEnabled = visible && IsActive;
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        base.HandleInput(gameTime, inputState);

        if (inputState.IsNewKeyPress(Keys.F1, ControllingPlayer, out _))
        {
            RequestCloseAll();
            return;
        }

        if (inputState.IsMenuCancel(ControllingPlayer, out _))
            ExitScreen();
    }

    public override void UnloadContent()
    {
        if (RootPanel != null)
        {
            FrameworkElementExt.RemoveFromRoot(RootPanel);
            RootPanel = null;
        }

        Closed?.Invoke();
        base.UnloadContent();
    }
}
