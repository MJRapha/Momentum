// MomentumLevel01Builder.cs
//
// Menu: Momentum > Build Level 01
//
// Generates a complete, playable level as a NEW scene
// (Assets/Scenes/Level_01.unity) and adds it to the build scene list.
// Your other scenes are not touched. Running it again rebuilds Level_01
// from scratch (it asks first).
//
// LAYOUT (the player runs along +Z; a kill zone sits under everything):
//   0. Start          z  -8..20   hint signs, start checkpoint
//   1. Gap jumps      z  20..46   two 4 m gaps (jump / double jump)
//   2. Wall-run pit   z  46..60   14 m pit between two walls: wall-run across
//   3. Arena 1        z  60..94   2 Grunts + 1 Shooter, cover blocks
//   4. Grapple chasm  z  94..124  30 m chasm, two cyan grapple orbs
//   5. Jump pad       z 124..142  green pad launches you up 8 m
//   6. Arena 2 (high) z 146..180  3 Grunts + 2 Shooters
//   7. Final corridor z 180..200  20 m pit between two walls: wall-jump across
//   8. Finish         z 200..214  gold gate = level complete
//
// Distances are tuned to the default movement values; if you change
// jump/wall-run/grapple settings a lot, some gaps may need adjusting.

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MomentumSceneBuilder
{
    private const string Level01Path = "Assets/Scenes/Level_01.unity";

    // Checkpoint triggers span the whole platform width and are tall, so you
    // still pass through them when arriving mid-air from a wall-run or jump.
    private static readonly Vector3 CheckpointGate = new Vector3(24f, 12f, 3f);

    private static Transform levelRoot;
    private static int groundLayer;
    private static int wallLayer;
    private static Material platformMat;
    private static Material wallMat;
    private static Material signBackMat;

    [MenuItem("Momentum/Build Level 01")]
    public static void BuildLevel01()
    {
        if (!BeginLevelScene(Level01Path, "Level 01", out Scene scene, out LevelKit kit))
        {
            return; // user cancelled
        }
        ApplyLevelTheme(ThemeDaylight);
        AddLevelEssentials(kit, new Vector3(0f, 0.05f, 0f), -15f);

        int levelMask = kit.LevelMask;
        Material grappleMat = kit.Grapple;
        Material padMat = kit.Pad;
        Material goalMat = kit.Goal;
        Material gruntMat = kit.Grunt;
        Material shooterMat = kit.Shooter;
        Material eyeMat = kit.Eye;
        Material projectileMat = kit.Projectile;

        // ---- 0. Start ----
        Platform("Start", -6f, 6f, -8f, 20f, 0f);
        CreateCheckpointIfMissing("Checkpoint_Start", new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(12f, 10f, 2f));
        Sign("Sign_Controls", new Vector3(0f, 3.2f, 10f),
            "W A S D - move     SHIFT - sprint     SPACE - jump\nSPACE again in the air - double jump\nC - slide (keeps your speed)     Q - dash");

        // ---- 1. Gap jumps ----
        Platform("Gap_1", -3f, 3f, 24f, 30f, 0f);
        Platform("Gap_2_Approach", -4f, 4f, 34f, 46f, 0f);
        Sign("Sign_WallRun", new Vector3(0f, 3.2f, 35f),
            "Jump next to a wall while holding W to WALL-RUN\nSPACE on a wall - wall jump");

        // ---- 2. Wall-run pit (walls start over the approach so you can run in) ----
        Wall("WallRun_Left", new Vector3(-1.75f, 1f, 51f), new Vector3(0.5f, 10f, 22f));
        Wall("WallRun_Right", new Vector3(1.75f, 1f, 51f), new Vector3(0.5f, 10f, 22f));

        // ---- 3. Arena 1 ----
        Platform("Arena_1", -12f, 12f, 60f, 94f, 0f);
        CreateCheckpointIfMissing("Checkpoint_Arena1", new Vector3(0f, 0f, 64f), Quaternion.identity, CheckpointGate);
        Sign("Sign_Attack", new Vector3(0f, 3.2f, 67f),
            "RIGHT MOUSE - attack\nThe faster you move, the harder you hit!");
        Cover("Arena1_Cover_A", new Vector3(-4f, 1f, 74f));
        Cover("Arena1_Cover_B", new Vector3(5f, 1f, 77f));

        Quaternion faceStart = Quaternion.Euler(0f, 180f, 0f);
        CreateEnemy<EnemyGrunt>("L1_Grunt_1", new Vector3(-6f, 0f, 80f), faceStart, gruntMat, eyeMat, levelMask);
        CreateEnemy<EnemyGrunt>("L1_Grunt_2", new Vector3(6f, 0f, 84f), faceStart, gruntMat, eyeMat, levelMask);
        SetProjectile(CreateEnemy<EnemyShooter>("L1_Shooter_1", new Vector3(0f, 0f, 91f), faceStart, shooterMat, eyeMat, levelMask), projectileMat);

        // ---- 4. Grapple chasm ----
        Sign("Sign_Grapple", new Vector3(-7f, 3.2f, 92f),
            "Aim at a cyan orb and HOLD LEFT MOUSE to grapple\nLet go to fly forward");
        GrappleOrb("GrappleOrb_1", new Vector3(0f, 6.5f, 102f), grappleMat);
        GrappleOrb("GrappleOrb_2", new Vector3(0f, 7.5f, 113f), grappleMat);
        Platform("Grapple_Landing", -5f, 5f, 124f, 142f, 0f);
        CreateCheckpointIfMissing("Checkpoint_Grapple", new Vector3(0f, 0f, 126f), Quaternion.identity, new Vector3(10f, 12f, 3f));

        // ---- 5. Jump pad up to the high arena ----
        Sign("Sign_JumpPad", new Vector3(0f, 3.2f, 131f), "Step on the green pad");
        JumpPadAt("JumpPad", new Vector3(0f, 0f, 139f), padMat);

        // ---- 6. Arena 2 (high) ----
        Platform("Arena_2", -12f, 12f, 146f, 180f, 8f);
        CreateCheckpointIfMissing("Checkpoint_Arena2", new Vector3(0f, 8f, 151f), Quaternion.identity, CheckpointGate);
        Cover("Arena2_Cover_A", new Vector3(-3f, 9f, 158f));
        Cover("Arena2_Cover_B", new Vector3(4f, 9f, 166f));

        CreateEnemy<EnemyGrunt>("L1_Grunt_3", new Vector3(-7f, 8f, 162f), faceStart, gruntMat, eyeMat, levelMask);
        CreateEnemy<EnemyGrunt>("L1_Grunt_4", new Vector3(7f, 8f, 164f), faceStart, gruntMat, eyeMat, levelMask);
        CreateEnemy<EnemyGrunt>("L1_Grunt_5", new Vector3(0f, 8f, 170f), faceStart, gruntMat, eyeMat, levelMask);
        SetProjectile(CreateEnemy<EnemyShooter>("L1_Shooter_2", new Vector3(-9f, 8f, 171f), faceStart, shooterMat, eyeMat, levelMask), projectileMat);
        SetProjectile(CreateEnemy<EnemyShooter>("L1_Shooter_3", new Vector3(9f, 8f, 171f), faceStart, shooterMat, eyeMat, levelMask), projectileMat);

        // ---- 7. Final wall-jump corridor ----
        CreateCheckpointIfMissing("Checkpoint_Final", new Vector3(0f, 8f, 178f), Quaternion.identity, CheckpointGate);
        Sign("Sign_Final", new Vector3(0f, 11.2f, 175f), "Wall-run and wall-jump to the finish!");
        Wall("Final_Left", new Vector3(-1.75f, 9f, 191f), new Vector3(0.5f, 12f, 26f));
        Wall("Final_Right", new Vector3(1.75f, 9f, 191f), new Vector3(0.5f, 12f, 26f));

        // ---- 8. Finish ----
        Platform("Finish", -6f, 6f, 200f, 214f, 8f);
        GoalGate(new Vector3(0f, 8f, 207f), goalMat);

        FinishLevelScene(scene, Level01Path);

        Debug.Log("Level_01 built and saved to " + Level01Path + ". Press Play to run it. " +
                  "Press R in-game to restart.");
    }

    // ---------------- Shared level setup ----------------

    // Materials and layer mask every generated level uses.
    private struct LevelKit
    {
        public int LevelMask;
        public Material Player, Grapple, Pad, Goal, Grunt, Shooter, Eye, Projectile;
    }

    // Asks to save the open scene and (if the level exists) to overwrite it,
    // then creates an empty scene and loads the shared materials.
    // Returns false if the user cancelled.
    private static bool BeginLevelScene(string path, string label, out Scene scene, out LevelKit kit)
    {
        scene = default;
        kit = default;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return false;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null &&
            !EditorUtility.DisplayDialog("Build " + label,
                label + " already exists. Rebuild it from scratch?\nManual changes to it will be lost.",
                "Rebuild", "Cancel"))
        {
            return false;
        }

        EnsureLayer("Ground");
        EnsureLayer("Wall");
        EnsureLayer("Hittable");
        EnsureLayer("Grappleable");
        EnsureFolder(RootFolder);
        EnsureFolder(MaterialsFolder);
        EnsureFolder("Assets/Scenes");

        scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        GameObject defaultCamera = GameObject.Find("Main Camera");
        if (defaultCamera != null)
        {
            Object.DestroyImmediate(defaultCamera); // the player brings its own camera
        }

        groundLayer = LayerMask.NameToLayer("Ground");
        wallLayer = LayerMask.NameToLayer("Wall");
        platformMat = CreateOrLoadMaterial("Ground_Gray", new Color(0.55f, 0.55f, 0.55f));
        wallMat = CreateOrLoadMaterial("Wall_Blue", new Color(0.30f, 0.50f, 0.80f));
        signBackMat = CreateOrLoadMaterial("Sign_Dark", new Color(0.08f, 0.09f, 0.12f));

        kit.LevelMask = LayerMask.GetMask("Ground", "Wall");
        kit.Player = CreateOrLoadMaterial("Player_Green", new Color(0.20f, 0.80f, 0.30f));
        kit.Grapple = CreateOrLoadMaterial("Grapple_Cyan", new Color(0.30f, 0.90f, 1.00f));
        kit.Pad = CreateOrLoadMaterial("JumpPad_Green", new Color(0.20f, 0.95f, 0.35f));
        kit.Goal = CreateOrLoadMaterial("Goal_Gold", new Color(1.00f, 0.80f, 0.20f));
        kit.Grunt = CreateOrLoadMaterial("Enemy_Red", new Color(0.80f, 0.20f, 0.20f));
        kit.Shooter = CreateOrLoadMaterial("Enemy_Purple", new Color(0.55f, 0.25f, 0.85f));
        kit.Eye = CreateOrLoadMaterial("Enemy_Eye", new Color(0.08f, 0.08f, 0.08f));
        kit.Projectile = CreateOrLoadMaterial("Projectile_Yellow", new Color(1.0f, 0.85f, 0.1f));

        trimMat = null; // set by ApplyLevelTheme
        levelRoot = new GameObject("Level").transform;
        return true;
    }

    // Player, LevelManager, HUD, pause menu, NavMesh baker and a kill zone
    // under the whole level (at height killY).
    private static void AddLevelEssentials(LevelKit kit, Vector3 playerStart, float killY)
    {
        BuildPlayer(kit.Player);
        GameObject player = GameObject.Find("Player");
        player.transform.SetPositionAndRotation(playerStart, Quaternion.identity);
        PlayerHealth health = player.AddComponent<PlayerHealth>();
        // Fallback death height a little below the kill zone, so it never
        // triggers above the level's lowest floor.
        AssignFloat(health, "killHeight", killY - 5f);

        new GameObject("LevelManager").AddComponent<LevelManager>();
        AddHUDToScene();
        AddPauseMenuToScene();
        EnsureNavMeshBaker(kit.LevelMask);

        GameObject killZone = new GameObject("KillZone");
        killZone.transform.position = new Vector3(0f, killY, 100f);
        BoxCollider killBox = killZone.AddComponent<BoxCollider>();
        killBox.isTrigger = true;
        killBox.size = new Vector3(300f, 2f, 500f);
        killZone.AddComponent<KillZone>();
    }

    private static void FinishLevelScene(Scene scene, string path)
    {
        EditorSceneManager.SaveScene(scene, path);
        AddSceneToBuildSettings(path);
    }

    // ---------------- Level pieces ----------------

    // Floor block whose TOP surface is at 'top'.
    private static void Platform(string name, float xMin, float xMax, float zMin, float zMax, float top)
    {
        Vector3 center = new Vector3((xMin + xMax) * 0.5f, top - 0.5f, (zMin + zMax) * 0.5f);
        Vector3 size = new Vector3(xMax - xMin, 1f, zMax - zMin);
        Block("Platform_" + name, center, size, groundLayer, platformMat);
        PlatformTrims("Platform_" + name, xMin, xMax, zMin, zMax, top);
    }

    // Wall-runnable / grappleable wall.
    private static void Wall(string name, Vector3 center, Vector3 size)
    {
        Block(name, center, size, wallLayer, wallMat);
    }

    // 2x2x2 cover block you can stand and jump on.
    private static void Cover(string name, Vector3 center)
    {
        Block(name, center, new Vector3(2f, 2f, 2f), groundLayer, wallMat);
    }

    private static GameObject Block(string name, Vector3 center, Vector3 size, int layer, Material mat)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(levelRoot, false);
        block.transform.position = center;
        block.transform.localScale = size;
        block.layer = layer;
        block.GetComponent<Renderer>().sharedMaterial = mat;
        return block;
    }

    private static void GrappleOrb(string name, Vector3 position, Material mat)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = name;
        orb.transform.SetParent(levelRoot, false);
        orb.transform.position = position;
        orb.transform.localScale = Vector3.one * 2.5f; // big enough to hit while moving
        orb.layer = LayerMask.NameToLayer("Grappleable");
        orb.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void JumpPadAt(string name, Vector3 position, Material mat)
    {
        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pad.name = name;
        pad.transform.SetParent(levelRoot, false);
        pad.transform.SetPositionAndRotation(position + Vector3.up * 0.1f, Quaternion.identity); // forward = +Z
        pad.transform.localScale = new Vector3(3f, 0.2f, 3f);
        pad.GetComponent<Renderer>().sharedMaterial = mat;

        BoxCollider box = pad.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1f, 10f, 1f); // 2 m tall trigger (scaled by 0.2) so stepping on it registers
        pad.AddComponent<JumpPad>();
    }

    private static void GoalGate(Vector3 basePosition, Material mat)
    {
        GameObject goal = new GameObject("LevelGoal");
        goal.transform.SetParent(levelRoot, false);
        goal.transform.position = basePosition;
        BoxCollider trigger = goal.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 2f, 0f);
        trigger.size = new Vector3(6f, 4f, 2f);
        goal.AddComponent<LevelGoal>();

        // Visual gate (no colliders).
        GatePart(goal.transform, "Pillar_L", new Vector3(-3f, 2.5f, 0f), new Vector3(0.6f, 5f, 0.6f), mat);
        GatePart(goal.transform, "Pillar_R", new Vector3(3f, 2.5f, 0f), new Vector3(0.6f, 5f, 0.6f), mat);
        GatePart(goal.transform, "Beam", new Vector3(0f, 5.2f, 0f), new Vector3(6.6f, 0.6f, 0.6f), mat);
    }

    private static void GatePart(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = size;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // Floating hint text with a dark backing board, readable while running toward +Z.
    private static void Sign(string name, Vector3 position, string text)
    {
        GameObject sign = new GameObject(name);
        sign.transform.SetParent(levelRoot, false);
        sign.transform.position = position;

        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Board";
        board.transform.SetParent(sign.transform, false);
        board.transform.localPosition = new Vector3(0f, 0f, 0.08f);
        // Size the board to the text (about 0.13 m per character, 0.38 m per line).
        string[] lines = text.Split('\n');
        int longest = 0;
        foreach (string line in lines) longest = Mathf.Max(longest, line.Length);
        board.transform.localScale = new Vector3(Mathf.Max(4f, longest * 0.13f + 1f), 0.45f + lines.Length * 0.38f, 0.1f);
        Object.DestroyImmediate(board.GetComponent<Collider>());
        board.GetComponent<Renderer>().sharedMaterial = signBackMat;

        GameObject label = new GameObject("Text");
        label.transform.SetParent(sign.transform, false);
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        TextMesh mesh = label.AddComponent<TextMesh>();
        mesh.font = font;
        mesh.text = text;
        mesh.fontSize = 48;
        mesh.characterSize = 0.06f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = new Color(1f, 0.95f, 0.75f);
        label.GetComponent<MeshRenderer>().sharedMaterial = font.material; // fallback
        // Depth-tested text: hidden behind walls and from the back of the sign.
        SignText signText = label.AddComponent<SignText>();
        AssignObjectReference(signText, "shader", Shader.Find("Momentum/WorldText"));
    }

    private static void SetProjectile(EnemyShooter shooter, Material projectileMat)
    {
        if (shooter != null)
        {
            AssignObjectReference(shooter, "projectileMaterial", projectileMat);
        }
    }

    private static void AddSceneToBuildSettings(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == path))
        {
            return;
        }
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
