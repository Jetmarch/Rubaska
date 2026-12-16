using System;
using System.Collections.Generic;

namespace Rubaska.Core.Config;

/// <summary>
/// Settings for the libpd synthesis engine: real-time voice pool, OpenAL
/// streaming buffer layout, category gains, offline-baked SoundEffects and
/// hit/death sound routing. Lives in Config/audio.json and reloads with R.
/// </summary>
class AudioConfig
{
    public int SampleRate { get; set; } = 48000;
    public int MaxVoices { get; set; } = 16;
    public int StreamBufferCount { get; set; } = 5;
    public int StreamBufferFrames { get; set; } = 512;
    public float SynthGain { get; set; } = 0.8f;

    public Dictionary<string, float> CategoryGains { get; set; } = new Dictionary<string, float>();
    public Dictionary<string, BakedSoundConfig> Baked { get; set; } = new Dictionary<string, BakedSoundConfig>();
    public Dictionary<string, SynthSoundConfig> Synth { get; set; } = new Dictionary<string, SynthSoundConfig>();
    public Dictionary<string, string> HitSounds { get; set; } = new Dictionary<string, string>();
    public Dictionary<string, string> DeathSounds { get; set; } = new Dictionary<string, string>();

    /// <summary>Legacy Content/Sounds assets played when a key has no baked libpd patch yet.</summary>
    public Dictionary<string, string> Fallbacks { get; set; } = new Dictionary<string, string>();

    public float GetCategoryGain(string category)
    {
        if (category != null && CategoryGains.TryGetValue(category, out float gain))
            return MathF.Max(0f, gain);

        return 1f;
    }

    public void CopyFrom(AudioConfig other)
    {
        SampleRate = other.SampleRate;
        MaxVoices = other.MaxVoices;
        StreamBufferCount = other.StreamBufferCount;
        StreamBufferFrames = other.StreamBufferFrames;
        SynthGain = other.SynthGain;

        CopyDictionary(other.CategoryGains, CategoryGains);
        CopyDictionary(other.Baked, Baked);
        CopyDictionary(other.Synth, Synth);
        CopyDictionary(other.HitSounds, HitSounds);
        CopyDictionary(other.DeathSounds, DeathSounds);
        CopyDictionary(other.Fallbacks, Fallbacks);
    }

    private static void CopyDictionary<T>(Dictionary<string, T> source, Dictionary<string, T> target)
    {
        target.Clear();
        foreach (KeyValuePair<string, T> pair in source)
            target.Add(pair.Key, pair.Value);
    }
}

class BakedSoundConfig
{
    public string Patch { get; set; } = "";
    public float Duration { get; set; } = 0.5f;
    public float Gain { get; set; } = 1f;
}

class SynthSoundConfig
{
    public string Patch { get; set; } = "";

    /// <summary>Expected one-shot length in seconds; zero or negative makes the voice a continuous loop until stopped.</summary>
    public float Duration { get; set; } = 0.5f;

    public float Gain { get; set; } = 1f;
    public string Category { get; set; } = "sfx";

    /// <summary>Voice-stealing priority when the pool is full; loops and player feedback should outrank ambient ticks.</summary>
    public int Priority { get; set; }
}
