using System;
using System.Collections.Generic;
using System.Globalization;
using Gum;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using Rubaska.Core.Audio;
using Rubaska.Core.Effects;
using Rubaska.Core.Inputs;
using Rubaska.Core.Localization;
using Rubaska.Core.Settings;
using Rubaska.ScreenManagers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Rubaska.Screens;

/// <summary>
/// The settings screen is brought up over the top of the main menu screen or the pause
/// menu, and lets the user configure game, sound, and controls options. The UI is built
/// with Gum (code-only, built-in V3 visuals) and renders in the same 800x480 virtual
/// resolution as the rest of the game.
/// </summary>
class SettingsScreen : GameScreen
{
    private Panel rootPanel;
    private Label titleLabel;

    private ToggleButton gameTab;
    private ToggleButton soundTab;
    private ToggleButton controlsTab;
    private readonly List<ToggleButton> tabButtons = new List<ToggleButton>();
    private readonly List<Panel> tabPages = new List<Panel>();

    // Game tab
    private Button fullscreenButton;
    private Button languageButton;
    private Button particleEffectButton;

    // Sound tab
    private Slider masterVolumeSlider;
    private Slider musicVolumeSlider;
    private Slider sfxVolumeSlider;
    private Label masterVolumeValueLabel;
    private Label musicVolumeValueLabel;
    private Label sfxVolumeValueLabel;
    private ToggleButton muteMusicToggle;
    private ToggleButton muteSfxToggle;

    // Controls tab
    private Label gamepadHintLabel;
    private Button resetBindingsButton;
    private readonly Dictionary<InputAction, Button> bindingButtons = new Dictionary<InputAction, Button>();

    private Button backButton;

    private GraphicsDeviceManager gdm;
    private SettingsManager<RubaskaSettings> settingsManager;
    private ParticleManager particleManager;
    private IAudioService audio;
    private int selectedTabIndex = -1;

    private List<CultureInfo> languages;
    private int currentLanguage;
    private static ParticleEffectType currentParticleEffect = ParticleEffectType.Fireworks;

    private InputAction? capturingAction;
    private bool skipCaptureFrame;

    private bool syncingControls;

    /// <summary>
    /// Gets the currently selected particle effect type.
    /// </summary>
    public static ParticleEffectType CurrentParticleEffect { get => currentParticleEffect; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsScreen"/> class.
    /// </summary>
    public SettingsScreen()
    {
        IsPopup = true;
        TransitionOnTime = TimeSpan.Zero;
        TransitionOffTime = TimeSpan.Zero;
    }

    /// <summary>
    /// Loads content for the settings screen, builds the Gum UI, and sets initial values.
    /// </summary>
    public override void LoadContent()
    {
        base.LoadContent();

        gdm ??= ScreenManager.Game.Services.GetService<GraphicsDeviceManager>();
        settingsManager ??= ScreenManager.Game.Services.GetService<SettingsManager<RubaskaSettings>>();
        particleManager ??= ScreenManager.Game.Services.GetService<ParticleManager>();
        audio ??= ScreenManager.Game.Services.GetService<IAudioService>();

        List<CultureInfo> cultures = LocalizationManager.GetSupportedCultures();
        languages = new List<CultureInfo>(cultures);
        currentLanguage = settingsManager.Settings.Language;
        if (currentLanguage < 0 || currentLanguage >= languages.Count)
        {
            currentLanguage = 0;
        }
        currentParticleEffect = settingsManager.Settings.ParticleEffect;

        settingsManager.Settings.PropertyChanged += SettingsPropertyChanged;

        BuildUi();
        SelectTab(0);
        RefreshTexts();

        gameTab.IsFocused = true;
    }

    /// <summary>
    /// Unloads content and removes the Gum UI from the root.
    /// </summary>
    public override void UnloadContent()
    {
        settingsManager.Settings.PropertyChanged -= SettingsPropertyChanged;
        capturingAction = null;

        if (rootPanel != null)
        {
            FrameworkElementExt.RemoveFromRoot(rootPanel);
            rootPanel = null;
        }

        tabButtons.Clear();
        tabPages.Clear();
        bindingButtons.Clear();
    }

    /// <summary>
    /// Updates the settings screen, including particle effects.
    /// </summary>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);

        particleManager.Update(gameTime);
    }

    /// <summary>
    /// Handles input: binding capture on the controls tab, Esc to close the screen.
    /// </summary>
    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        if (capturingAction.HasValue)
        {
            if (skipCaptureFrame)
            {
                // The key press that started the capture must not bind itself.
                skipCaptureFrame = false;
                return;
            }

            Keys[] pressed = inputState.CurrentKeyboardStates[0].GetPressedKeys();
            Keys[] previouslyPressed = inputState.LastKeyboardStates[0].GetPressedKeys();

            foreach (Keys key in pressed)
            {
                if (Array.IndexOf(previouslyPressed, key) >= 0)
                {
                    continue;
                }

                if (key == Keys.Escape)
                {
                    capturingAction = null;
                    RefreshBindingTexts();
                    return;
                }

                InputBindings.Set(capturingAction.Value, key);
                settingsManager.Save();
                capturingAction = null;
                RefreshBindingTexts();
                return;
            }

            // While capturing, swallow all other input (including Esc-to-close).
            return;
        }

        base.HandleInput(gameTime, inputState);

        if (inputState.IsMenuCancel(ControllingPlayer, out _))
        {
            audio?.PlayCue("uiBack");
            ExitScreen();
        }
    }

    /// <summary>
    /// Draws the particle preview behind the Gum UI.
    /// </summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;

        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, ScreenManager.GlobalTransformation);

        particleManager.Draw(spriteBatch);

        spriteBatch.End();
    }

    private void SettingsPropertyChanged(object sender, EventArgs e)
    {
        RefreshTexts();
        settingsManager.Save();
    }

    private void BuildUi()
    {
        const float pageX = 60;
        const float pageY = 106;
        const float pageWidth = 680;
        const float pageHeight = 334;

        rootPanel = new Panel
        {
            Width = ScreenManager.BASE_BUFFER_WIDTH,
            Height = ScreenManager.BASE_BUFFER_HEIGHT,
        };
        rootPanel.AddToRoot();

        var dimRectangle = new RectangleRuntime
        {
            Width = ScreenManager.BASE_BUFFER_WIDTH,
            Height = ScreenManager.BASE_BUFFER_HEIGHT,
            FillColor = new Color(0, 0, 0, 190),
            IsFilled = true,
        };
        rootPanel.AddChild(dimRectangle);

        titleLabel = new Label
        {
            X = 0,
            Y = 14,
            Width = ScreenManager.BASE_BUFFER_WIDTH,
            Height = 40,
        };
        if (titleLabel.TextComponent is TextRuntime titleText)
        {
            titleText.HorizontalAlignment = RenderingLibrary.Graphics.HorizontalAlignment.Center;
        }
        rootPanel.AddChild(titleLabel);

        gameTab = CreateTab(Resources.SettingsTabGame);
        soundTab = CreateTab(Resources.SettingsTabSound);
        controlsTab = CreateTab(Resources.SettingsTabControls);

        var gamePage = new Panel { X = pageX, Y = pageY, Width = pageWidth, Height = pageHeight };
        var soundPage = new Panel { X = pageX, Y = pageY, Width = pageWidth, Height = pageHeight };
        var controlsPage = new Panel { X = pageX, Y = pageY, Width = pageWidth, Height = pageHeight };
        rootPanel.AddChild(gamePage);
        rootPanel.AddChild(soundPage);
        rootPanel.AddChild(controlsPage);
        tabPages.Add(gamePage);
        tabPages.Add(soundPage);
        tabPages.Add(controlsPage);

        BuildGamePage(gamePage);
        BuildSoundPage(soundPage);
        BuildControlsPage(controlsPage);

        backButton = new Button
        {
            X = 320,
            Y = 446,
            Width = 160,
            Height = 30,
        };
        backButton.Click += (s, e) =>
        {
            audio?.PlayCue("uiBack");
            ExitScreen();
        };
        rootPanel.AddChild(backButton);
    }

    private ToggleButton CreateTab(string text)
    {
        int index = tabButtons.Count;

        var tab = new ToggleButton
        {
            X = 120 + index * 190,
            Y = 62,
            Width = 180,
            Height = 38,
        };
        tab.Click += (s, e) => SelectTab(index);
        rootPanel.AddChild(tab);
        tabButtons.Add(tab);
        return tab;
    }

    private void BuildGamePage(Panel page)
    {
        fullscreenButton = new Button
        {
            X = 130,
            Y = 40,
            Width = 420,
            Height = 40,
        };
        fullscreenButton.Click += (s, e) => ToggleFullscreen();
        page.AddChild(fullscreenButton);

        languageButton = new Button
        {
            X = 130,
            Y = 130,
            Width = 420,
            Height = 40,
        };
        languageButton.Click += (s, e) => CycleLanguage();
        page.AddChild(languageButton);

        particleEffectButton = new Button
        {
            X = 130,
            Y = 220,
            Width = 420,
            Height = 40,
        };
        particleEffectButton.Click += (s, e) => CycleParticleEffect();
        page.AddChild(particleEffectButton);
    }

    private void BuildSoundPage(Panel page)
    {
        masterVolumeSlider = CreateVolumeRow(page, 20, Resources.MasterVolume, out masterVolumeValueLabel);
        musicVolumeSlider = CreateVolumeRow(page, 70, Resources.MusicVolume, out musicVolumeValueLabel);
        sfxVolumeSlider = CreateVolumeRow(page, 120, Resources.SfxVolume, out sfxVolumeValueLabel);

        muteMusicToggle = new ToggleButton
        {
            X = 90,
            Y = 210,
            Width = 240,
            Height = 40,
        };
        muteMusicToggle.Checked += (s, e) => { if (!syncingControls) { settingsManager.Settings.MusicMuted = true; audio?.PlayCue("uiSelect"); } };
        muteMusicToggle.Unchecked += (s, e) => { if (!syncingControls) { settingsManager.Settings.MusicMuted = false; audio?.PlayCue("uiSelect"); } };
        page.AddChild(muteMusicToggle);

        muteSfxToggle = new ToggleButton
        {
            X = 350,
            Y = 210,
            Width = 240,
            Height = 40,
        };
        muteSfxToggle.Checked += (s, e) => { if (!syncingControls) { settingsManager.Settings.SfxMuted = true; audio?.PlayCue("uiSelect"); } };
        muteSfxToggle.Unchecked += (s, e) => { if (!syncingControls) { settingsManager.Settings.SfxMuted = false; audio?.PlayCue("uiSelect"); } };
        page.AddChild(muteSfxToggle);

        syncingControls = true;
        masterVolumeSlider.Value = (int)(settingsManager.Settings.MasterVolume * 100);
        musicVolumeSlider.Value = (int)(settingsManager.Settings.MusicVolume * 100);
        sfxVolumeSlider.Value = (int)(settingsManager.Settings.SfxVolume * 100);
        muteMusicToggle.IsChecked = settingsManager.Settings.MusicMuted;
        muteSfxToggle.IsChecked = settingsManager.Settings.SfxMuted;
        syncingControls = false;

        masterVolumeSlider.ValueChanged += (s, e) =>
        {
            if (!syncingControls)
            {
                settingsManager.Settings.MasterVolume = (float)masterVolumeSlider.Value / 100f;
            }
        };
        musicVolumeSlider.ValueChanged += (s, e) =>
        {
            if (!syncingControls)
            {
                settingsManager.Settings.MusicVolume = (float)musicVolumeSlider.Value / 100f;
            }
        };
        sfxVolumeSlider.ValueChanged += (s, e) =>
        {
            if (!syncingControls)
            {
                settingsManager.Settings.SfxVolume = (float)sfxVolumeSlider.Value / 100f;
                audio?.PlayCue("uiMove", gain: 0.5f);
            }
        };
    }

    private Slider CreateVolumeRow(Panel page, float y, string labelText, out Label valueLabel)
    {
        var label = new Label
        {
            X = 40,
            Y = y,
            Width = 220,
            Height = 36,
            Text = labelText,
        };
        page.AddChild(label);

        var slider = new Slider
        {
            X = 270,
            Y = y,
            Width = 300,
            Height = 36,
            Minimum = 0,
            Maximum = 100,
        };
        page.AddChild(slider);

        valueLabel = new Label
        {
            X = 585,
            Y = y,
            Width = 70,
            Height = 36,
        };
        page.AddChild(valueLabel);

        return slider;
    }

    private void BuildControlsPage(Panel page)
    {
        float y = 0;
        foreach (InputAction action in Enum.GetValues<InputAction>())
        {
            var label = new Label
            {
                X = 100,
                Y = y,
                Width = 280,
                Height = 24,
                Text = InputBindings.GetDisplayName(action),
            };
            page.AddChild(label);

            var button = new Button
            {
                X = 400,
                Y = y,
                Width = 200,
                Height = 24,
            };
            InputAction captured = action;
            button.Click += (s, e) => StartCapture(captured);
            page.AddChild(button);
            bindingButtons[action] = button;

            y += 26;
        }

        gamepadHintLabel = new Label
        {
            X = 100,
            Y = y + 2,
            Width = 480,
            Height = 22,
        };
        page.AddChild(gamepadHintLabel);

        resetBindingsButton = new Button
        {
            X = 240,
            Y = y + 26,
            Width = 200,
            Height = 28,
        };
        resetBindingsButton.Click += (s, e) =>
        {
            InputBindings.ResetToDefaults();
            settingsManager.Save();
            RefreshBindingTexts();
        };
        page.AddChild(resetBindingsButton);
    }

    private void StartCapture(InputAction action)
    {
        capturingAction = action;
        skipCaptureFrame = true;
        bindingButtons[action].Text = Resources.PressAnyKey;
    }

    private void SelectTab(int index)
    {
        if (selectedTabIndex >= 0 && selectedTabIndex != index)
            audio?.PlayCue("uiMove");
        selectedTabIndex = index;

        for (int i = 0; i < tabButtons.Count; i++)
        {
            tabButtons[i].IsChecked = i == index;
            tabPages[i].IsVisible = i == index;
        }
    }

    private void RefreshTexts()
    {
        titleLabel.Text = Resources.Settings;

        gameTab.Text = Resources.SettingsTabGame;
        soundTab.Text = Resources.SettingsTabSound;
        controlsTab.Text = Resources.SettingsTabControls;

        fullscreenButton.Text = string.Format(Resources.DisplayMode,
            gdm.IsFullScreen ? Resources.FullScreen : Resources.Windowed);

        var selectedLanguage = languages[currentLanguage].DisplayName;
        if (selectedLanguage.Contains("Invariant"))
        {
            selectedLanguage = Resources.English;
        }
        languageButton.Text = Resources.Language + selectedLanguage;

        particleEffectButton.Text = Resources.ParticleEffect + currentParticleEffect;

        muteMusicToggle.Text = Resources.MuteMusic;
        muteSfxToggle.Text = Resources.MuteSfx;

        masterVolumeValueLabel.Text = ((int)masterVolumeSlider.Value).ToString();
        musicVolumeValueLabel.Text = ((int)musicVolumeSlider.Value).ToString();
        sfxVolumeValueLabel.Text = ((int)sfxVolumeSlider.Value).ToString();

        gamepadHintLabel.Text = Resources.GamepadFixedHint;
        resetBindingsButton.Text = Resources.ResetBindings;

        backButton.Text = Resources.Back;

        RefreshBindingTexts();
    }

    private void RefreshBindingTexts()
    {
        foreach (var pair in bindingButtons)
        {
            pair.Value.Text = InputBindings.Get(pair.Key).ToString();
        }
    }

    private void ToggleFullscreen()
    {
        gdm.ToggleFullScreen();
        settingsManager.Settings.FullScreen = gdm.IsFullScreen;
    }

    private void CycleLanguage()
    {
        currentLanguage = (currentLanguage + 1) % languages.Count;

        var selectedLanguage = languages[currentLanguage].Name;
        LocalizationManager.SetCulture(selectedLanguage);

        settingsManager.Settings.Language = currentLanguage;
    }

    private void CycleParticleEffect()
    {
        currentParticleEffect++;

        if (currentParticleEffect > ParticleEffectType.Sparkles)
        {
            currentParticleEffect = 0;
        }

        settingsManager.Settings.ParticleEffect = currentParticleEffect;

        particleManager.Emit(100, currentParticleEffect);
    }
}
