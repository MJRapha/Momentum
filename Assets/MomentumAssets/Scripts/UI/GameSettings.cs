// GameSettings.cs
//
// Player options that persist between sessions (stored in PlayerPrefs):
//   - MouseSensitivity: multiplier on top of CameraLook's own sensitivity
//   - FieldOfView: camera FOV in degrees
//   - MasterVolume: 0..1, applied to AudioListener.volume
//
// Changing a value applies it immediately (Changed event) and saves it.

using System;
using UnityEngine;

public static class GameSettings
{
    private const string SensitivityKey = "Momentum_MouseSensitivity";
    private const string FovKey = "Momentum_FieldOfView";
    private const string VolumeKey = "Momentum_MasterVolume";

    public const float MinSensitivity = 0.1f;
    public const float MaxSensitivity = 3f;
    public const float MinFov = 60f;
    public const float MaxFov = 110f;
    public const float DefaultFov = 75f;

    /// <summary>Raised whenever a setting changes, so cameras/audio can update live.</summary>
    public static event Action Changed;

    public static float MouseSensitivity
    {
        get => PlayerPrefs.GetFloat(SensitivityKey, 1f);
        set => Set(SensitivityKey, Mathf.Clamp(value, MinSensitivity, MaxSensitivity));
    }

    public static float FieldOfView
    {
        get => PlayerPrefs.GetFloat(FovKey, DefaultFov);
        set => Set(FovKey, Mathf.Clamp(value, MinFov, MaxFov));
    }

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 1f);
        set
        {
            Set(VolumeKey, Mathf.Clamp01(value));
            AudioListener.volume = MasterVolume;
        }
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    private static void Set(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        Changed?.Invoke();
    }

    // Apply the saved volume as soon as the game starts.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplyOnStartup()
    {
        AudioListener.volume = MasterVolume;
    }
}
