using System.Runtime.InteropServices;

namespace KeyClick;

/// Plays short key sounds with low latency through a pool of waveOut devices.
internal sealed class SoundEngine
{
    private const int VoiceCount = 10;
    private const int NormalVariants = 4;
    private const int BigVariants = 2;

    private sealed record Pcm(IntPtr Data, int Length);

    private readonly List<WaveVoice> voices = [];
    private readonly Dictionary<SoundProfile, (Pcm[] Normal, Pcm[] Big)> bank = [];
    private int next;
    private float volume = 0.6f;

    public float Volume
    {
        get => volume;
        set
        {
            volume = value;
            foreach (var voice in voices) voice.SetVolume(value);
        }
    }

    public SoundEngine()
    {
        for (int i = 0; i < VoiceCount; i++)
        {
            try { voices.Add(new WaveVoice()); }
            catch (InvalidOperationException) { break; }   // no audio device: stay silent
        }
        foreach (var profile in Enum.GetValues<SoundProfile>())
        {
            var normal = Enumerable.Range(0, NormalVariants)
                .Select(v => Allocate(Synth.Render(profile, v, false))).ToArray();
            var big = Enumerable.Range(0, BigVariants)
                .Select(v => Allocate(Synth.Render(profile, v, true))).ToArray();
            bank[profile] = (normal, big);
        }
    }

    private static Pcm Allocate(short[] samples)
    {
        var data = Marshal.AllocHGlobal(samples.Length * sizeof(short));
        Marshal.Copy(samples, 0, data, samples.Length);
        return new Pcm(data, samples.Length * sizeof(short));
    }

    public void Play(SoundProfile profile, bool bigKey)
    {
        if (voices.Count == 0) return;
        var (normal, big) = bank[profile];
        var pool = bigKey ? big : normal;
        var sample = pool[Random.Shared.Next(pool.Length)];
        var voice = voices[next];
        next = (next + 1) % voices.Count;
        voice.Play(sample.Data, sample.Length);
    }
}
