using System.Runtime.InteropServices;

namespace KeyClick;

/// One waveOut device with a single reusable buffer header.
/// A pool of these lets short key sounds overlap without cutting each other off.
internal sealed class WaveVoice
{
    private const int SampleRate = 44_100;
    private static readonly int HeaderSize = Marshal.SizeOf<Native.WaveHeader>();

    private readonly IntPtr handle;
    private readonly IntPtr header;

    public WaveVoice()
    {
        var format = new Native.WaveFormat
        {
            FormatTag = 1,                  // WAVE_FORMAT_PCM
            Channels = 1,
            SamplesPerSec = SampleRate,
            AvgBytesPerSec = SampleRate * 2,
            BlockAlign = 2,
            BitsPerSample = 16,
        };
        int result = Native.waveOutOpen(out handle, Native.WAVE_MAPPER, ref format, IntPtr.Zero, IntPtr.Zero, 0);
        if (result != 0) throw new InvalidOperationException($"waveOutOpen failed: {result}");
        header = Marshal.AllocHGlobal(Marshal.SizeOf<Native.WaveHeader>());
        Marshal.StructureToPtr(default(Native.WaveHeader), header, false);
    }

    public void SetVolume(float volume)
    {
        uint v = (uint)(Math.Clamp(volume, 0f, 1f) * 0xFFFF);
        Native.waveOutSetVolume(handle, v | (v << 16));
    }

    public void Play(IntPtr data, int bytes)
    {
        Native.waveOutReset(handle);
        Native.waveOutUnprepareHeader(handle, header, HeaderSize);
        var hdr = new Native.WaveHeader { Data = data, BufferLength = (uint)bytes };
        Marshal.StructureToPtr(hdr, header, false);
        Native.waveOutPrepareHeader(handle, header, HeaderSize);
        Native.waveOutWrite(handle, header, HeaderSize);
    }
}
