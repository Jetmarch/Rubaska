using System;
using System.Collections.Generic;
using System.Globalization;
using Gum;
using Gum.Forms;
using Gum.Forms.Controls;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Effects;
using Rubaska.Core.Inputs;
using Rubaska.Core.Localization;
using Rubaska.Core.Settings;
using Rubaska.ScreenManagers;
using Rubaska.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RenderingLibrary;

namespace Rubaska.Core
{
    /// <summary>
    /// The main class for the game, responsible for managing game components, settings, 
    /// and platform-specific configurations.
    /// </summary>
    /// <remarks>
    /// This class is the entry point for the game and handles initialization, content loading,
    /// and screen management.
    /// </remarks>}
    public class RubaskaGame : Game
    {
        // Resources for drawing.
        private GraphicsDeviceManager graphicsDeviceManager;

        // Manages the game's screen transitions and screens.
        private ScreenManager screenManager;

        // Manages game settings, such as preferences and configurations.
        private SettingsManager<RubaskaSettings> settingsManager;

        // Manages leaderboard data for tracking high scores and achievements.
        private SettingsManager<RubaskaLeaderboard> leaderboardManager;

        // Texture for rendering particles.
        private Texture2D particleTexture;

        // Manages particle effects in the game.
        private ParticleManager particleManager;

        // Synthesizes and streams libpd audio, and plays baked/legacy sound effects.
        private LibPdAudioService audioService;

        /// <summary>
        /// Indicates if the game is running on a mobile platform.
        /// </summary>
        public readonly static bool IsMobile = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

        /// <summary>
        /// Indicates if the game is running on a desktop platform.
        /// </summary>
        public readonly static bool IsDesktop = OperatingSystem.IsMacOS() || OperatingSystem.IsLinux() || OperatingSystem.IsWindows();

        /// <summary>
        /// Initializes a new instance of the game. Configures platform-specific settings, 
        /// initializes services like settings and leaderboard managers, and sets up the 
        /// screen manager for screen transitions.
        /// </summary>
        public RubaskaGame()
        {
            graphicsDeviceManager = new GraphicsDeviceManager(this);

            // Load gameplay balance settings (player and enemy parameters) from JSON configs.
            GameConfig.Load();

            // Share GraphicsDeviceManager as a service.
            Services.AddService(typeof(GraphicsDeviceManager), graphicsDeviceManager);

            // Determine the appropriate settings storage based on the platform.
            ISettingsStorage storage;
            if (IsMobile)
            {
                storage = new MobileSettingsStorage();
                graphicsDeviceManager.IsFullScreen = true;
                IsMouseVisible = false;
            }
            else if (IsDesktop)
            {
                storage = new DesktopSettingsStorage();
                graphicsDeviceManager.IsFullScreen = false;
                graphicsDeviceManager.PreferredBackBufferWidth = 1280;
                graphicsDeviceManager.PreferredBackBufferHeight = 768;
                IsMouseVisible = true;
            }
            else
            {
                throw new PlatformNotSupportedException();
            }

            // Initialize settings and leaderboard managers.
            settingsManager = new SettingsManager<RubaskaSettings>(storage);
            Services.AddService(typeof(SettingsManager<RubaskaSettings>), settingsManager);

            // Rebindable input actions read their custom bindings from the loaded settings.
            InputBindings.Initialize(settingsManager.Settings);

            // Initialize the libpd audio service and share it as a game service.
            audioService = new LibPdAudioService();
            Services.AddService(typeof(IAudioService), audioService);

            // Apply audio settings now and whenever they change later.
            AudioSettingsApplier.Apply(settingsManager.Settings, audioService);
            settingsManager.Settings.PropertyChanged += (s, e) => AudioSettingsApplier.Apply(settingsManager.Settings, audioService);

            leaderboardManager = new SettingsManager<RubaskaLeaderboard>(storage);
            Services.AddService(typeof(SettingsManager<RubaskaLeaderboard>), leaderboardManager);

            Content.RootDirectory = "Content";

            // Configure screen orientations.
            graphicsDeviceManager.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;

            // Initialize the screen manager.
            screenManager = new ScreenManager(this);
            Components.Add(screenManager);
        }

        /// <summary>
        /// Initializes the game, including setting up localization and adding the 
        /// initial screens to the ScreenManager.
        /// </summary>
        protected override void Initialize()
        {
            base.Initialize();

            // Load supported languages and set the default language.
            List<CultureInfo> cultures = LocalizationManager.GetSupportedCultures();
            var languages = new List<CultureInfo>();
            for (int i = 0; i < cultures.Count; i++)
            {
                languages.Add(cultures[i]);
            }
            var selectedLanguage = languages[settingsManager.Settings.Language].Name;
            LocalizationManager.SetCulture(selectedLanguage);

            // Initialize Gum (code-only, built-in V3 visuals) on the same 800x480 virtual
            // resolution the rest of the game renders at.
            var gum = GumService.Default;
            gum.Initialize(this, DefaultVisualsVersion.V3);
            gum.CanvasWidth = ScreenManager.BASE_BUFFER_WIDTH;
            gum.CanvasHeight = ScreenManager.BASE_BUFFER_HEIGHT;
            gum.UseKeyboardDefaults();
            gum.UseGamepadDefaults();

            // Add background and main menu screens.
            screenManager.AddScreen(new BackgroundScreen(), null);
            screenManager.AddScreen(new MainMenuScreen(), null);
        }

        /// <summary>
        /// Updates the Gum camera so Gum UI is letterboxed exactly like the game content,
        /// then lets Gum process input and animations, then updates the game components.
        /// </summary>
        protected override void Update(GameTime gameTime)
        {
            SyncGumCamera();

            if (GumService.Default.IsInitialized)
            {
                GumService.Default.Update(gameTime);
            }

            base.Update(gameTime);

            EventBus.Flush();

            audioService.Update(gameTime);
        }

        /// <summary>
        /// Draws the game components (screens) followed by the Gum UI on top.
        /// </summary>
        protected override void Draw(GameTime gameTime)
        {
            base.Draw(gameTime);

            if (GumService.Default.IsInitialized)
            {
                GumService.Default.Draw();
            }
        }

        /// <summary>
        /// Aligns the Gum camera with the ScreenManager's letterbox transformation so Gum UI
        /// in 800x480 virtual units fills the same area as the scaled game content, and mouse
        /// input maps back through the camera into virtual units.
        /// </summary>
        private void SyncGumCamera()
        {
            Matrix transformation = screenManager.GlobalTransformation;
            float scale = transformation.M11;
            if (scale <= 0)
            {
                return;
            }

            Camera camera = SystemManagers.Default.Renderer.Camera;
            camera.Zoom = scale;
            camera.X = -transformation.M41 / scale;
            camera.Y = -transformation.M42 / scale;
        }

        /// <summary>
        /// Loads game content, such as textures and particle systems.
        /// </summary>
        protected override void LoadContent()
        {
            base.LoadContent();

            // Load a texture for particles and initialize the particle manager.
            particleTexture = Content.Load<Texture2D>("Sprites/blank");
            particleManager = new ParticleManager(particleTexture, new Vector2(400, 200));

            // Share the particle manager as a service.
            Services.AddService(typeof(ParticleManager), particleManager);

            // Bake configured libpd patches and start the OpenAL synth stream.
            audioService.Initialize(Content);
            AudioSettingsApplier.Apply(settingsManager.Settings, audioService);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                audioService?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}