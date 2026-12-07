using Rubaska.Core.Localization;

namespace Rubaska.Screens;

/// <summary>
/// The pause menu comes up over the top of the game,
/// giving the player options to resume or quit.
/// </summary>
class PauseScreen : MenuScreen
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PauseScreen"/> class.
    /// </summary>
    public PauseScreen()
        : base(Resources.Paused)
    {
        // Create our menu entries.
        MenuEntry resumeGameMenuEntry = new MenuEntry(Resources.Resume);
        MenuEntry settingsMenuEntry = new MenuEntry(Resources.Settings);
        MenuEntry quitGameMenuEntry = new MenuEntry(Resources.Quit);

        // Hook up menu event handlers.
        resumeGameMenuEntry.Selected += OnCancel;
        settingsMenuEntry.Selected += SettingsMenuEntrySelected;
        quitGameMenuEntry.Selected += QuitGameMenuEntrySelected;

        // Add entries to the menu.
        MenuEntries.Add(resumeGameMenuEntry);
        MenuEntries.Add(settingsMenuEntry);
        MenuEntries.Add(quitGameMenuEntry);
    }

    /// <summary>
    /// Event handler for when the Settings menu entry is selected. Opens the settings
    /// screen on top of the pause menu; closing it returns here.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="PlayerIndexEventArgs"/> instance containing the event data.</param>
    private void SettingsMenuEntrySelected(object sender, PlayerIndexEventArgs e)
    {
        ScreenManager.AddScreen(new SettingsScreen(), ControllingPlayer);
    }

    /// <summary>
    /// Event handler for when the Quit Game menu entry is selected.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="PlayerIndexEventArgs"/> instance containing the event data.</param>
    private void QuitGameMenuEntrySelected(object sender, PlayerIndexEventArgs e)
    {
        string message = Resources.QuitQuestion;

        MessageBoxScreen confirmQuitMessageBox = new MessageBoxScreen(message);

        confirmQuitMessageBox.Accepted += ConfirmQuitMessageBoxAccepted;

        ScreenManager.AddScreen(confirmQuitMessageBox, ControllingPlayer);
    }

    /// <summary>
    /// Event handler for when the user selects ok on the "are you sure you want to quit" message box.
    /// This uses the loading screen to transition from the game back to the main menu screen.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="PlayerIndexEventArgs"/> instance containing the event data.</param>
    private void ConfirmQuitMessageBoxAccepted(object sender, PlayerIndexEventArgs e)
    {
        LoadingScreen.Load(ScreenManager, false, null, new BackgroundScreen(), new MainMenuScreen());
    }
}