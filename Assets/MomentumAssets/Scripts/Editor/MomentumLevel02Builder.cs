// MomentumLevel02Builder.cs
//
// Menu: Momentum > Build Level 02
//
// Generates "Slide & Dash" as a NEW scene (Assets/Scenes/Level_02.unity)
// and adds it to the build list. It is built around the slide and the dash:
//
//   0. Start          z  -8..16   reminder sign
//   1. Slide tunnel   z  24..36   ceiling at 1.3 m: only a slide fits under
//   2. Dash gap       z  40..59   19 m gap (landing 3 m lower): needs a dash
//   3. Arena 1        z  59..89   3 Grunts + 1 Shooter
//   4. Speed ramp     z  89..115  steep ramp down 12 m: slide to build speed
//   5. Ramp gap       z 121..135  14 m gap: jump it with the ramp speed
//   6. Arena 2        z 135..173  3 Grunts + 2 Shooters
//   7. Final pit      z 173..199  wall-run, wall-jump, then dash across
//   8. Boss arena     z 199..239  THE WARDEN; pillars and grapple orbs for mobility
//   9. Finish         z 239..251  locked in a red barrier until the boss dies
//
// Guardians (shielded enemies) appear in both arenas.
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
        ApplyLevelTheme(ThemeSunset);
        AddLevelEssentials(kit, new Vector3(0f, 0.05f, 0f), -23f);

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

        // ---- 2. Dash gap: 19 m, landing 3 m lower ----
        // Without a dash the best possible jump (slide boost + jump + double
        // jump + coyote time) reaches ~17.8 m; with a dash ~19 m after one
        // jump and ~23 m after a double jump.
        CreateCheckpointIfMissing("Checkpoint_Tunnel", new Vector3(0f, 0f, 38f), Quaternion.identity, new Vector3(8f, 10f, 3f));
        Sign("Sign_Dash", new Vector3(0f, 3.2f, 37f), "Too far to jump!\nJUMP + DOUBLE JUMP, then press Q to DASH across");

        // ---- 3. Arena 1 ----
        Platform("Arena_1", -12f, 12f, 59f, 89f, -3f);
        CreateCheckpointIfMissing("Checkpoint_Arena1", new Vector3(0f, -3f, 62f), Quaternion.identity, CheckpointGate);
        Sign("Sign_SlideAttack", new Vector3(0f, 0.2f, 65f), "SHIELDS block slow hits -\nslide or dash into them, or hit them from the side!");
        Cover("Arena1_Cover_A", new Vector3(-4f, -2f, 70f));
        Cover("Arena1_Cover_B", new Vector3(5f, -2f, 75f));

        CreateEnemy<EnemyGrunt>("L2_Grunt_1", new Vector3(-6f, -3f, 72f), faceStart, kit.Grunt, kit.Eye, mask);
        CreateEnemy<EnemyGrunt>("L2_Grunt_2", new Vector3(6f, -3f, 76f), faceStart, kit.Grunt, kit.Eye, mask);
        Material guardianMat = CreateOrUpdateMaterial("Enemy_Steel", new Color(0.32f, 0.42f, 0.58f));
        CreateGuardian("L2_Guardian_1", new Vector3(0f, -3f, 80f), faceStart, guardianMat, kit.Eye, mask);
        SetProjectile(CreateEnemy<EnemyShooter>("L2_Shooter_1", new Vector3(8f, -3f, 83f), faceStart, kit.Shooter, kit.Eye, mask), kit.Projectile);

        // ---- 4. Speed ramp: 12 m down over 26 m ----
        CreateCheckpointIfMissing("Checkpoint_Ramp", new Vector3(0f, -3f, 88f), Quaternion.identity, CheckpointGate);
        Sign("Sign_Ramp", new Vector3(-7f, 0.2f, 86f), "Hold C to slide down the ramp -\nslopes make you FASTER. Then JUMP!");
        Ramp("Speed", -5f, 5f, 89f, -3f, 115f, -15f);

        // ---- 5. Ramp run-out and 14 m gap ----
        Platform("Ramp_Runout", -5f, 5f, 115f, 121f, -15f);

        // ---- 6. Arena 2 ----
        Platform("Arena_2", -12f, 12f, 135f, 173f, -15f);
        CreateCheckpointIfMissing("Checkpoint_Arena2", new Vector3(0f, -15f, 138f), Quaternion.identity, CheckpointGate);
        Cover("Arena2_Cover_A", new Vector3(-3f, -14f, 147f));
        Cover("Arena2_Cover_B", new Vector3(4f, -14f, 156f));

        CreateEnemy<EnemyGrunt>("L2_Grunt_4", new Vector3(-7f, -15f, 151f), faceStart, kit.Grunt, kit.Eye, mask);
        CreateEnemy<EnemyGrunt>("L2_Grunt_5", new Vector3(7f, -15f, 153f), faceStart, kit.Grunt, kit.Eye, mask);
        CreateGuardian("L2_Guardian_2", new Vector3(0f, -15f, 159f), faceStart, guardianMat, kit.Eye, mask);
        SetProjectile(CreateEnemy<EnemyShooter>("L2_Shooter_2", new Vector3(-9f, -15f, 163f), faceStart, kit.Shooter, kit.Eye, mask), kit.Projectile);
        SetProjectile(CreateEnemy<EnemyShooter>("L2_Shooter_3", new Vector3(9f, -15f, 163f), faceStart, kit.Shooter, kit.Eye, mask), kit.Projectile);

        // ---- 7. Final pit: walls for the first 16 m, then dash the last 10 m ----
        CreateCheckpointIfMissing("Checkpoint_Final", new Vector3(0f, -15f, 170f), Quaternion.identity, CheckpointGate);
        Sign("Sign_Final", new Vector3(0f, -11.8f, 168f), "Wall-run, wall-jump,\nthen DASH to the final arena!");
        Wall("Final_Left", new Vector3(-1.75f, -13f, 181f), new Vector3(0.5f, 12f, 16f));
        Wall("Final_Right", new Vector3(1.75f, -13f, 181f), new Vector3(0.5f, 12f, 16f));

        // ---- 8. Boss arena ----
        Platform("Boss_Arena", -18f, 18f, 199f, 239f, -15f);
        CreateCheckpointIfMissing("Checkpoint_Boss", new Vector3(0f, -15f, 202f), Quaternion.identity, CheckpointGate);
        Sign("Sign_Boss", new Vector3(-10f, -11.8f, 204f), "THE WARDEN guards the exit!\nJUMP over its shockwaves - hit it FAST");
        Wall("Boss_Pillar_1", new Vector3(-9f, -12f, 212f), new Vector3(2f, 6f, 2f));
        Wall("Boss_Pillar_2", new Vector3(9f, -12f, 212f), new Vector3(2f, 6f, 2f));
        Wall("Boss_Pillar_3", new Vector3(-9f, -12f, 228f), new Vector3(2f, 6f, 2f));
        Wall("Boss_Pillar_4", new Vector3(9f, -12f, 228f), new Vector3(2f, 6f, 2f));
        GrappleOrb("Boss_Orb_1", new Vector3(-13f, -7f, 220f), kit.Grapple);
        GrappleOrb("Boss_Orb_2", new Vector3(13f, -7f, 220f), kit.Grapple);

        Material bossMat = CreateOrUpdateMaterial("Boss_Body", new Color(0.35f, 0.12f, 0.2f));
        EnemyBoss boss = CreateEnemy<EnemyBoss>("Boss_Warden", new Vector3(0f, -15f, 226f), faceStart, bossMat, kit.Eye, mask);
        boss.transform.localScale = Vector3.one * 2.5f;
        AssignFloat(boss, "maxHealth", 500f);
        AssignFloat(boss, "moveSpeed", 3.5f);
        AssignFloat(boss, "turnSpeed", 200f);           // turns slowly: flank it
        AssignFloat(boss, "stoppingDistance", 3f);
        AssignFloat(boss, "detectionRange", 32f);       // wakes up as you land in the arena
        AssignObjectReference(boss, "projectileMaterial", kit.Projectile);
        AssignObjectReference(boss, "summonBodyMaterial", kit.Grunt);
        AssignObjectReference(boss, "summonEyeMaterial", kit.Eye);

        // ---- 9. Finish, boxed in until the boss dies ----
        Platform("Finish", -5f, 5f, 239f, 251f, -15f);
        GoalGate(new Vector3(0f, -15f, 246f), kit.Goal);
        BuildBossBarrier(boss, new Vector3(0f, -15f, 245f));

        FinishLevelScene(scene, Level02Path);
        Debug.Log("Level_02 built and saved to " + Level02Path + ". Press Play to run it.");
    }

    // A Guardian: a slower, tougher Grunt with a shield.
    private static void CreateGuardian(string name, Vector3 position, Quaternion rotation, Material bodyMat, Material eyeMat, int mask)
    {
        EnemyGuardian guardian = CreateEnemy<EnemyGuardian>(name, position, rotation, bodyMat, eyeMat, mask);
        if (guardian == null)
        {
            return;
        }
        AssignFloat(guardian, "maxHealth", 80f);
        AssignFloat(guardian, "moveSpeed", 4f);
        AssignFloat(guardian, "turnSpeed", 140f);    // slow to turn, so you can get around the shield
        AssignFloat(guardian, "attackDamage", 22f);
        AssignFloat(guardian, "windUpTime", 0.7f);
        AssignFloat(guardian, "attackCooldown", 1.6f);
        AssignFloat(guardian, "attackRange", 2.3f);
    }

    // A closed box of glowing walls around the finish (centered on 'groundCenter'),
    // removed when the boss dies.
    private static void BuildBossBarrier(EnemyBoss boss, Vector3 groundCenter)
    {
        Material barrierMat = CreateOrUpdateMaterial("Barrier_Red", new Color(0.8f, 0.1f, 0.15f));
        barrierMat.EnableKeyword("_EMISSION");
        barrierMat.SetColor("_EmissionColor", new Color(0.8f, 0.1f, 0.15f) * 1.5f);

        GameObject barrier = new GameObject("BossBarrier");
        barrier.transform.SetParent(levelRoot, false);
        barrier.transform.position = groundCenter;

        const float height = 10f;
        float y = groundCenter.y + height * 0.5f;
        BarrierWall(barrier.transform, new Vector3(groundCenter.x, y, groundCenter.z - 6f), new Vector3(11f, height, 0.5f), barrierMat);
        BarrierWall(barrier.transform, new Vector3(groundCenter.x, y, groundCenter.z + 6f), new Vector3(11f, height, 0.5f), barrierMat);
        BarrierWall(barrier.transform, new Vector3(groundCenter.x - 5.5f, y, groundCenter.z), new Vector3(0.5f, height, 12.5f), barrierMat);
        BarrierWall(barrier.transform, new Vector3(groundCenter.x + 5.5f, y, groundCenter.z), new Vector3(0.5f, height, 12.5f), barrierMat);

        BossBarrier component = barrier.AddComponent<BossBarrier>();
        AssignObjectReference(component, "boss", boss);
    }

    private static void BarrierWall(Transform parent, Vector3 center, Vector3 size, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube); // Default layer: no wall-run or grapple
        wall.name = "BarrierWall";
        wall.transform.position = center;
        wall.transform.localScale = size;
        wall.transform.SetParent(parent, true);
        wall.GetComponent<Renderer>().sharedMaterial = mat;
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

        // Glowing strips along both sloped edges.
        Vector3 right = rotation * Vector3.right;
        Vector3 up = rotation * Vector3.up;
        float halfWidth = (xMax - xMin) * 0.5f - 0.06f;
        Trim("Ramp_" + name + "_TrimL", topMiddle - right * halfWidth + up * 0.03f, new Vector3(0.12f, 0.06f, length), rotation);
        Trim("Ramp_" + name + "_TrimR", topMiddle + right * halfWidth + up * 0.03f, new Vector3(0.12f, 0.06f, length), rotation);
    }
}
#endif
