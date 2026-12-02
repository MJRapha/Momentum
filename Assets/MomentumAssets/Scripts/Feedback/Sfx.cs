// Sfx.cs
//
// Plays sound effects through a small pool of AudioSources that lives for
// the whole game (survives scene loads):
//   Sfx.Play(clip)          - 2D, for the player's own sounds
//   Sfx.PlayAt(clip, pos)   - 3D, fades with distance (enemies, impacts)
//   Sfx.PlayUI(clip)        - menu clicks; keeps playing while paused
// Overall loudness follows the Volume setting (AudioListener.volume).

using UnityEngine;

public static class Sfx
{
    private const int Pool2DSize = 10;
    private const int Pool3DSize = 12;

    private static AudioSource[] pool2D;
    private static AudioSource[] pool3D;
    private static AudioSource uiSource;
    private static int next2D;
    private static int next3D;

    public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f, float pitchJitter = 0.05f)
    {
        if (clip == null) return;
        EnsurePools();

        AudioSource source = pool2D[next2D];
        next2D = (next2D + 1) % Pool2DSize;
        Start(source, clip, volume, pitch, pitchJitter);
    }

    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f, float pitchJitter = 0.08f)
    {
        if (clip == null) return;
        EnsurePools();

        AudioSource source = pool3D[next3D];
        next3D = (next3D + 1) % Pool3DSize;
        source.transform.position = position;
        Start(source, clip, volume, pitch, pitchJitter);
    }

    public static void PlayUI(AudioClip clip, float volume = 0.6f)
    {
        if (clip == null) return;
        EnsurePools();
        uiSource.PlayOneShot(clip, volume);
    }

    private static void Start(AudioSource source, AudioClip clip, float volume, float pitch, float pitchJitter)
    {
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
        source.Play();
    }

    private static void EnsurePools()
    {
        if (uiSource != null)
        {
            return;
        }

        GameObject root = new GameObject("Sfx");
        Object.DontDestroyOnLoad(root);

        pool2D = new AudioSource[Pool2DSize];
        for (int i = 0; i < Pool2DSize; i++)
        {
            AudioSource source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            pool2D[i] = source;
        }

        pool3D = new AudioSource[Pool3DSize];
        for (int i = 0; i < Pool3DSize; i++)
        {
            GameObject emitter = new GameObject("Sfx3D_" + i);
            emitter.transform.SetParent(root.transform, false);
            AudioSource source = emitter.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 60f;
            source.dopplerLevel = 0f;
            pool3D[i] = source;
        }

        uiSource = root.AddComponent<AudioSource>();
        uiSource.playOnAwake = false;
        uiSource.spatialBlend = 0f;
        uiSource.ignoreListenerPause = true;
    }
}
