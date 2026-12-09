// Fx.cs
//
// Visual impact effects, all built from code (no particle assets needed):
//   Fx.Debris(...)        - burst of small tumbling cubes (hits, enemy deaths)
//   Fx.DamageNumber(...)  - floating damage number at a hit point
//   Fx.HitStop(...)       - freezes time for a split second on heavy hits

using UnityEngine;

public static class Fx
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
    private static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

    /// <summary>
    /// Spawns 'count' small cubes flying out from 'position'. If 'material' is
    /// null the default material is used; 'color' tints every piece.
    /// </summary>
    public static void Debris(Vector3 position, Material material, Color color, int count, float speed,
        float size, float lifetime = 0.7f)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);

        for (int i = 0; i < count; i++)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Debris";
            Object.DestroyImmediate(piece.GetComponent<Collider>()); // purely visual

            piece.transform.position = position + Random.insideUnitSphere * 0.3f;
            piece.transform.rotation = Random.rotation;
            piece.transform.localScale = Vector3.one * size * Random.Range(0.6f, 1.3f);

            Renderer renderer = piece.GetComponent<Renderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }
            renderer.SetPropertyBlock(block);

            Vector3 velocity = Random.onUnitSphere * speed + Vector3.up * speed * 0.6f;
            piece.AddComponent<DebrisPiece>().Init(velocity, lifetime * Random.Range(0.7f, 1.2f));
        }
    }

    public static void DamageNumber(Vector3 position, float amount)
    {
        global::DamageNumber.Spawn(position, amount);
    }

    /// <summary>A short floating message, e.g. "BLOCKED".</summary>
    public static void FloatingText(Vector3 position, string message, Color color, float characterSize = 0.05f)
    {
        global::DamageNumber.SpawnText(position, message, color, characterSize);
    }

    public static void HitStop(float duration)
    {
        FxRunner.Instance.HitStop(duration);
    }
}
