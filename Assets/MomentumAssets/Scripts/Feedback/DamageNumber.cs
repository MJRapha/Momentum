// DamageNumber.cs
//
// A floating damage number that pops up at a hit, drifts upward, always
// faces the camera and fades out. Bigger hits = bigger, hotter-colored
// numbers, so you can see "momentum is the weapon" at a glance.

using UnityEngine;

public class DamageNumber : MonoBehaviour
{
    private const float Lifetime = 0.9f;

    private static Font font;
    private static Camera cachedCamera;

    private TextMesh text;
    private Color baseColor;
    private Vector3 velocity;
    private float age;

    public static void Spawn(Vector3 position, float amount)
    {
        float strength = Mathf.InverseLerp(15f, 60f, amount); // 0 = weak hit, 1 = huge hit
        Color color = strength < 0.35f ? Color.white
                    : strength < 0.7f ? new Color(1f, 0.65f, 0.15f)
                    : new Color(1f, 0.25f, 0.2f);
        SpawnText(position, Mathf.RoundToInt(amount).ToString(), color, Mathf.Lerp(0.035f, 0.08f, strength));
    }

    /// <summary>Any short floating message (e.g. "BLOCKED"); characterSize ~0.03-0.1.</summary>
    public static void SpawnText(Vector3 position, string message, Color color, float characterSize)
    {
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        GameObject go = new GameObject("FloatingText");
        go.transform.position = position + Vector3.up * 0.4f;

        TextMesh mesh = go.AddComponent<TextMesh>();
        mesh.font = font;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        mesh.text = message;
        mesh.fontSize = 64;
        mesh.fontStyle = FontStyle.Bold;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.characterSize = characterSize;
        mesh.color = color;

        DamageNumber number = go.AddComponent<DamageNumber>();
        number.text = mesh;
        number.baseColor = color;
        number.velocity = Vector3.up * 2.5f + Random.insideUnitSphere * 0.6f;
    }

    private void LateUpdate()
    {
        age += Time.deltaTime;
        if (age >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += velocity * Time.deltaTime;
        velocity *= 1f - 2.5f * Time.deltaTime;

        Camera cam = GetCamera();
        if (cam != null)
        {
            transform.rotation = cam.transform.rotation; // billboard
        }

        // Fade out during the last 40% of its life.
        float fade = Mathf.Clamp01((Lifetime - age) / (Lifetime * 0.4f));
        text.color = new Color(baseColor.r, baseColor.g, baseColor.b, fade);
    }

    private static Camera GetCamera()
    {
        if (cachedCamera == null || !cachedCamera.isActiveAndEnabled)
        {
            cachedCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        }
        return cachedCamera;
    }
}
