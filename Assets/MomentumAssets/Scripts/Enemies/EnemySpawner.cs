// EnemySpawner.cs
//
// Builds enemies at runtime (the boss uses it to summon Grunts). Makes the
// same shape as the editor's level builder: a capsule body with a dark
// visor, on the Hittable layer, and tells the LevelManager so the enemy
// counter stays correct.

using UnityEngine;

public static class EnemySpawner
{
    public static EnemyGrunt SpawnGrunt(string name, Vector3 position, Quaternion rotation, Material bodyMat, Material eyeMat)
    {
        int hittable = LayerMask.NameToLayer("Hittable");

        GameObject root = new GameObject(name);
        root.transform.SetPositionAndRotation(position, rotation);
        if (hittable >= 0) root.layer = hittable;

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 1f, 0f);
        collider.height = 2f;
        collider.radius = 0.5f;

        AddPart(root.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 1f, 0f), Vector3.one, bodyMat, hittable);
        AddPart(root.transform, PrimitiveType.Cube, "Visor", new Vector3(0f, 1.5f, 0.42f), new Vector3(0.6f, 0.15f, 0.15f), eyeMat, hittable);

        EnemyGrunt grunt = root.AddComponent<EnemyGrunt>();
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.RegisterEnemy();
        }
        return grunt;
    }

    private static void AddPart(Transform parent, PrimitiveType type, string name, Vector3 localPosition, Vector3 scale, Material mat, int layer)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = RuntimeMaterials.OrLit(mat);
        if (layer >= 0) part.layer = layer;
    }
}
