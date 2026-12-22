namespace KeyClick;

/// Procedural key sounds: filtered noise transients plus decaying tones.
/// Every sound is synthesized at launch, so the app ships no audio files.
internal sealed class Synth
{
    private const float SampleRate = 44_100;

    private readonly SoundProfile profile;
    private readonly float pitch;
    private readonly float length;
    private float lp, hpPrev, hpOut, phase;   // filter and oscillator state

    private Synth(SoundProfile profile, int variant, bool big)
    {
        this.profile = profile;
        // Small per-variant detune so repeated keys don't sound identical.
        pitch = (big ? 0.78f : 1.0f) * (1 + variant * 0.035f - 0.05f);
        length = big ? 0.12f : 0.09f;
    }

    public static short[] Render(SoundProfile profile, int variant, bool big)
        => new Synth(profile, variant, big).Build();

    private short[] Build()
    {
        int frames = (int)(SampleRate * length);
        var output = new short[frames];
        for (int i = 0; i < frames; i++)
        {
            float t = i / SampleRate;
            float s = Sample(t, Random.Shared.NextSingle() * 2 - 1);
            // 1ms fade-in to avoid a DC pop
            float amp = Math.Clamp(s * MathF.Min(1, t / 0.001f) * 0.6f, -1f, 1f);
            output[i] = (short)MathF.Round(amp * short.MaxValue);
        }
        return output;
    }

    private float Sample(float t, float noise)
    {
        switch (profile)
        {
            case SoundProfile.Clicky:
                // high-passed click + crisp ping + a little body, then a second "click" (switch bottom-out)
                hpOut = 0.85f * (hpOut + noise - hpPrev);
                hpPrev = noise;
                float s = hpOut * MathF.Exp(-t / 0.0025f) * 0.9f
                    + Tone(3800, 0.006f, t) * 0.35f
                    + Tone(190, 0.02f, t) * 0.5f;
                float t2 = t - 0.018f;
                if (t2 > 0)
                    s += hpOut * MathF.Exp(-t2 / 0.003f) * 0.5f
                        + MathF.Sin(2 * MathF.PI * 2600 * pitch * t2) * MathF.Exp(-t2 / 0.008f) * 0.2f;
                return s;
            case SoundProfile.Thock:
                lp += 0.12f * (noise - lp);
                return lp * MathF.Exp(-t / 0.012f) * 2.2f
                    + Tone(115 - 40 * t, 0.035f, t) * 0.9f
                    + Tone(420, 0.01f, t) * 0.25f;
            case SoundProfile.Typewriter:
                hpOut = 0.9f * (hpOut + noise - hpPrev);
                hpPrev = noise;
                return hpOut * MathF.Exp(-t / 0.0015f)
                    + Tone(2350, 0.03f, t) * 0.22f
                    + Tone(3700, 0.02f, t) * 0.15f
                    + Tone(160, 0.03f, t) * 0.6f;
            case SoundProfile.Soft:
                lp += 0.25f * (noise - lp);
                return lp * MathF.Exp(-t / 0.008f) * 1.4f
                    + Tone(260, 0.012f, t) * 0.25f;
            default: // Bubble
                float f = 1100 * MathF.Exp(-t / 0.02f) + 350;
                phase += 2 * MathF.PI * f * pitch / SampleRate;
                return MathF.Sin(phase) * MathF.Exp(-t / 0.025f) * 0.8f;
        }
    }

    private float Tone(float f, float decay, float t)
        => MathF.Sin(2 * MathF.PI * f * pitch * t) * MathF.Exp(-t / decay);
}
