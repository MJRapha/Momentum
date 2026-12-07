// SignText.cs
//
// Makes an in-world sign's TextMesh use the depth-tested "Momentum/WorldText"
// shader, so the text no longer shows through walls or appears mirrored
// from behind. Keeps the material in sync with the font's texture, which
// Unity rebuilds as new characters are needed. If the shader is missing or
// unsupported, the default font material is kept.
//
// Added to signs by the level builders.

using UnityEngine;

[RequireComponent(typeof(TextMesh))]
public class SignText : MonoBehaviour
{
    [SerializeField] private Shader shader;

    private Font font;
    private Material material;

    private void Awake()
    {
        font = GetComponent<TextMesh>().font;
        if (shader == null || !shader.isSupported || font == null)
        {
            return;
        }

        material = new Material(shader) { mainTexture = font.material.mainTexture };
        GetComponent<MeshRenderer>().sharedMaterial = material;
        Font.textureRebuilt += OnFontTextureRebuilt;
    }

    private void OnDestroy()
    {
        Font.textureRebuilt -= OnFontTextureRebuilt;
        if (material != null)
        {
            Destroy(material);
        }
    }

    private void OnFontTextureRebuilt(Font rebuilt)
    {
        if (rebuilt == font && material != null)
        {
            material.mainTexture = font.material.mainTexture;
        }
    }
}
