using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using LibPDBinding.Managed;
using LibPDBinding.Managed.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Rubaska.Core.Config;
using Rubaska.Core.Settings;

namespace Rubaska.Core.Audio;

/// <summary>
/// Default <see cref="IAudioService"/> backed by a single long-lived LibPDBinding
/// <see cref="Pd"/> instance. Short static patches can be baked into MonoGame
/// <see cref="SoundEffect"/>s; live patches are hosted as [switch~]-gated slots in
/// Audio/Patches/Main.pd and streamed through OpenAL once per frame. Missing patches
/// degrade gracefully to legacy Content/Sounds effects or silence.
/// </summary>
sealed class LibPdAudioService : IAudioService
{
    private const int PdBlockSize = 64;
    private const float BakeTailFadeSeconds = 0.015f;
    private const string RackPatchFileName = "Main.pd";
    private const string LibPdNativeLibrary = "libpdcsharp";

    // LibPDBinding 0.15.0 registers its internal print hook delegate with native
    // libpd without rooting it, so after a full GC the delegate is collected and
    // the next libpd print (any error/warning) terminates the process with
    // "callback was made on a garbage collected delegate". Installing our own hook
    // replaces the binding's dead one; the static field roots it for good.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void LibPdPrintHook(string text);

    [DllImport(LibPdNativeLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern void libpd_set_printhook(LibPdPrintHook hook);

    private static readonly LibPdPrintHook PrintHook = OnLibPdPrint;

    // LibPDBinding 0.15.0's Pd.Dispose()/Messaging finalizers are unsafe with multiple
    // instances; keeping every Pd instance rooted for the process lifetime avoids both
    // native free_instance crashes and GC-thread hook finalization.
    private static readonly List<Pd> RootedInstances = new List<Pd>();

    private Pd pd;
    private ContentManager content;
    private Patch rackPatch;
    private LibPdVoice[] voices = Array.Empty<LibPdVoice>();
    private bool rackReady;

    private readonly Dictionary<string, SoundEffect> bakedSounds = new Dictionary<string, SoundEffect>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SoundEffect> fallbackSounds = new Dictionary<string, SoundEffect>(StringComparer.OrdinalIgnoreCase);

    private OpenAlStreamOutput streamOutput;
    private float[] synthBuffer = Array.Empty<float>();
    private float lastAppliedGain = 1f;
    private long startCounter;
    private bool initialized;

    private static string PatchesDirectory => Path.Combine(AppContext.BaseDirectory, "Audio", "Patches");

    public bool IsAvailable => initialized;

    public void Initialize(ContentManager content)
    {
        if (initialized)
            return;

        this.content = content;

        try
        {
            AudioConfig config = GameConfig.Audio;
            int sampleRate = Math.Max(8000, config.SampleRate);
            string[] searchPaths = BuildSearchPaths();

            pd = new Pd(0, 2, sampleRate, searchPaths);
            RootedInstances.Add(pd);
            InstallPrintHook();

            LoadFallbackSounds(config);
            BakeAll(config, sampleRate);
            LoadRack(config, sampleRate);

            int streamFrames = Math.Max(PdBlockSize, (config.StreamBufferFrames / PdBlockSize) * PdBlockSize);
            synthBuffer = new float[streamFrames * 2];
            streamOutput = new OpenAlStreamOutput(sampleRate, config.StreamBufferCount, streamFrames, RenderPcm);
            if (!streamOutput.Initialize())
            {
                Console.WriteLine("LibPdAudioService: OpenAL stream unavailable; real-time synth disabled.");
                streamOutput.Dispose();
                streamOutput = null;
            }

            initialized = true;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or PdProcessException)
        {
            Console.WriteLine($"LibPdAudioService failed to initialize: {ex.Message}");
            initialized = false;
        }
    }

    public void ApplySettings(RubaskaSettings settings)
    {
        if (settings == null)
            return;

        float master = MathHelper.Clamp(settings.MasterVolume, 0f, 1f);
        float sfx = master * MathHelper.Clamp(settings.SfxVolume, 0f, 1f);
        if (settings.SfxMuted)
            sfx = 0f;

        lastAppliedGain = sfx * MathF.Max(0f, GameConfig.Audio.SynthGain);
        streamOutput?.SetGain(lastAppliedGain);
    }

    public void Update(GameTime gameTime)
    {
        streamOutput?.Update();
    }

    public void PlayBaked(string key, float volume = 1f, float pitch = 0f, float pan = 0f)
    {
        if (!initialized || string.IsNullOrEmpty(key))
            return;

        SoundEffect sound = null;
        if (!bakedSounds.TryGetValue(key, out sound) && !fallbackSounds.TryGetValue(key, out sound))
            return;

        sound.Play(
            MathHelper.Clamp(volume, 0f, 1f),
            MathHelper.Clamp(pitch, -1f, 1f),
            MathHelper.Clamp(pan, -1f, 1f));
    }

    public ISynthVoice PlaySynth(string key, float gain = 1f, float pan = 0f, Action<ISynthVoice> configure = null)
    {
        if (!initialized || !rackReady || string.IsNullOrEmpty(key))
            return null;

        if (!GameConfig.Audio.Synth.TryGetValue(key, out SynthSoundConfig soundConfig))
            return null;

        LibPdVoice slot = AcquireVoice(soundConfig.Priority);
        if (slot == null)
            return null;

        slot.Start(key, soundConfig, gain, pan, GameConfig.Audio.GetCategoryGain(soundConfig.Category), ++startCounter, configure);
        return slot;
    }

    public void StopAllSynth()
    {
        for (int i = 0; i < voices.Length; i++)
            voices[i].Stop(0.03f);
    }

    public void Reload()
    {
        if (!initialized)
            return;

        StopAllSynth();
        rackPatch?.Dispose();
        rackPatch = null;
        rackReady = false;

        foreach (SoundEffect sound in bakedSounds.Values)
            sound.Dispose();
        bakedSounds.Clear();

        AudioConfig config = GameConfig.Audio;
        int sampleRate = Math.Max(8000, config.SampleRate);

        BakeAll(config, sampleRate);
        LoadRack(config, sampleRate);
        streamOutput?.SetGain(lastAppliedGain);
    }

    private void LoadFallbackSounds(AudioConfig config)
    {
        foreach (KeyValuePair<string, string> pair in config.Fallbacks)
        {
            if (string.IsNullOrWhiteSpace(pair.Value))
                continue;

            try
            {
                fallbackSounds[pair.Key] = content.Load<SoundEffect>(pair.Value);
            }
            catch (ContentLoadException ex)
            {
                Console.WriteLine($"Audio fallback '{pair.Value}' for '{pair.Key}' could not be loaded: {ex.Message}");
            }
        }
    }

    private LibPdVoice AcquireVoice(int priority)
    {
        LibPdVoice oldestSameOrLower = null;

        for (int i = 0; i < voices.Length; i++)
        {
            LibPdVoice voice = voices[i];
            if (!voice.IsActive)
                return voice;

            if (voice.Priority > priority)
                continue;

            if (oldestSameOrLower == null
                || voice.Priority < oldestSameOrLower.Priority
                || (voice.Priority == oldestSameOrLower.Priority && voice.StartOrder < oldestSameOrLower.StartOrder))
            {
                oldestSameOrLower = voice;
            }
        }

        oldestSameOrLower?.ForceRelease();
        return oldestSameOrLower;
    }

    private void LoadRack(AudioConfig config, int sampleRate)
    {
        string rackPath = ResolvePatchPath(RackPatchFileName);
        if (rackPath == null)
        {
            voices = Array.Empty<LibPdVoice>();
            rackReady = false;
            return;
        }

        rackPatch = pd.LoadPatch(rackPath);
        if (rackPatch == null)
        {
            rackReady = false;
            return;
        }

        pd.Start();
        int voiceCount = Math.Clamp(config.MaxVoices, 1, 32);
        voices = new LibPdVoice[voiceCount];
        for (int i = 0; i < voiceCount; i++)
        {
            voices[i] = new LibPdVoice(pd, i, sampleRate);
            voices[i].BindRack(rackPatch.DollarZero);
        }

        rackReady = true;
    }

    private int RenderPcm(short[] pcmBuffer, int frames)
    {
        bool anyActive = false;
        for (int i = 0; i < voices.Length; i++)
        {
            if (voices[i].IsActive)
            {
                anyActive = true;
                break;
            }
        }

        if (!anyActive || !rackReady)
        {
            Array.Clear(pcmBuffer, 0, frames * 2);
            return frames;
        }

        if (frames * 2 > synthBuffer.Length)
            Array.Resize(ref synthBuffer, frames * 2);

        pd.Process(frames / PdBlockSize, Array.Empty<float>(), synthBuffer);

        for (int i = 0; i < frames * 2; i++)
            pcmBuffer[i] = (short)MathF.Round(SoftClip(synthBuffer[i]) * 32767f);

        for (int i = 0; i < voices.Length; i++)
            voices[i].Advance(frames);

        return frames;
    }

    private static float SoftClip(float sample)
    {
        const float knee = 0.8f;
        float magnitude = MathF.Abs(sample);
        if (magnitude <= knee)
            return sample;

        float excess = magnitude - knee;
        float clipped = knee + (1f - knee) * (1f - MathF.Exp(-excess / (1f - knee)));
        return sample < 0f ? -clipped : clipped;
    }

    private void BakeAll(AudioConfig config, int sampleRate)
    {
        foreach (KeyValuePair<string, BakedSoundConfig> pair in config.Baked)
        {
            string patchPath = ResolvePatchPath(pair.Value.Patch);
            if (patchPath == null)
                continue;

            try
            {
                SoundEffect sound = BakePatch(patchPath, pair.Value.Duration, pair.Value.Gain, sampleRate);
                if (sound != null)
                    bakedSounds[pair.Key] = sound;
            }
            catch (Exception ex) when (ex is PdProcessException or IOException or InvalidOperationException)
            {
                Console.WriteLine($"Failed to bake sound '{pair.Key}' from '{patchPath}': {ex.Message}");
            }
        }
    }

    private SoundEffect BakePatch(string patchPath, float duration, float gain, int sampleRate)
    {
        int totalFrames = Math.Max(PdBlockSize, (int)MathF.Ceiling(MathF.Max(0.02f, duration) * sampleRate));
        int fadeFrames = Math.Min(totalFrames / 4, (int)(BakeTailFadeSeconds * sampleRate));

        Patch patch = pd.LoadPatch(patchPath);
        if (patch == null)
            return null;

        pd.Start();
        try
        {
            pd.Messaging.Send("gain", new Float(MathF.Max(0f, gain)));
        }
        catch (PdProcessException)
        {
        }
        pd.Messaging.Send("trigger", new Bang());

        int chunkFrames = PdBlockSize * 8;
        var input = Array.Empty<float>();
        var output = new float[chunkFrames * 2];
        var pcm = new byte[totalFrames * 2 * sizeof(short)];
        int framesWritten = 0;

        while (framesWritten < totalFrames)
        {
            int framesThisChunk = Math.Min(chunkFrames, totalFrames - framesWritten);
            Array.Clear(output, 0, output.Length);
            pd.Process(framesThisChunk / PdBlockSize, input, output);

            for (int i = 0; i < framesThisChunk; i++)
            {
                float fade = 1f;
                int absoluteFrame = framesWritten + i;
                if (absoluteFrame >= totalFrames - fadeFrames && fadeFrames > 0)
                    fade = (totalFrames - absoluteFrame) / (float)fadeFrames;

                int byteIndex = (absoluteFrame * 2) * sizeof(short);
                short left = (short)MathF.Round(SoftClip(output[i * 2] * fade) * 32767f);
                short right = (short)MathF.Round(SoftClip(output[i * 2 + 1] * fade) * 32767f);

                pcm[byteIndex] = (byte)(left & 0xFF);
                pcm[byteIndex + 1] = (byte)((left >> 8) & 0xFF);
                pcm[byteIndex + 2] = (byte)(right & 0xFF);
                pcm[byteIndex + 3] = (byte)((right >> 8) & 0xFF);
            }

            framesWritten += framesThisChunk;
        }

        patch.Dispose();
        return new SoundEffect(pcm, sampleRate, AudioChannels.Stereo);
    }

    private static string[] BuildSearchPaths()
    {
        string root = PatchesDirectory;
        var paths = new List<string> { root };
        if (Directory.Exists(root))
        {
            foreach (string dir in Directory.GetDirectories(root))
                paths.Add(dir);
        }

        return paths.ToArray();
    }

    private static string ResolvePatchPath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return null;

        string fullPath = Path.GetFullPath(Path.Combine(PatchesDirectory, relativePath));
        return File.Exists(fullPath) ? fullPath : null;
    }

    private static void InstallPrintHook()
    {
        try
        {
            libpd_set_printhook(PrintHook);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            Console.WriteLine($"LibPdAudioService: could not install libpd print hook: {ex.Message}");
        }
    }

    private static void OnLibPdPrint(string message)
    {
        if (!string.IsNullOrEmpty(message)
            && (message.Contains("error", StringComparison.OrdinalIgnoreCase)
                || message.Contains("warning", StringComparison.OrdinalIgnoreCase)))
        {
            Console.WriteLine($"[libpd] {message.TrimEnd()}");
        }
    }

    public void Dispose()
    {
        streamOutput?.Dispose();
        streamOutput = null;

        StopAllSynth();
        rackPatch?.Dispose();
        rackPatch = null;
        rackReady = false;

        foreach (SoundEffect sound in bakedSounds.Values)
            sound.Dispose();
        bakedSounds.Clear();

        foreach (SoundEffect sound in fallbackSounds.Values)
            sound.Dispose();
        fallbackSounds.Clear();

        if (pd != null)
        {
            pd = null;
        }

        initialized = false;
    }
}
