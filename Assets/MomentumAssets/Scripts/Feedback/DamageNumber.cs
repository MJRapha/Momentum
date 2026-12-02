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
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        GameObject go = new GameObject("DamageNumber");
        go.transform.position = position + Vector3.up * 0.4f;

        TextMesh mesh = go.AddComponent<TextMesh>();
        mesh.font = font;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        mesh.text = Mathf.RoundToInt(amount).ToString();
        mesh.fontSize = 64;
        mesh.fontStyle = FontStyle.Bold;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;

        float strength = Mathf.InverseLerp(15f, 60f, amount); // 0 = weak hit, 1 = huge hit
        mesh.characterSize = Mathf.Lerp(0.035f, 0.08f, strength);
        mesh.color = strength < 0.35f ? Color.white
                   : strength < 0.7f ? new Color(1f, 0.65f, 0.15f)
                   : new Color(1f, 0.25f, 0.2f);

        DamageNumber number = go.AddComponent<DamageNumber>();
        number.text = mesh;
        number.baseColor = mesh.color;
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
