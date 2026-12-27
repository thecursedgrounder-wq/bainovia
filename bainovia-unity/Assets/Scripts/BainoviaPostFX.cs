using UnityEngine;

/// <summary>
/// Lightweight Built-in RP colour grade for the storm-night look: cool tint,
/// reduced saturation, soft contrast, film grain and a vignette that frames the
/// play area. Runs as a single image-effect blit on the main camera.
/// </summary>
[DisallowMultipleComponent]
public class BainoviaPostFX : MonoBehaviour
{
    public Shader gradeShader;
    [Range(0f, 1f)] public float vignette = 0.52f;
    [Range(0.5f, 1.5f)] public float contrast = 1.08f;
    [Range(0f, 1.5f)] public float saturation = 0.86f;
    public Color tint = new Color(0.90f, 0.96f, 1.08f, 1f);
    public Color lift = new Color(0.002f, 0.005f, 0.012f, 1f);
    public Color shadowTint = new Color(0.10f, 0.22f, 0.48f, 0.35f);
    [Range(0f, 0.1f)] public float grain = 0.014f;
    [Range(0f, 1f)] public float aurora = 0.55f;

    Material material;

    void OnEnable()
    {
        if (gradeShader == null) gradeShader = Shader.Find("Hidden/BainoviaGrade");
        if (gradeShader != null)
            material = new Material(gradeShader) { hideFlags = HideFlags.HideAndDontSave };
    }

    void OnDisable()
    {
        if (material != null)
        {
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
            material = null;
        }
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null)
        {
            Graphics.Blit(source, destination);
            return;
        }
        material.SetFloat("_Vignette", vignette);
        material.SetFloat("_Contrast", contrast);
        material.SetFloat("_Saturation", saturation);
        material.SetColor("_Tint", tint);
        material.SetColor("_Lift", lift);
        material.SetColor("_ShadowTint", shadowTint);
        material.SetFloat("_Grain", grain);
        material.SetFloat("_AuroraStrength", aurora);
        Graphics.Blit(source, destination, material);
    }
}
