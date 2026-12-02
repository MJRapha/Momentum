// SfxSynth.cs
//
// Tiny sound synthesizer. Builds short sound effects in code from tone
// sweeps (sine / square / saw / triangle) and filtered noise, so the game
// has sound without any audio files. SfxLibrary uses these building blocks
// to define every sound; swap in recorded AudioClips there later if wanted.

using UnityEngine;

public static class SfxSynth
{
    public const int SampleRate = 44100;

    public enum Wave { Sine, Square, Saw, Triangle }

    /// <summary>A tone sliding from startHz to endHz with a quick attack and smooth decay.</summary>
    public static float[] Tone(float startHz, float endHz, float duration, Wave wave, float volume, float attack = 0.005f)
    {
        int count = Mathf.Max(1, (int)(duration * SampleRate));
        float[] data = new float[count];
        double phase = 0.0;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float hz = Mathf.Lerp(startHz, endHz, t);
            phase += hz / SampleRate;
            float p = (float)(phase - System.Math.Floor(phase));

            float sample;
            switch (wave)
            {
                case Wave.Square: sample = (p < 0.5f ? 1f : -1f) * 0.5f; break;
                case Wave.Saw: sample = (2f * p - 1f) * 0.6f; break;
                case Wave.Triangle: sample = 4f * Mathf.Abs(p - 0.5f) - 1f; break;
                default: sample = Mathf.Sin(2f * Mathf.PI * p); break;
            }

            data[i] = sample * volume * Envelope(i, count, attack);
        }
        return data;
    }

    /// <summary>
    /// Noise through a low-pass filter whose cutoff moves from lowpassStart to
    /// lowpassEnd (0 = very muffled, 1 = full hiss). Good for whooshes and impacts.
    /// </summary>
    public static float[] Noise(float duration, float volume, float lowpassStart, float lowpassEnd,
        float attack = 0.002f, int seed = 1)
    {
        int count = Mathf.Max(1, (int)(duration * SampleRate));
        float[] data = new float[count];
        System.Random random = new System.Random(seed);
        float filtered = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            float cutoff = Mathf.Lerp(lowpassStart, lowpassEnd, t);
            filtered += Mathf.Clamp01(cutoff) * (white - filtered);
            data[i] = filtered * volume * Envelope(i, count, attack);
        }
        return data;
    }

    /// <summary>Plays several sounds on top of each other.</summary>
    public static float[] Mix(params float[][] parts)
    {
        int length = 0;
        foreach (float[] part in parts) length = Mathf.Max(length, part.Length);

        float[] result = new float[length];
        foreach (float[] part in parts)
        {
            for (int i = 0; i < part.Length; i++) result[i] += part[i];
        }
        return result;
    }

    /// <summary>Plays sounds one after another.</summary>
    public static float[] Sequence(params float[][] parts)
    {
        int length = 0;
        foreach (float[] part in parts) length += part.Length;

        float[] result = new float[length];
        int offset = 0;
        foreach (float[] part in parts)
        {
            System.Array.Copy(part, 0, result, offset, part.Length);
            offset += part.Length;
        }
        return result;
    }

    /// <summary>Cross-fades the end into the start so the sound loops without a click.</summary>
    public static float[] MakeLoopable(float[] data, float fadeSeconds)
    {
        int fade = Mathf.Min((int)(fadeSeconds * SampleRate), data.Length / 2);
        int length = data.Length - fade;
        float[] result = new float[length];
        System.Array.Copy(data, 0, result, 0, length);

        for (int i = 0; i < fade; i++)
        {
            float w = i / (float)fade;
            result[i] = data[i] * w + data[length + i] * (1f - w);
        }
        return result;
    }

    public static AudioClip ToClip(string name, float[] data)
    {
        // Keep peaks below 1 so mixed sounds never clip harshly.
        float peak = 0f;
        foreach (float s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
        if (peak > 0.95f)
        {
            float scale = 0.95f / peak;
            for (int i = 0; i < data.Length; i++) data[i] *= scale;
        }

        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Fast attack, then a curved fade to silence.
    private static float Envelope(int index, int count, float attackSeconds)
    {
        float attackSamples = Mathf.Max(1f, attackSeconds * SampleRate);
        float attack = Mathf.Clamp01(index / attackSamples);
        float t = index / (float)count;
        float decay = Mathf.Pow(1f - t, 1.6f);
        return attack * decay;
    }
}
