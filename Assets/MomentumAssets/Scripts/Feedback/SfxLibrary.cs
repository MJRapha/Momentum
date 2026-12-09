// SfxLibrary.cs
//
// Every sound effect in the game, generated on first use by SfxSynth and
// cached. To use a recorded sound instead, replace the matching property
// with one that returns your AudioClip.

using System;
using System.Collections.Generic;
using UnityEngine;
using W = SfxSynth.Wave;

public static class SfxLibrary
{
    private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

    // ---- Player movement ----
    public static AudioClip Jump => Get("Jump", () => SfxSynth.Tone(260f, 520f, 0.12f, W.Sine, 0.5f));
    public static AudioClip DoubleJump => Get("DoubleJump", () => SfxSynth.Mix(
        SfxSynth.Tone(420f, 900f, 0.14f, W.Triangle, 0.45f),
        SfxSynth.Noise(0.12f, 0.25f, 0.6f, 0.2f)));
    public static AudioClip WallRun => Get("WallRun", () => SfxSynth.Noise(0.25f, 0.5f, 0.08f, 0.25f, 0.03f, 2));
    public static AudioClip WallJump => Get("WallJump", () => SfxSynth.Mix(
        SfxSynth.Tone(330f, 760f, 0.15f, W.Square, 0.35f),
        SfxSynth.Noise(0.1f, 0.35f, 0.5f, 0.1f, 0.002f, 3)));
    public static AudioClip Land => Get("Land", () => SfxSynth.Mix(
        SfxSynth.Tone(140f, 50f, 0.16f, W.Sine, 0.8f),
        SfxSynth.Noise(0.1f, 0.5f, 0.15f, 0.02f, 0.001f, 4)));
    public static AudioClip Launch => Get("Launch", () => SfxSynth.Mix(
        SfxSynth.Tone(180f, 1200f, 0.35f, W.Triangle, 0.5f),
        SfxSynth.Noise(0.35f, 0.3f, 0.05f, 0.5f, 0.01f, 5)));

    public static AudioClip Slide => Get("Slide", () => SfxSynth.Noise(0.45f, 0.55f, 0.04f, 0.12f, 0.02f, 17));
    public static AudioClip Dash => Get("Dash", () => SfxSynth.Mix(
        SfxSynth.Noise(0.22f, 0.6f, 0.2f, 0.7f, 0.005f, 18),
        SfxSynth.Tone(300f, 900f, 0.18f, W.Triangle, 0.35f)));

    // ---- Grapple ----
    public static AudioClip GrappleFire => Get("GrappleFire", () => SfxSynth.Mix(
        SfxSynth.Tone(1400f, 500f, 0.12f, W.Saw, 0.35f),
        SfxSynth.Noise(0.08f, 0.2f, 0.9f, 0.4f, 0.001f, 6)));
    public static AudioClip GrappleRelease => Get("GrappleRelease", () => SfxSynth.Tone(520f, 300f, 0.08f, W.Sine, 0.35f));

    // ---- Combat (player) ----
    public static AudioClip Swing => Get("Swing", () => SfxSynth.Noise(0.16f, 0.6f, 0.05f, 0.45f, 0.02f, 7));
    public static AudioClip HitLight => Get("HitLight", () => SfxSynth.Mix(
        SfxSynth.Noise(0.07f, 0.7f, 0.7f, 0.1f, 0.001f, 8),
        SfxSynth.Tone(240f, 110f, 0.1f, W.Square, 0.4f)));
    public static AudioClip HitHeavy => Get("HitHeavy", () => SfxSynth.Mix(
        SfxSynth.Noise(0.16f, 0.9f, 0.6f, 0.05f, 0.001f, 9),
        SfxSynth.Tone(170f, 45f, 0.3f, W.Sine, 1f),
        SfxSynth.Tone(340f, 90f, 0.12f, W.Square, 0.35f)));
    public static AudioClip PlayerHurt => Get("PlayerHurt", () => SfxSynth.Mix(
        SfxSynth.Tone(190f, 110f, 0.2f, W.Square, 0.45f),
        SfxSynth.Noise(0.12f, 0.35f, 0.4f, 0.05f, 0.001f, 10)));
    public static AudioClip PlayerDeath => Get("PlayerDeath", () => SfxSynth.Mix(
        SfxSynth.Tone(420f, 60f, 0.8f, W.Saw, 0.5f),
        SfxSynth.Noise(0.5f, 0.3f, 0.3f, 0.02f, 0.005f, 11)));
    public static AudioClip Respawn => Get("Respawn", () => SfxSynth.Tone(300f, 680f, 0.3f, W.Triangle, 0.45f, 0.03f));

    // ---- Progress ----
    public static AudioClip Checkpoint => Get("Checkpoint", () => SfxSynth.Sequence(
        SfxSynth.Tone(660f, 660f, 0.1f, W.Triangle, 0.5f),
        SfxSynth.Tone(990f, 990f, 0.22f, W.Triangle, 0.5f)));
    public static AudioClip LevelComplete => Get("LevelComplete", () => SfxSynth.Sequence(
        SfxSynth.Tone(523f, 523f, 0.12f, W.Triangle, 0.5f),
        SfxSynth.Tone(659f, 659f, 0.12f, W.Triangle, 0.5f),
        SfxSynth.Tone(784f, 784f, 0.12f, W.Triangle, 0.5f),
        SfxSynth.Tone(1047f, 1047f, 0.45f, W.Triangle, 0.55f)));

    // ---- Enemies (played in 3D at the enemy) ----
    public static AudioClip EnemyWindUp => Get("EnemyWindUp", () => SfxSynth.Tone(260f, 720f, 0.45f, W.Square, 0.3f, 0.05f));
    public static AudioClip EnemyShoot => Get("EnemyShoot", () => SfxSynth.Mix(
        SfxSynth.Tone(950f, 280f, 0.18f, W.Square, 0.4f),
        SfxSynth.Noise(0.08f, 0.3f, 0.8f, 0.2f, 0.001f, 12)));
    public static AudioClip EnemyHit => Get("EnemyHit", () => SfxSynth.Mix(
        SfxSynth.Noise(0.06f, 0.6f, 0.6f, 0.1f, 0.001f, 13),
        SfxSynth.Tone(320f, 150f, 0.1f, W.Sine, 0.5f)));
    public static AudioClip EnemyDeath => Get("EnemyDeath", () => SfxSynth.Mix(
        SfxSynth.Noise(0.3f, 0.8f, 0.5f, 0.03f, 0.001f, 14),
        SfxSynth.Tone(520f, 60f, 0.35f, W.Saw, 0.45f)));
    public static AudioClip ProjectileImpact => Get("ProjectileImpact", () => SfxSynth.Noise(0.1f, 0.6f, 0.5f, 0.05f, 0.001f, 15));

    // ---- Shields & boss ----
    public static AudioClip ShieldBlock => Get("ShieldBlock", () => SfxSynth.Mix(
        SfxSynth.Tone(1300f, 1150f, 0.18f, W.Square, 0.35f, 0.001f),
        SfxSynth.Tone(2100f, 1900f, 0.12f, W.Triangle, 0.25f, 0.001f),
        SfxSynth.Noise(0.05f, 0.4f, 0.9f, 0.3f, 0.001f, 19)));
    public static AudioClip ShieldBreak => Get("ShieldBreak", () => SfxSynth.Mix(
        SfxSynth.Noise(0.35f, 0.9f, 0.8f, 0.05f, 0.001f, 20),
        SfxSynth.Tone(900f, 120f, 0.3f, W.Saw, 0.4f)));
    public static AudioClip BossSlam => Get("BossSlam", () => SfxSynth.Mix(
        SfxSynth.Tone(90f, 30f, 0.6f, W.Sine, 1f),
        SfxSynth.Noise(0.5f, 0.8f, 0.3f, 0.02f, 0.001f, 21)));
    public static AudioClip BossRoar => Get("BossRoar", () => SfxSynth.Mix(
        SfxSynth.Tone(140f, 70f, 1.0f, W.Saw, 0.5f, 0.05f),
        SfxSynth.Tone(210f, 95f, 1.0f, W.Square, 0.25f, 0.05f),
        SfxSynth.Noise(0.9f, 0.3f, 0.1f, 0.03f, 0.05f, 22)));

    // ---- UI & ambience ----
    public static AudioClip UiClick => Get("UiClick", () => SfxSynth.Tone(820f, 760f, 0.05f, W.Triangle, 0.5f, 0.001f));

    /// <summary>Seamless wind loop; its volume follows the player's speed.</summary>
    public static AudioClip WindLoop => Get("WindLoop", () => SfxSynth.MakeLoopable(
        FlatNoise(2.5f, 0.6f, 0.035f, 16), 0.4f));

    private static AudioClip Get(string name, Func<float[]> build)
    {
        if (!Cache.TryGetValue(name, out AudioClip clip) || clip == null)
        {
            clip = SfxSynth.ToClip(name, build());
            Cache[name] = clip;
        }
        return clip;
    }

    // Steady filtered noise without a fade (for loops).
    private static float[] FlatNoise(float duration, float volume, float lowpass, int seed)
    {
        int count = (int)(duration * SfxSynth.SampleRate);
        float[] data = new float[count];
        System.Random random = new System.Random(seed);
        float filtered = 0f;
        for (int i = 0; i < count; i++)
        {
            filtered += lowpass * ((float)(random.NextDouble() * 2.0 - 1.0) - filtered);
            data[i] = filtered * volume * 6f; // heavy filtering lowers the level a lot
        }
        return data;
    }
}
