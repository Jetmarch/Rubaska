using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Rubaska.Core.Effects;
using Microsoft.Xna.Framework.Input;

namespace Rubaska.Core.Settings;

/// <summary>
/// Represents the game settings, including display, language, audio, input bindings,
/// and particle effects.
/// This class implements <see cref="INotifyPropertyChanged"/> to notify subscribers
/// when a property value changes, enabling data binding and UI updates.
/// </summary>
public class RubaskaSettings : INotifyPropertyChanged
{
    private bool fullScreen;
    private int language = 2; // Default to English for now
    private ParticleEffectType particleEffect;

    private float masterVolume = 1f;
    private float musicVolume = 1f;
    private float sfxVolume = 1f;
    private bool musicMuted;
    private bool sfxMuted;

    private Dictionary<string, string> bindings;

    /// <summary>
    /// Gets or sets whether the game is in full-screen mode.
    /// </summary>
    /// <value>
    /// <c>true</c> if the game is in full-screen mode; otherwise, <c>false</c>.
    /// </value>
    public bool FullScreen
    {
        get => fullScreen;
        set
        {
            if (fullScreen != value)
            {
                fullScreen = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets the language setting for the game.
    /// </summary>
    /// <value>
    /// An integer representing the selected language. The value corresponds to a language
    /// option in the game's localization system.
    /// </value>
    public int Language
    {
        get => language;
        set
        {
            if (language != value)
            {
                language = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets the type of particle effect used in the game.
    /// </summary>
    /// <value>
    /// A <see cref="ParticleEffectType"/> value representing the current particle effect.
    /// </value>
    public ParticleEffectType ParticleEffect
    {
        get => particleEffect;
        set
        {
            if (particleEffect != value)
            {
                particleEffect = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets the master volume applied to all game audio.
    /// </summary>
    /// <value>A value between 0 (silent) and 1 (full volume).</value>
    public float MasterVolume
    {
        get => masterVolume;
        set
        {
            if (masterVolume != value)
            {
                masterVolume = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets the music volume.
    /// </summary>
    /// <value>A value between 0 (silent) and 1 (full volume).</value>
    public float MusicVolume
    {
        get => musicVolume;
        set
        {
            if (musicVolume != value)
            {
                musicVolume = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets the sound effects volume.
    /// </summary>
    /// <value>A value between 0 (silent) and 1 (full volume).</value>
    public float SfxVolume
    {
        get => sfxVolume;
        set
        {
            if (sfxVolume != value)
            {
                sfxVolume = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether the music is muted.
    /// </summary>
    public bool MusicMuted
    {
        get => musicMuted;
        set
        {
            if (musicMuted != value)
            {
                musicMuted = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether the sound effects are muted.
    /// </summary>
    public bool SfxMuted
    {
        get => sfxMuted;
        set
        {
            if (sfxMuted != value)
            {
                sfxMuted = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets the custom keyboard bindings, keyed by input action name with the
    /// bound key name (<see cref="Keys"/>) as the value. Actions missing from the dictionary
    /// use their default binding.
    /// </summary>
    public Dictionary<string, string> Bindings
    {
        get => bindings;
        set
        {
            if (bindings != value)
            {
                bindings = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Event triggered when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler PropertyChanged;

    /// <summary>
    /// Raises the <see cref="PropertyChanged"/> event to notify subscribers that a property value has changed.
    /// </summary>
    /// <param name="propertyName">
    /// The name of the property that changed. If not provided, the name of the calling member is used.
    /// </param>
    protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}