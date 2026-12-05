using System;
using Rubaska.Core.Localization;
using Rubaska.Core.Settings;
using Microsoft.Xna.Framework;

namespace Rubaska.Screens;

class MainMenuScreen : MenuScreen
{
    private SettingsManager<RubaskaSettings> settingsManager;
    private MenuEntry playMenuEntry;
    private MenuEntry settingsMenuEntry;
    private MenuEntry aboutMenuEntry;
    private MenuEntry exitMenuEntry;

    public MainMenuScreen()
        : base(Resources.MainMenu)
    {
        playMenuEntry = new MenuEntry(Resources.Play);
        settingsMenuEntry = new MenuEntry(Resources.Settings);
        aboutMenuEntry = new MenuEntry(Resources.About);
        exitMenuEntry = new MenuEntry(Resources.Exit);

        playMenuEntry.Selected += PlayMenuEntrySelected;
        settingsMenuEntry.Selected += SettingsMenuEntrySelected;
        aboutMenuEntry.Selected += AboutMenuEntrySelected;
        exitMenuEntry.Selected += OnCancel;

        MenuEntries.Add(playMenuEntry);
        MenuEntries.Add(settingsMenuEntry);
        MenuEntries.Add(aboutMenuEntry);
        MenuEntries.Add(exitMenuEntry);
    }

    private void SetLanguageText()
    {
        aboutMenuEntry.Text = Resources.About;
        playMenuEntry.Text = Resources.Play;
        settingsMenuEntry.Text = Resources.Settings;
        exitMenuEntry.Text = Resources.Exit;

        Title = "Rubaska";
    }

    public override void LoadContent()
    {
        base.LoadContent();

        settingsManager ??= ScreenManager.Game.Services.GetService<SettingsManager<RubaskaSettings>>();
        settingsManager.Settings.PropertyChanged += (s, e) =>
        {
            SetLanguageText();
        };

        SetLanguageText();
    }

    void PlayMenuEntrySelected(object sender, PlayerIndexEventArgs e)
    {
        var toastMessageBox = new MessageBoxScreen(Resources.LetsGo, false, new TimeSpan(0, 0, 1), true);
        toastMessageBox.Accepted += (s, args) =>
        {
            LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, new GameplayScreen());
        };
        ScreenManager.AddScreen(toastMessageBox, e.PlayerIndex);
    }

    void SettingsMenuEntrySelected(object sender, PlayerIndexEventArgs e)
    {
        ScreenManager.AddScreen(new SettingsScreen(), e.PlayerIndex);
    }

    void AboutMenuEntrySelected(object sender, PlayerIndexEventArgs e)
    {
        ScreenManager.AddScreen(new AboutScreen(), e.PlayerIndex);
    }

    protected override void OnCancel(PlayerIndex playerIndex)
    {
        string message = Resources.ExitQuestion;

        MessageBoxScreen confirmExitMessageBox = new MessageBoxScreen(message);

        confirmExitMessageBox.Accepted += ConfirmExitMessageBoxAccepted;

        ScreenManager.AddScreen(confirmExitMessageBox, playerIndex);
    }

    void ConfirmExitMessageBoxAccepted(object sender, PlayerIndexEventArgs e)
    {
        ScreenManager.Game.Exit();
    }
}
