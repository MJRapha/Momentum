// MomentumLevel02Builder.cs
//
// Menu: Momentum > Build Level 02
//
// Generates "Slide & Dash" as a NEW scene (Assets/Scenes/Level_02.unity)
// and adds it to the build list. It is built around the slide and the dash:
//
//   0. Start          z  -8..16   reminder sign
//   1. Slide tunnel   z  24..36   ceiling at 1.3 m: only a slide fits under
//   2. Dash gap       z  40..52   12 m gap (landing 1 m lower): jump + dash
//   3. Arena 1        z  52..86   3 Grunts + 1 Shooter
//   4. Speed ramp     z  86..112  steep ramp down 12 m: slide to build speed
//   5. Ramp gap       z 118..132  14 m gap: jump it with the ramp speed
//   6. Arena 2        z 132..170  3 Grunts + 2 Shooters
//   7. Final pit      z 170..196  wall-run, wall-jump, then dash to the goal
//   8. Finish         z 196..210
//
// Gap sizes are worked out from the default movement values (jump 8,
// double jump 7, gravity -25, dash 22 m/s). If you change those a lot,
// some gaps may need adjusting.

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MomentumSceneBuilder
{
    private const string Level02Path = "Assets/Scenes/Level_02.unity";

    [MenuItem("Momentum/Build Level 02")]
    public static void BuildLevel02()
    {
        if (!BeginLevelScene(Level02Path, "Level 02", out Scene scene, out LevelKit kit))
        {
            return; // user cancelled
        }
        AddLevelEssentials(kit, new Vector3(0f, 0.05f, 0f), -21f);

        int mask = kit.LevelMask;
        Quaternion faceStart = Quaternion.Euler(0f, 180f, 0f);

        // ---- 0. Start ----
        Platform("Start", -6f, 6f, -8f, 16f, 0f);
        CreateCheckpointIfMissing("Checkpoint_Start", new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(12f, 10f, 2f));
        Sign("Sign_Intro", new Vector3(0f, 3.2f, 8f),
            "LEVEL 2 - SLIDE & DASH\nC - slide (keeps your speed)     Q - dash (once per jump)");

        // ---- 1. Slide tunnel: the ceiling is too low to walk under ----
        Platform("Tunnel_Floor", -4f, 4f, 16f, 40f, 0f);
        Sign("Sign_Slide", new Vector3(0f, 3.2f, 19f), "Low tunnel ahead!\nRun and hold C to SLIDE under it");
        // From 1.3 m up to 6 m: too tall to jump onto, too low to stand under.
        Block("Tunnel_Ceiling", new Vector3(0f, 3.65f, 30f), new Vector3(8f, 4.7f, 12f), groundLayer, wallMat);

        // ---- 2. Dash gap (12 m, landing 1 m lower) ----
        CreateCheckpointIfMissing("Checkpoint_Tunnel", new Vector3(0f, 0f, 38f), Quaternion.identity, new Vector3(8f, 10f, 3f));
        Sign("Sign_Dash", new Vector3(0f, 3.2f, 37f), "Too far to jump!\nJUMP, then press Q in the air to DASH across");

        // ---- 3. Arena 1 ----
        Platform("Arena_1", -12f, 12f, 52f, 86f, -1f);
        CreateCheckpointIfMissing("Checkpoint_Arena1", new Vector3(0f, -1f, 55f), Quaternion.identity, CheckpointGate);
        Sign("Sign_SlideAttack", new Vector3(0f, 2.2f, 59f), "Slide or dash into enemies -\nthe faster you hit, the harder you hit!");
        Cover("Arena1_Cover_A", new Vector3(-4f, 0f, 64f));
        Cover("Arena1_Cover_B", new Vector3(5f, 0f, 70f));

        CreateEnemy<EnemyGrunt>("L2_Grunt_1", new Vector3(-6f, -1f, 68f), faceStart, kit.Grunt, kit.Eye, mask);
        CreateEnemy<EnemyGrunt>("L2_Grunt_2", new Vector3(6f, -1f, 72f), faceStart, kit.Grunt, kit.Eye, mask);
        CreateEnemy<EnemyGrunt>("L2_Grunt_3", new Vector3(0f, -1f, 77f), faceStart, kit.Grunt, kit.Eye, mask);
        SetProjectile(CreateEnemy<EnemyShooter>("L2_Shooter_1", new Vector3(8f, -1f, 80f), faceStart, kit.Shooter, kit.Eye, mask), kit.Projectile);

        // ---- 4. Speed ramp: 12 m down over 26 m ----
        CreateCheckpointIfMissing("Checkpoint_Ramp", new Vector3(0f, -1f, 85f), Quaternion.identity, CheckpointGate);
        Sign("Sign_Ramp", new Vector3(-7f, 2.2f, 83f), "Hold C to slide down the ramp -\nslopes make you FASTER. Then JUMP!");
        Ramp("Speed", -5f, 5f, 86f, -1f, 112f, -13f);

        // ---- 5. Ramp run-out and 14 m gap ----
        Platform("Ramp_Runout", -5f, 5f, 112f, 118f, -13f);

        // ---- 6. Arena 2 ----
        Platform("Arena_2", -12f, 12f, 132f, 170f, -13f);
        CreateCheckpointIfMissing("Checkpoint_Arena2", new Vector3(0f, -13f, 135f), Quaternion.identity, CheckpointGate);
        Cover("Arena2_Cover_A", new Vector3(-3f, -12f, 144f));
        Cover("Arena2_Cover_B", new Vector3(4f, -12f, 153f));

        CreateEnemy<EnemyGrunt>("L2_Grunt_4", new Vector3(-7f, -13f, 148f), faceStart, kit.Grunt, kit.Eye, mask);
        CreateEnemy<EnemyGrunt>("L2_Grunt_5", new Vector3(7f, -13f, 150f), faceStart, kit.Grunt, kit.Eye, mask);
        CreateEnemy<EnemyGrunt>("L2_Grunt_6", new Vector3(0f, -13f, 156f), faceStart, kit.Grunt, kit.Eye, mask);
        SetProjectile(CreateEnemy<EnemyShooter>("L2_Shooter_2", new Vector3(-9f, -13f, 160f), faceStart, kit.Shooter, kit.Eye, mask), kit.Projectile);
        SetProjectile(CreateEnemy<EnemyShooter>("L2_Shooter_3", new Vector3(9f, -13f, 160f), faceStart, kit.Shooter, kit.Eye, mask), kit.Projectile);

        // ---- 7. Final pit: walls for the first 16 m, then dash the last 10 m ----
        CreateCheckpointIfMissing("Checkpoint_Final", new Vector3(0f, -13f, 167f), Quaternion.identity, CheckpointGate);
        Sign("Sign_Final", new Vector3(0f, -9.8f, 165f), "Wall-run, wall-jump,\nthen DASH to the finish!");
        Wall("Final_Left", new Vector3(-1.75f, -11f, 178f), new Vector3(0.5f, 12f, 16f));
        Wall("Final_Right", new Vector3(1.75f, -11f, 178f), new Vector3(0.5f, 12f, 16f));

        // ---- 8. Finish ----
        Platform("Finish", -6f, 6f, 196f, 210f, -13f);
        GoalGate(new Vector3(0f, -13f, 203f), kit.Goal);

        FinishLevelScene(scene, Level02Path);
        Debug.Log("Level_02 built and saved to " + Level02Path + ". Press Play to run it.");
    }

    // A sloped floor whose top surface runs from (zStart, topStart) to (zEnd, topEnd).
    private static void Ramp(string name, float xMin, float xMax, float zStart, float topStart, float zEnd, float topEnd)
    {
        float dz = zEnd - zStart;
        float dy = topEnd - topStart;
        float length = Mathf.Sqrt(dz * dz + dy * dy);

        // Positive X rotation tilts the block's forward (+Z) end downward.
        Quaternion rotation = Quaternion.Euler(Mathf.Atan2(-dy, dz) * Mathf.Rad2Deg, 0f, 0f);
        Vector3 topMiddle = new Vector3((xMin + xMax) * 0.5f, (topStart + topEnd) * 0.5f, (zStart + zEnd) * 0.5f);
        Vector3 center = topMiddle - rotation * Vector3.up * 0.5f;

        GameObject ramp = Block("Ramp_" + name, center, new Vector3(xMax - xMin, 1f, length), groundLayer, platformMat);
        ramp.transform.rotation = rotation;
    }
}
#endif
