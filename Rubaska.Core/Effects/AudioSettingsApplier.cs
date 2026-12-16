using System;
using Rubaska.Core.Audio;
using Rubaska.Core.Settings;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;

namespace Rubaska.Core.Effects;

/// <summary>
/// Pushes the audio-related values of <see cref="RubaskaSettings"/> into the MonoGame audio
/// APIs (<see cref="MediaPlayer.Volume"/> for music, <see cref="SoundEffect.MasterVolume"/>
/// for sound effects) and into the libpd/OpenAL synthesis stream.
/// </summary>
public static class AudioSettingsApplier
{
    /// <summary>
    /// Applies the current volume and mute settings.
    /// </summary>
    internal static void Apply(RubaskaSettings settings, IAudioService audio = null)
    {
        float master = Math.Clamp(settings.MasterVolume, 0f, 1f);

        float music = master * Math.Clamp(settings.MusicVolume, 0f, 1f);
        if (settings.MusicMuted)
        {
            music = 0f;
        }

        float sfx = master * Math.Clamp(settings.SfxVolume, 0f, 1f);
        if (settings.SfxMuted)
        {
            sfx = 0f;
        }

        MediaPlayer.Volume = music;
        SoundEffect.MasterVolume = sfx;
        audio?.ApplySettings(settings);
    }
}
