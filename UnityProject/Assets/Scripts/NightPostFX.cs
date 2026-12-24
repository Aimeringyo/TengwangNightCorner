using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class NightPostFX : MonoBehaviour
{
    public Shader shader;
    [Range(0f, 2f)] public float vignette = 0.55f;
    [Range(0.5f, 1.5f)] public float contrast = 1.08f;
    [Range(0.5f, 1.5f)] public float saturation = 1.05f;
    [Range(0.5f, 2f)] public float exposure = 1.05f;
    [Range(0.2f, 2f)] public float glowThreshold = 0.75f;
    [Range(0f, 2f)] public float glowIntensity = 0.55f;
    public Color warmTint = new Color(1.03f, 0.98f, 0.91f, 1f);
    public Color coolTint = new Color(0.92f, 0.98f, 1.06f, 1f);

    private Material _material;

    private void OnDisable()
    {
        if (_material != null)
        {
            if (Application.isPlaying) Destroy(_material);
            else DestroyImmediate(_material);
            _material = null;
        }
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (shader == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        if (_material == null)
        {
            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        _material.SetFloat("_Vignette", vignette);
        _material.SetFloat("_Contrast", contrast);
        _material.SetFloat("_Saturation", saturation);
        _material.SetFloat("_Exposure", exposure);
        _material.SetFloat("_GlowThreshold", glowThreshold);
        _material.SetFloat("_GlowIntensity", glowIntensity);
        _material.SetColor("_WarmTint", warmTint);
        _material.SetColor("_CoolTint", coolTint);
        Graphics.Blit(source, destination, _material);
    }
}
