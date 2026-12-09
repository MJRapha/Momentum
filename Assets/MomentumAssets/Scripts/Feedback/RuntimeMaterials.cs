using UnityEngine;

// Primitives made with GameObject.CreatePrimitive at runtime get Unity's built-in
// default material, which URP can't draw in player builds (it shows up magenta).
// Everything created from code uses this URP Lit material instead; colours are
// still set per object through MaterialPropertyBlocks.
public static class RuntimeMaterials
{
    private static Material lit;

    public static Material Lit
    {
        get
        {
            if (lit == null)
            {
                lit = Resources.Load<Material>("MomentumRuntimeLit");
                if (lit == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (shader != null) lit = new Material(shader) { name = "MomentumRuntimeLit (fallback)" };
                }
            }
            return lit;
        }
    }

    // Use the given material if there is one, otherwise the shared URP Lit material.
    public static Material OrLit(Material material)
    {
        return material != null ? material : Lit;
    }
}
