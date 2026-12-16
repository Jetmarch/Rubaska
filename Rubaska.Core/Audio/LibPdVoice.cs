using System;
using LibPDBinding.Managed;
using LibPDBinding.Managed.Data;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Audio;

/// <summary>
/// A voice slot inside the shared libpd rack patch (Audio/Patches/Main.pd).
/// Slots communicate with subpatch receivers named "$0-v{Slot}-*" and toggle
/// the subpatch's [switch~] so idle slots consume no DSP time.
/// </summary>
sealed class LibPdVoice : ISynthVoice
{
    private static readonly Bang BangAtom = new Bang();

    private readonly Pd pd;
    private readonly int sampleRate;
    private string prefix = "";

    private string key;
    private bool isLoop;
    private bool stopping;
    private float configGain = 1f;
    private float userGain = 1f;
    private float categoryGain = 1f;
    private float currentGain = 1f;
    private int priority;
    private long startOrder;
    private int remainingFrames;
    private int maxTailFrames;
    private int releaseFramesRemaining;
    private int releaseTotalFrames = 1;

    public int Slot { get; }
    public bool IsActive { get; private set; }
    public string Key => key;
    public int Priority => priority;
    public long StartOrder => startOrder;

    public LibPdVoice(Pd pd, int slot, int sampleRate)
    {
        this.pd = pd;
        Slot = slot;
        this.sampleRate = sampleRate;
    }

    public void BindRack(int dollarZero)
    {
        prefix = $"{dollarZero}-v{Slot}";
    }

    public void Start(string soundKey, SynthSoundConfig config, float gain, float pan,
        float categoryGain, long startOrder, Action<ISynthVoice> configure)
    {
        key = soundKey;
        isLoop = config.Duration <= 0f;
        stopping = false;
        configGain = MathF.Max(0f, config.Gain);
        userGain = MathF.Max(0f, gain);
        this.categoryGain = MathF.Max(0f, categoryGain);
        priority = config.Priority;
        this.startOrder = startOrder;
        remainingFrames = isLoop ? int.MaxValue : (int)MathF.Ceiling(config.Duration * sampleRate);
        maxTailFrames = (int)(0.4f * sampleRate);
        releaseFramesRemaining = 0;

        IsActive = true;
        SendBang("stop");
        SendBang("reset");
        SetPan(pan);
        UpdateGain();
        configure?.Invoke(this);
        SendBang("on", 1f);
        SendBang(isLoop ? "start" : "trigger");
    }

    public void SetParam(string name, float value)
    {
        if (!IsActive || string.IsNullOrEmpty(name))
            return;

        TrySend(() => pd.Messaging.Send($"{prefix}-{name}", new Float(value)));
    }

    public void SendBang(string name)
    {
        if (!IsActive || string.IsNullOrEmpty(name))
            return;

        TrySend(() => pd.Messaging.Send($"{prefix}-{name}", BangAtom));
    }

    private void SendBang(string name, float value)
    {
        TrySend(() => pd.Messaging.Send($"{prefix}-{name}", new Float(value)));
    }

    public void SetGain(float gain)
    {
        userGain = MathF.Max(0f, gain);
        UpdateGain();
    }

    public void SetPan(float pan)
    {
        float clamped = MathHelper.Clamp(pan, -1f, 1f);
        TrySend(() => pd.Messaging.Send($"{prefix}-pan", new Float(clamped)));
    }

    public void Stop(float releaseSeconds = 0.05f)
    {
        if (!IsActive || stopping)
            return;

        stopping = true;
        SendBang("release");
        releaseTotalFrames = Math.Max(1, (int)(MathF.Max(0f, releaseSeconds) * sampleRate));
        releaseFramesRemaining = releaseTotalFrames;
    }

    /// <summary>Advances slot lifetime timers; returns true while the slot is still active.</summary>
    public bool Advance(int frameCount)
    {
        if (!IsActive)
            return false;

        if (stopping)
        {
            releaseFramesRemaining -= frameCount;
            float fade = MathHelper.Clamp(releaseFramesRemaining / (float)releaseTotalFrames, 0f, 1f);
            UpdateGain(fade);
            if (releaseFramesRemaining <= 0)
                Deactivate();
        }
        else if (!isLoop)
        {
            if (remainingFrames > 0)
            {
                remainingFrames -= frameCount;
            }
            else
            {
                maxTailFrames -= frameCount;
                if (maxTailFrames <= 0)
                    Deactivate();
            }
        }

        return IsActive;
    }

    public void ForceRelease()
    {
        Deactivate();
    }

    private void UpdateGain(float fade = 1f)
    {
        currentGain = configGain * userGain * categoryGain * fade;
        TrySend(() => pd.Messaging.Send($"{prefix}-gain", new Float(currentGain)));
    }

    private void Deactivate()
    {
        if (!IsActive)
            return;

        SendBang("stop");
        SendBang("on", 0f);
        IsActive = false;
        stopping = false;
    }

    private static void TrySend(Action send)
    {
        try
        {
            send();
        }
        catch (PdProcessException)
        {
        }
    }
}
