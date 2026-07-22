using System;
using Microsoft.Xna.Framework.Audio;

namespace ArenaDefender.Systems;

/// <summary>
/// Procedurally synthesizes the game's looping background track at start-up —
/// no audio file needed. An 8-bar Am–F–C–G progression at 100 BPM is rendered
/// sample-by-sample from sine waves: a slowly-swelling pad, plucked bass, a soft
/// kick pulse, and an arpeggio in the back half. Additive synthesis over
/// envelopes is applied trigonometry and algebra, rendered to 16-bit PCM.
/// </summary>
public static class MusicSynthesizer
{
    private const int SampleRate = 44100;
    private const float Bpm = 100f;
    private const float BeatSeconds = 60f / Bpm;
    private const int BeatsTotal = 32;               // 8 bars of 4/4 = 19.2 s loop

    // Chord voicings (Hz): root plus three upper chord tones. Two bars per chord.
    private static readonly float[][] Chords =
    {
        new[] { 110.00f, 220.00f, 261.63f, 329.63f },   // A minor
        new[] {  87.31f, 174.61f, 220.00f, 261.63f },   // F major
        new[] { 130.81f, 196.00f, 261.63f, 329.63f },   // C major
        new[] {  98.00f, 196.00f, 246.94f, 293.66f },   // G major
    };

    /// <summary>Renders the loop and returns a ready-to-play looping instance.</summary>
    public static SoundEffectInstance CreateLoopInstance(float volume = 0.30f)
    {
        int totalSamples = (int)(BeatsTotal * BeatSeconds * SampleRate);
        var samples = new float[totalSamples];

        AddPad(samples);
        AddBass(samples);
        AddKick(samples);
        AddArpeggio(samples);

        var instance = ToSoundEffect(samples).CreateInstance();
        instance.IsLooped = true;
        instance.Volume = volume;
        return instance;
    }

    /// <summary>Chord index (0..3) for a given time; each chord holds for two bars.</summary>
    private static int ChordAt(float seconds) =>
        (int)(seconds / (8f * BeatSeconds)) % Chords.Length;

    /// <summary>Slow-attack sine pad: two slightly detuned voices per chord tone.</summary>
    private static void AddPad(float[] samples)
    {
        float segment = 8f * BeatSeconds;               // one chord's duration
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / SampleRate;
            float local = t % segment;
            // Envelope: 0.9 s attack, 1.2 s release inside each chord segment.
            float env = MathF.Min(1f, local / 0.9f) * MathF.Min(1f, (segment - local) / 1.2f);

            float[] chord = Chords[ChordAt(t)];
            float value = 0f;
            for (int n = 1; n < chord.Length; n++)      // upper tones only; bass owns the root
            {
                value += MathF.Sin(MathF.Tau * chord[n] * 0.9985f * t);
                value += MathF.Sin(MathF.Tau * chord[n] * 1.0015f * t);
            }
            samples[i] += value * env * 0.040f;
        }
    }

    /// <summary>Plucked bass on beats 1 and 3 of each bar: root note, exponential decay.</summary>
    private static void AddBass(float[] samples)
    {
        for (int beat = 0; beat < BeatsTotal; beat += 2)
        {
            float start = beat * BeatSeconds;
            float freq = Chords[ChordAt(start)][0];
            int startSample = (int)(start * SampleRate);
            int length = (int)(1.1f * BeatSeconds * SampleRate);

            for (int i = 0; i < length && startSample + i < samples.Length; i++)
            {
                float t = (float)i / SampleRate;
                float env = MathF.Exp(-t / 0.35f);
                float value = MathF.Sin(MathF.Tau * freq * t) + 0.3f * MathF.Sin(MathF.Tau * freq * 2f * t);
                samples[startSample + i] += value * env * 0.16f;
            }
        }
    }

    /// <summary>Soft kick on every beat: a sine whose pitch sweeps 110 → 45 Hz.</summary>
    private static void AddKick(float[] samples)
    {
        for (int beat = 0; beat < BeatsTotal; beat++)
        {
            int startSample = (int)(beat * BeatSeconds * SampleRate);
            int length = (int)(0.22f * SampleRate);

            for (int i = 0; i < length && startSample + i < samples.Length; i++)
            {
                float t = (float)i / SampleRate;
                float freq = Core.MathUtils.Lerp(110f, 45f, MathF.Min(1f, t / 0.09f));
                float env = MathF.Exp(-t / 0.09f);
                samples[startSample + i] += MathF.Sin(MathF.Tau * freq * t) * env * 0.14f;
            }
        }
    }

    /// <summary>Gentle eighth-note arpeggio through the chord tones, bars 5–8 only.</summary>
    private static void AddArpeggio(float[] samples)
    {
        float eighth = BeatSeconds / 2f;
        int firstBeat = BeatsTotal / 2;                  // second half of the loop

        for (int step = firstBeat * 2; step < BeatsTotal * 2; step++)
        {
            float start = step * eighth;
            float[] chord = Chords[ChordAt(start)];
            float freq = chord[1 + step % 3] * 2f;       // cycle upper tones, octave up
            int startSample = (int)(start * SampleRate);
            int length = (int)(0.3f * SampleRate);

            for (int i = 0; i < length && startSample + i < samples.Length; i++)
            {
                float t = (float)i / SampleRate;
                float env = MathF.Exp(-t / 0.12f);
                samples[startSample + i] += MathF.Sin(MathF.Tau * freq * t) * env * 0.05f;
            }
        }
    }

    /// <summary>Soft-clips, normalizes and converts float samples to a 16-bit PCM SoundEffect.</summary>
    private static SoundEffect ToSoundEffect(float[] samples)
    {
        float peak = 1e-4f;
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = samples[i] / (1f + MathF.Abs(samples[i]));   // gentle soft clip
            peak = MathF.Max(peak, MathF.Abs(samples[i]));
        }

        var bytes = new byte[samples.Length * 2];
        float gain = 0.9f / peak;
        for (int i = 0; i < samples.Length; i++)
        {
            short pcm = (short)(samples[i] * gain * short.MaxValue);
            bytes[i * 2] = (byte)(pcm & 0xFF);
            bytes[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
        }
        return new SoundEffect(bytes, SampleRate, AudioChannels.Mono);
    }
}
