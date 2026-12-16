using System;
using System.Runtime.InteropServices;

namespace Rubaska.Core.Audio;

/// <summary>
/// Streams interleaved stereo 16-bit PCM into a dedicated OpenAL source using a small
/// ring of buffers refilled once per frame. MonoGame pre-allocates every source on its
/// own context (256), so this stream owns a separate ALCcontext on the same ALCdevice
/// and only makes it current around its own calls, immediately restoring the caller's
/// context so MonoGame audio is unaffected.
/// </summary>
sealed class OpenAlStreamOutput : IDisposable
{
    private const int AlNoError = 0;
    private const int AlFormatStereo16 = 0x1103;
    private const int AlGain = 0x100A;
    private const int AlSourceState = 0x1001;
    private const int AlPlaying = 0x1012;
    private const int AlBuffersQueued = 0x1015;
    private const int AlBuffersProcessed = 0x1016;

    private readonly Func<short[], int, int> renderCallback;
    private readonly int sampleRate;
    private readonly int bufferCount;
    private readonly int framesPerBuffer;

    private IntPtr device;
    private IntPtr context;
    private bool ownsDevice;
    private uint source;
    private uint[] buffers;
    private short[] pcmBuffer;
    private bool initialized;

    public OpenAlStreamOutput(int sampleRate, int bufferCount, int framesPerBuffer, Func<short[], int, int> renderCallback)
    {
        this.sampleRate = sampleRate;
        this.bufferCount = Math.Max(2, bufferCount);
        this.framesPerBuffer = Math.Max(64, framesPerBuffer);
        this.renderCallback = renderCallback;
    }

    public bool Initialize()
    {
        try
        {
            IntPtr existingContext = alcGetCurrentContext();
            if (existingContext != IntPtr.Zero)
            {
                device = alcGetContextsDevice(existingContext);
            }
            else
            {
                device = alcOpenDevice(null);
                ownsDevice = true;
            }

            if (device == IntPtr.Zero)
                return false;

            context = alcCreateContext(device, IntPtr.Zero);
            if (context == IntPtr.Zero)
                return false;

            using (EnterContext())
            {
                // Clear any sticky error flag before creating our objects.
                alGetError();

                alGenSources(1, out source);
                buffers = new uint[bufferCount];
                alGenBuffers(bufferCount, buffers);
                int genError = alGetError();
                if (genError != AlNoError || source == 0)
                {
                    Console.WriteLine($"OpenAL source/buffer creation failed (0x{genError:X4}).");
                    return false;
                }

                pcmBuffer = new short[framesPerBuffer * 2];
                Array.Clear(pcmBuffer, 0, pcmBuffer.Length);
                for (int i = 0; i < buffers.Length; i++)
                {
                    alBufferData(buffers[i], AlFormatStereo16, pcmBuffer, pcmBuffer.Length * sizeof(short), sampleRate);
                    alSourceQueueBuffers(source, 1, buffers[i]);
                }

                alSourcePlay(source);
                int playError = alGetError();
                if (playError != AlNoError)
                    Console.WriteLine($"OpenAL stream start failed (0x{playError:X4}).");

                initialized = playError == AlNoError;
                return initialized;
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            Console.WriteLine($"OpenAL streaming unavailable: {ex.Message}");
            return false;
        }
    }

    public void SetGain(float gain)
    {
        if (!initialized)
            return;

        using (EnterContext())
            alSourcef(source, AlGain, MathF.Max(0f, gain));
    }

    public void Update()
    {
        if (!initialized)
            return;

        using (EnterContext())
        {
            alGetSourcei(source, AlBuffersProcessed, out int processed);
            while (processed-- > 0)
            {
                alSourceUnqueueBuffers(source, 1, out uint buffer);
                int frames = renderCallback(pcmBuffer, framesPerBuffer);
                if (frames <= 0)
                {
                    Array.Clear(pcmBuffer, 0, pcmBuffer.Length);
                    frames = framesPerBuffer;
                }

                alBufferData(buffer, AlFormatStereo16, pcmBuffer, frames * 2 * sizeof(short), sampleRate);
                alSourceQueueBuffers(source, 1, buffer);
            }

            alGetSourcei(source, AlSourceState, out int state);
            if (state != AlPlaying)
                alSourcePlay(source);
        }
    }

    public void Dispose()
    {
        if (context == IntPtr.Zero)
        {
            if (ownsDevice && device != IntPtr.Zero)
                alcCloseDevice(device);
            return;
        }

        using (EnterContext())
        {
            if (source != 0)
            {
                alSourceStop(source);

                if (buffers != null)
                {
                    alGetSourcei(source, AlBuffersQueued, out int queued);
                    while (queued-- > 0)
                    {
                        alSourceUnqueueBuffers(source, 1, out uint buffer);
                        alDeleteBuffers(1, buffer);
                    }
                }

                alDeleteSources(1, source);
                source = 0;
            }

            alcDestroyContext(context);
        }

        context = IntPtr.Zero;

        if (ownsDevice && device != IntPtr.Zero)
            alcCloseDevice(device);

        device = IntPtr.Zero;
        initialized = false;
    }

    private ContextScope EnterContext()
    {
        IntPtr previous = alcGetCurrentContext();
        if (previous != context)
            alcMakeContextCurrent(context);

        return new ContextScope(previous, context);
    }

    private readonly struct ContextScope : IDisposable
    {
        private readonly IntPtr previous;
        private readonly IntPtr current;

        public ContextScope(IntPtr previous, IntPtr current)
        {
            this.previous = previous;
            this.current = current;
        }

        public void Dispose()
        {
            if (previous != current)
                alcMakeContextCurrent(previous);
        }
    }

    [DllImport("openal")] private static extern IntPtr alcGetCurrentContext();
    [DllImport("openal")] private static extern IntPtr alcGetContextsDevice(IntPtr context);
    [DllImport("openal")] private static extern IntPtr alcOpenDevice(string deviceName);
    [DllImport("openal")] private static extern IntPtr alcCreateContext(IntPtr alcDevice, IntPtr attrList);
    [DllImport("openal")] private static extern int alcMakeContextCurrent(IntPtr context);
    [DllImport("openal")] private static extern void alcDestroyContext(IntPtr context);
    [DllImport("openal")] private static extern int alcCloseDevice(IntPtr device);

    [DllImport("openal")] private static extern int alGetError();
    [DllImport("openal")] private static extern void alGenSources(int n, out uint sources);
    [DllImport("openal")] private static extern void alDeleteSources(int n, in uint sources);
    [DllImport("openal")] private static extern void alGenBuffers(int n, [Out] uint[] buffers);
    [DllImport("openal")] private static extern void alDeleteBuffers(int n, in uint buffers);
    [DllImport("openal")] private static extern void alBufferData(uint buffer, int format, [In] short[] data, int size, int sampleRate);
    [DllImport("openal")] private static extern void alSourceQueueBuffers(uint source, int numEntries, in uint buffers);
    [DllImport("openal")] private static extern void alSourceUnqueueBuffers(uint source, int numEntries, out uint buffers);
    [DllImport("openal")] private static extern void alSourcePlay(uint source);
    [DllImport("openal")] private static extern void alSourceStop(uint source);
    [DllImport("openal")] private static extern void alSourcef(uint source, int param, float value);
    [DllImport("openal")] private static extern void alGetSourcei(uint source, int param, out int value);
}
