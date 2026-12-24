using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Demo controller for the Tengwang Pavilion VR exhibition scene.
/// Space toggles the Fresnel selection highlight on the miniature pavilion.
/// The same intensity value can later be driven by an XR ray interactor.
/// </summary>
public class ExhibitHighlightController : MonoBehaviour
{
    public KeyCode toggleKey = KeyCode.Space;
    public KeyCode quitKey = KeyCode.Escape;
    public string heroPrefix = "Mini_";
    public bool showControlsOverlay = true;

    [Header("Rim intensity")]
    [Range(0f, 3f)] public float idleIntensity = 0.18f;
    [Range(0f, 3f)] public float selectedIntensity = 1.85f;
    [Range(0f, 1f)] public float pulseAmount = 0.18f;
    [Range(0.1f, 15f)] public float pulseSpeed = 3.5f;
    [Range(0.1f, 20f)] public float transitionSpeed = 7f;

    public bool Selected { get; private set; }

    private readonly List<Renderer> _rimRenderers = new List<Renderer>();
    private MaterialPropertyBlock _propertyBlock;
    private float _currentIntensity;
    private bool _cached;

    private void Awake()
    {
        QualitySettings.antiAliasing = Mathf.Max(QualitySettings.antiAliasing, 8);
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        EnsureCache();
        _currentIntensity = idleIntensity;
        ApplyIntensity(_currentIntensity);
    }

    private void Update()
    {
        if (Input.GetKeyDown(quitKey))
        {
            Application.Quit();
        }

        if (Input.GetKeyDown(toggleKey))
        {
            Selected = !Selected;
        }

        float target = Selected
            ? selectedIntensity + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount
            : idleIntensity;
        _currentIntensity = Mathf.MoveTowards(_currentIntensity, target, transitionSpeed * Time.deltaTime);
        ApplyIntensity(_currentIntensity);
    }

    private void OnGUI()
    {
        if (!showControlsOverlay) return;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.95f, 0.90f, 0.78f, 1f) }
        };
        string state = Selected ? "ON" : "OFF";
        string message = "Tengwang Night Exhibition Demo    SPACE: Highlight " + state + "    ESC: Quit";
        Rect box = new Rect(18f, Screen.height - 66f, 610f, 42f);
        GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.72f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(box, message, style);
    }

    public void SetSelectedImmediate(bool selected, float intensityOverride = -1f)
    {
        Selected = selected;
        _currentIntensity = intensityOverride >= 0f
            ? intensityOverride
            : (selected ? selectedIntensity : idleIntensity);
        ApplyIntensity(_currentIntensity);
    }

    public void ApplyImmediate(float intensity)
    {
        _currentIntensity = intensity;
        ApplyIntensity(intensity);
    }

    private void EnsureCache()
    {
        if (_cached) return;
        _cached = true;
        _rimRenderers.Clear();
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer.gameObject.name.StartsWith(heroPrefix))
            {
                continue;
            }

            foreach (Material material in renderer.sharedMaterials)
            {
                if (material != null && material.shader != null && material.shader.name == "Tengwang/FresnelHighlight")
                {
                    _rimRenderers.Add(renderer);
                    break;
                }
            }
        }
        _propertyBlock = new MaterialPropertyBlock();
    }

    private void ApplyIntensity(float intensity)
    {
        EnsureCache();
        foreach (Renderer renderer in _rimRenderers)
        {
            if (renderer == null) continue;
            renderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetFloat("_RimIntensity", intensity);
            renderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
