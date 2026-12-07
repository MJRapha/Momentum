// MomentumLevelThemes.cs
//
// Visual themes for the generated levels: sky, fog, sun, ambient light,
// floor color and glowing edge strips along every platform (so edges are
// easy to read mid-jump). Each level builder calls ApplyLevelTheme right
// after BeginLevelScene. Tweak the colors below and rebuild the level.

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class MomentumSceneBuilder
{
    private struct LevelTheme
    {
        public string Id;
        public Color Ground;
        public Color Trim;
        public float TrimGlow;
        public Color SkyTint;
        public Color SkyGround;
        public float Exposure;
        public float Atmosphere;
        public Color Fog;
        public float FogDensity;
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;
        public Color Sun;
        public float SunIntensity;
        public Vector3 SunAngles;
    }

    // Level 1: clear daytime, cyan accents.
    private static readonly LevelTheme ThemeDaylight = new LevelTheme
    {
        Id = "L01",
        Ground = new Color(0.62f, 0.64f, 0.68f),
        Trim = new Color(0.3f, 0.9f, 1f),
        TrimGlow = 2f,
        SkyTint = new Color(0.45f, 0.6f, 0.85f),
        SkyGround = new Color(0.35f, 0.37f, 0.4f),
        Exposure = 1.2f,
        Atmosphere = 0.9f,
        Fog = new Color(0.68f, 0.78f, 0.9f),
        FogDensity = 0.006f,
        AmbientSky = new Color(0.55f, 0.65f, 0.8f),
        AmbientEquator = new Color(0.5f, 0.52f, 0.55f),
        AmbientGround = new Color(0.25f, 0.25f, 0.27f),
        Sun = new Color(1f, 0.96f, 0.88f),
        SunIntensity = 1.3f,
        SunAngles = new Vector3(50f, -30f, 0f),
    };

    // Level 2: sunset ahead of the player, orange accents.
    private static readonly LevelTheme ThemeSunset = new LevelTheme
    {
        Id = "L02",
        Ground = new Color(0.58f, 0.5f, 0.48f),
        Trim = new Color(1f, 0.55f, 0.15f),
        TrimGlow = 2.2f,
        SkyTint = new Color(0.9f, 0.45f, 0.35f),
        SkyGround = new Color(0.3f, 0.2f, 0.22f),
        Exposure = 1.1f,
        Atmosphere = 1.6f,
        Fog = new Color(0.85f, 0.55f, 0.45f),
        FogDensity = 0.008f,
        AmbientSky = new Color(0.75f, 0.5f, 0.55f),
        AmbientEquator = new Color(0.6f, 0.42f, 0.38f),
        AmbientGround = new Color(0.2f, 0.15f, 0.17f),
        Sun = new Color(1f, 0.7f, 0.45f),
        SunIntensity = 1.1f,
        SunAngles = new Vector3(18f, 160f, 0f), // light points back at the player: the sun sits low in front
    };

    // Glowing material for platform edge strips; null = no strips.
    private static Material trimMat;

    private static void ApplyLevelTheme(LevelTheme theme)
    {
        // Floor color and edge-strip glow.
        platformMat = CreateOrUpdateMaterial("Ground_" + theme.Id, theme.Ground);
        trimMat = CreateOrUpdateMaterial("Trim_" + theme.Id, theme.Trim);
        trimMat.EnableKeyword("_EMISSION");
        trimMat.SetColor("_EmissionColor", theme.Trim * theme.TrimGlow);
        trimMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(trimMat);

        // Sky.
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            string skyPath = $"{MaterialsFolder}/Sky_{theme.Id}.mat";
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(skyShader);
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetColor("_SkyTint", theme.SkyTint);
            sky.SetColor("_GroundColor", theme.SkyGround);
            sky.SetFloat("_Exposure", theme.Exposure);
            sky.SetFloat("_AtmosphereThickness", theme.Atmosphere);
            sky.SetFloat("_SunSize", 0.05f);
            sky.SetFloat("_SunSizeConvergence", 4f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
        }

        // Fog gives depth to the long sight lines.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = theme.Fog;
        RenderSettings.fogDensity = theme.FogDensity;

        // Three-color ambient light (needs no lighting bake).
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = theme.AmbientSky;
        RenderSettings.ambientEquatorColor = theme.AmbientEquator;
        RenderSettings.ambientGroundColor = theme.AmbientGround;

        // Sun.
        Light sun = Object.FindFirstObjectByType<Light>();
        if (sun == null)
        {
            sun = new GameObject("Directional Light").AddComponent<Light>();
        }
        sun.type = LightType.Directional;
        sun.color = theme.Sun;
        sun.intensity = theme.SunIntensity;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(theme.SunAngles);
        RenderSettings.sun = sun;
    }

    // Like CreateOrLoadMaterial, but always applies the color (so theme edits take effect).
    private static Material CreateOrUpdateMaterial(string name, Color color)
    {
        Material mat = CreateOrLoadMaterial(name, color);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Thin glowing strip with no collider.
    private static void Trim(string name, Vector3 center, Vector3 size, Quaternion rotation)
    {
        if (trimMat == null)
        {
            return;
        }

        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = name;
        Object.DestroyImmediate(strip.GetComponent<Collider>());
        strip.transform.SetParent(levelRoot, false);
        strip.transform.SetPositionAndRotation(center, rotation);
        strip.transform.localScale = size;
        Renderer renderer = strip.GetComponent<Renderer>();
        renderer.sharedMaterial = trimMat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    // Strips along all four top edges of a flat platform.
    private static void PlatformTrims(string name, float xMin, float xMax, float zMin, float zMax, float top)
    {
        const float w = 0.12f;  // strip width
        const float h = 0.06f;  // strip height above the floor
        float xMid = (xMin + xMax) * 0.5f;
        float zMid = (zMin + zMax) * 0.5f;
        float y = top + h * 0.5f;

        Trim(name + "_TrimL", new Vector3(xMin + w * 0.5f, y, zMid), new Vector3(w, h, zMax - zMin), Quaternion.identity);
        Trim(name + "_TrimR", new Vector3(xMax - w * 0.5f, y, zMid), new Vector3(w, h, zMax - zMin), Quaternion.identity);
        Trim(name + "_TrimF", new Vector3(xMid, y, zMin + w * 0.5f), new Vector3(xMax - xMin, h, w), Quaternion.identity);
        Trim(name + "_TrimB", new Vector3(xMid, y, zMax - w * 0.5f), new Vector3(xMax - xMin, h, w), Quaternion.identity);
    }
}
#endif
