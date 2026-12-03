// MomentumSceneBuilder.cs
//
// WHY THIS IS A SCRIPT AND NOT A .prefab / .unity FILE:
// Unity's scene and prefab files are serialized formats with internal
// GUIDs and file IDs that only Unity itself generates reliably. Hand-writing
// them outside the Editor is a common source of "corrupt asset" / broken
// reference errors. This script instead builds everything through Unity's
// own GameObject/Component/AssetDatabase API, at the click of a menu item —
// so whatever it creates is guaranteed to be something Unity itself made.
//
// SETUP:
//   1. Keep this file inside a folder literally named "Editor"
//      (it lives at Assets/MomentumAssets/Scripts/Editor/MomentumSceneBuilder.cs).
//      This is required for Unity to treat it as editor-only code.
//   2. Make sure PlayerMovementController.cs, CameraLook.cs,
//      GrappleHookController.cs, MomentumMeleeAttack.cs, IDamageable.cs,
//      and TestDummyEnemy.cs are already in your project (NOT in an
//      Editor folder — they're runtime scripts).
//   3. In Unity: menu bar > Momentum > Build Gray-Box Test Level.
//
// WHAT IT BUILDS:
//   - Ground plane (Ground layer)
//   - A wall-run corridor: two parallel walls spaced for wall-running (Wall layer)
//   - A Player rig: CharacterController + camera + all movement/attack
//     scripts, with every Inspector reference already wired up
//   - Two TestDummyEnemy cubes (Hittable layer) to try the attack on
//   - PlayerHealth on the player, a KillZone under the level, two
//     Checkpoints and a test DamageZone hazard (see below)
//   - A HUD object (health bar, momentum meter, crosshair)
//   - A NavMeshBaker plus Grunt (melee) and Shooter (ranged) enemies
//   - Four simple colored Materials, saved to Assets/MomentumAssets/Materials

#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static partial class MomentumSceneBuilder
{
    private const string RootFolder = "Assets/MomentumAssets";
    private const string MaterialsFolder = "Assets/MomentumAssets/Materials";

    [MenuItem("Momentum/Build Gray-Box Test Level")]
    public static void BuildTestLevel()
    {
        EnsureLayer("Ground");
        EnsureLayer("Wall");
        EnsureLayer("Hittable");
        EnsureLayer("Grappleable");

        EnsureFolder(RootFolder);
        EnsureFolder(MaterialsFolder);

        Material groundMat = CreateOrLoadMaterial("Ground_Gray", new Color(0.55f, 0.55f, 0.55f));
        Material wallMat = CreateOrLoadMaterial("Wall_Blue", new Color(0.30f, 0.50f, 0.80f));
        Material enemyMat = CreateOrLoadMaterial("Enemy_Red", new Color(0.80f, 0.20f, 0.20f));
        Material playerMat = CreateOrLoadMaterial("Player_Green", new Color(0.20f, 0.80f, 0.30f));

        BuildGround(groundMat);
        BuildWallRunCorridor(wallMat);
        BuildPlayer(playerMat);
        BuildEnemies(enemyMat);
        AddHealthAndRespawnToScene();
        AddHUDToScene();
        AddEnemiesToScene();

        Debug.Log("Momentum gray-box test level built. Press Play and try wall-running through the corridor.");
    }

    // ---------------- Health & Respawn ----------------

    // Safe to run on an existing scene: it only ADDS what's missing and never
    // deletes or rebuilds your objects.
    [MenuItem("Momentum/Add Health & Respawn To Scene")]
    public static void AddHealthAndRespawnToScene()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogWarning("MomentumSceneBuilder: no GameObject named 'Player' in the scene.");
            return;
        }

        if (player.GetComponent<PlayerHealth>() == null)
        {
            Undo.AddComponent<PlayerHealth>(player);
        }

        if (GameObject.Find("KillZone") == null)
        {
            // Big trigger under the whole level: falling off the map kills you.
            GameObject killZone = new GameObject("KillZone");
            Undo.RegisterCreatedObjectUndo(killZone, "Create KillZone");
            killZone.transform.position = new Vector3(0f, -10f, 20f);
            BoxCollider box = killZone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(300f, 2f, 300f);
            killZone.AddComponent<KillZone>();
        }

        CreateCheckpointIfMissing("Checkpoint_Start", player.transform.position, player.transform.rotation);
        CreateCheckpointIfMissing("Checkpoint_CorridorEnd", new Vector3(0f, 0f, 31f), Quaternion.identity);

        if (GameObject.Find("Hazard_Test") == null)
        {
            EnsureFolder(RootFolder);
            EnsureFolder(MaterialsFolder);
            Material hazardMat = CreateOrLoadMaterial("Hazard_Orange", new Color(1.0f, 0.45f, 0.05f));
            GameObject hazard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(hazard, "Create Hazard");
            hazard.name = "Hazard_Test";
            hazard.transform.position = new Vector3(6f, 0.05f, 12f);
            hazard.transform.localScale = new Vector3(3f, 0.1f, 3f);
            hazard.GetComponent<Renderer>().sharedMaterial = hazardMat;
            BoxCollider hazardBox = hazard.GetComponent<BoxCollider>();
            hazardBox.isTrigger = true;
            hazardBox.size = new Vector3(1f, 20f, 1f); // tall trigger so standing on the slab registers
            hazard.AddComponent<DamageZone>();
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(player.scene);
        Debug.Log("Health & respawn added. Save the scene (Ctrl+S), then press Play.");
    }

    // ---------------- Enemies ----------------

    // Safe to run on an existing scene: adds the NavMeshBaker and any of the
    // named enemies that are missing; never deletes or moves your objects.
    [MenuItem("Momentum/Add Enemies To Scene")]
    public static void AddEnemiesToScene()
    {
        EnsureLayer("Ground");
        EnsureLayer("Wall");
        EnsureLayer("Hittable");
        EnsureFolder(RootFolder);
        EnsureFolder(MaterialsFolder);

        int levelMask = LayerMask.GetMask("Ground", "Wall");

        EnsureNavMeshBaker(levelMask);

        Material gruntMat = CreateOrLoadMaterial("Enemy_Red", new Color(0.80f, 0.20f, 0.20f));
        Material shooterMat = CreateOrLoadMaterial("Enemy_Purple", new Color(0.55f, 0.25f, 0.85f));
        Material eyeMat = CreateOrLoadMaterial("Enemy_Eye", new Color(0.08f, 0.08f, 0.08f));
        Material projectileMat = CreateOrLoadMaterial("Projectile_Yellow", new Color(1.0f, 0.85f, 0.1f));

        Quaternion facePlayerStart = Quaternion.Euler(0f, 180f, 0f);

        CreateEnemy<EnemyGrunt>("Enemy_Grunt_1", new Vector3(-8f, 0f, 40f), facePlayerStart, gruntMat, eyeMat, levelMask);
        CreateEnemy<EnemyGrunt>("Enemy_Grunt_2", new Vector3(8f, 0f, 42f), facePlayerStart, gruntMat, eyeMat, levelMask);

        EnemyShooter shooter1 = CreateEnemy<EnemyShooter>("Enemy_Shooter_1", new Vector3(0f, 0f, 47f), facePlayerStart, shooterMat, eyeMat, levelMask);
        EnemyShooter shooter2 = CreateEnemy<EnemyShooter>("Enemy_Shooter_2", new Vector3(-12f, 0f, 22f), facePlayerStart, shooterMat, eyeMat, levelMask);
        if (shooter1 != null) AssignObjectReference(shooter1, "projectileMaterial", projectileMat);
        if (shooter2 != null) AssignObjectReference(shooter2, "projectileMaterial", projectileMat);

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("Enemies added. Save the scene (Ctrl+S), then press Play. " +
                  "Red = Grunt (melee), purple = Shooter (ranged).");
    }

    private static void EnsureNavMeshBaker(int levelMask)
    {
        if (Object.FindFirstObjectByType<NavMeshBaker>() != null)
        {
            return;
        }

        GameObject bakerObject = new GameObject("NavMeshBaker");
        Undo.RegisterCreatedObjectUndo(bakerObject, "Create NavMeshBaker");
        NavMeshBaker baker = bakerObject.AddComponent<NavMeshBaker>();
        AssignLayerMask(baker, "geometryLayers", levelMask, isMask: true);
    }

    // Builds one enemy: a root with the collider + script (pivot at the feet),
    // a capsule body and a dark "visor" so you can see which way it faces.
    private static T CreateEnemy<T>(string name, Vector3 position, Quaternion rotation,
        Material bodyMat, Material eyeMat, int sightBlockerMask) where T : EnemyBase
    {
        if (GameObject.Find(name) != null)
        {
            return null; // already in the scene
        }

        int hittable = LayerMask.NameToLayer("Hittable");

        GameObject root = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(root, "Create Enemy");
        root.transform.SetPositionAndRotation(position, rotation);
        root.layer = hittable;

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 1f, 0f);
        collider.height = 2f;
        collider.radius = 0.5f;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 1f, 0f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().sharedMaterial = bodyMat;
        body.layer = hittable;

        GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visor.name = "Visor";
        visor.transform.SetParent(root.transform, false);
        visor.transform.localPosition = new Vector3(0f, 1.5f, 0.42f);
        visor.transform.localScale = new Vector3(0.6f, 0.15f, 0.15f);
        Object.DestroyImmediate(visor.GetComponent<Collider>());
        visor.GetComponent<Renderer>().sharedMaterial = eyeMat;
        visor.layer = hittable;

        T enemy = root.AddComponent<T>();
        AssignLayerMask(enemy, "sightBlockers", sightBlockerMask, isMask: true);
        return enemy;
    }

    // ---------------- HUD ----------------

    [MenuItem("Momentum/Add HUD To Scene")]
    public static void AddHUDToScene()
    {
        if (Object.FindFirstObjectByType<MomentumHUD>() != null)
        {
            Debug.Log("MomentumSceneBuilder: the scene already has a HUD.");
            return;
        }

        GameObject hud = new GameObject("HUD");
        Undo.RegisterCreatedObjectUndo(hud, "Create HUD");
        hud.AddComponent<MomentumHUD>();

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(hud.scene);
        Debug.Log("HUD added. Save the scene (Ctrl+S), then press Play.");
    }

    // triggerSize: width (X), height (Y), depth (Z) of the trigger; defaults to a 4 x 3 x 1 gate.
    private static void CreateCheckpointIfMissing(string name, Vector3 position, Quaternion rotation,
        Vector3? triggerSize = null)
    {
        if (GameObject.Find(name) != null)
        {
            return;
        }

        GameObject checkpoint = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(checkpoint, "Create Checkpoint");
        checkpoint.transform.SetPositionAndRotation(position, rotation);
        BoxCollider box = checkpoint.AddComponent<BoxCollider>();
        box.isTrigger = true;
        Vector3 size = triggerSize ?? new Vector3(4f, 3f, 1f);
        box.center = new Vector3(0f, size.y * 0.5f, 0f);
        box.size = size;
        checkpoint.AddComponent<Checkpoint>();
    }

    // ---------------- Layers ----------------

    private static void EnsureLayer(string layerName)
    {
        Object tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        SerializedObject tagManager = new SerializedObject(tagManagerAsset);
        SerializedProperty layersProp = tagManager.FindProperty("layers");

        for (int i = 0; i < layersProp.arraySize; i++)
        {
            SerializedProperty existing = layersProp.GetArrayElementAtIndex(i);
            if (existing.stringValue == layerName)
            {
                return; // already exists
            }
        }

        for (int i = 8; i < layersProp.arraySize; i++) // slots 0-7 are built-in/reserved
        {
            SerializedProperty slot = layersProp.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return;
            }
        }

        Debug.LogWarning($"MomentumSceneBuilder: no free layer slot for '{layerName}'. " +
                          "Add it manually in Edit > Project Settings > Tags and Layers.");
    }

    // ---------------- Materials ----------------

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string folderName = System.IO.Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, folderName);
    }

    private static Material CreateOrLoadMaterial(string name, Color color)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            return existing;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");

        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", color); // URP/Lit
        }
        if (mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", color); // Built-in Standard / Diffuse
        }

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ---------------- Level geometry ----------------

    private static void BuildGround(Material mat)
    {
        GameObject ground = FindOrCreatePrimitive("Ground", PrimitiveType.Cube);
        ground.transform.position = new Vector3(0f, -0.5f, 20f);
        ground.transform.localScale = new Vector3(40f, 1f, 60f);
        ground.layer = LayerMask.NameToLayer("Ground");
        ground.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void BuildWallRunCorridor(Material mat)
    {
        CreateWall("WallRun_Left", new Vector3(-1.75f, 2.5f, 20f), new Vector3(0.5f, 5f, 20f), mat);
        CreateWall("WallRun_Right", new Vector3(1.75f, 2.5f, 20f), new Vector3(0.5f, 5f, 20f), mat);
    }

    private static void CreateWall(string name, Vector3 position, Vector3 scale, Material mat)
    {
        GameObject wall = FindOrCreatePrimitive(name, PrimitiveType.Cube);
        wall.transform.position = position;
        wall.transform.localScale = scale;
        wall.layer = LayerMask.NameToLayer("Wall");
        wall.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static GameObject FindOrCreatePrimitive(string name, PrimitiveType type)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        return obj;
    }

    // ---------------- Player ----------------

    private static void BuildPlayer(Material mat)
    {
        GameObject existingPlayer = GameObject.Find("Player");
        if (existingPlayer != null)
        {
            Object.DestroyImmediate(existingPlayer);
        }

        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(0f, 0.05f, 5f); // feet near ground, before the corridor

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.4f;
        controller.center = new Vector3(0f, 1f, 0f);

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Visual_Capsule";
        visual.transform.SetParent(player.transform);
        visual.transform.localPosition = new Vector3(0f, 1f, 0f);
        Object.DestroyImmediate(visual.GetComponent<CapsuleCollider>()); // CharacterController already handles collision
        visual.GetComponent<Renderer>().sharedMaterial = mat;

        GameObject cameraObj = new GameObject("PlayerCamera");
        cameraObj.transform.SetParent(player.transform);
        cameraObj.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        cameraObj.AddComponent<Camera>();
        cameraObj.AddComponent<AudioListener>();
        CameraLook look = cameraObj.AddComponent<CameraLook>();

        PlayerMovementController movement = player.AddComponent<PlayerMovementController>();
        GrappleHookController grapple = player.AddComponent<GrappleHookController>();
        MomentumMeleeAttack attack = player.AddComponent<MomentumMeleeAttack>();

        AssignObjectReference(look, "playerBody", player.transform);
        AssignObjectReference(movement, "playerCamera", cameraObj.transform);
        AssignObjectReference(grapple, "playerCamera", cameraObj.transform);
        AssignObjectReference(attack, "playerCamera", cameraObj.transform);

        AssignLayerMask(movement, "groundLayer", LayerMask.NameToLayer("Ground"));
        AssignLayerMask(movement, "wallLayer", LayerMask.NameToLayer("Wall"));
        AssignLayerMask(grapple, "grappleableLayer", LayerMask.GetMask("Wall", "Grappleable"), isMask: true);
        AssignLayerMask(attack, "hittableLayer", LayerMask.NameToLayer("Hittable"));
    }

    private static void AssignFloat(Object component, string fieldName, float value)
    {
        SerializedObject so = new SerializedObject(component);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogWarning($"MomentumSceneBuilder: field '{fieldName}' not found on {component.GetType().Name}.");
            return;
        }
        prop.floatValue = value;
        so.ApplyModifiedProperties();
    }

    private static void AssignObjectReference(Object component, string fieldName, Object value)
    {
        SerializedObject so = new SerializedObject(component);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogWarning($"MomentumSceneBuilder: field '{fieldName}' not found on {component.GetType().Name}.");
            return;
        }
        prop.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    // Pass a layer index (default) or, with isMask: true, a ready-made bit mask.
    private static void AssignLayerMask(Object component, string fieldName, int layerIndexOrMask, bool isMask = false)
    {
        SerializedObject so = new SerializedObject(component);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogWarning($"MomentumSceneBuilder: field '{fieldName}' not found on {component.GetType().Name}.");
            return;
        }
        prop.intValue = isMask ? layerIndexOrMask : 1 << layerIndexOrMask;
        so.ApplyModifiedProperties();
    }

    // ---------------- Enemies ----------------

    private static void BuildEnemies(Material mat)
    {
        CreateEnemy("TestEnemy_1", new Vector3(3f, 0.5f, 35f), mat);
        CreateEnemy("TestEnemy_2", new Vector3(-3f, 0.5f, 38f), mat);
    }

    private static void CreateEnemy(string name, Vector3 position, Material mat)
    {
        GameObject enemy = FindOrCreatePrimitive(name, PrimitiveType.Cube);
        enemy.transform.position = position;
        enemy.layer = LayerMask.NameToLayer("Hittable");
        enemy.GetComponent<Renderer>().sharedMaterial = mat;
        enemy.AddComponent<TestDummyEnemy>();
    }
}
#endif
