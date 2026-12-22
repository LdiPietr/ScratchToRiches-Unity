using UnityEngine;

/// <summary>One persistent, normalized CRT strength for the entire rendered frame.
/// F7/F8 provide immediate tuning until the options menu is connected.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class ScratchCRTController : MonoBehaviour
{
    private const string PreferenceKey = "STR_Options_CRTStrengthPercentV2";
    private static readonly int StrengthId = Shader.PropertyToID("_ScratchCRTStrength");
    private static readonly int OverrideId = Shader.PropertyToID("_ScratchCRTOverride");
    [SerializeField] private Material crtMaterial;
    public Material CRTMaterial => crtMaterial;
    public bool SuppressForMainMenu { get; set; }
    public bool EffectActive => !SuppressForMainMenu && isActiveAndEnabled && strengthPercent > 0 && crtMaterial != null && crtMaterial.shader.isSupported;
    [SerializeField, Range(0, 100)] private int defaultStrengthPercent = 50;
    [SerializeField, Range(1, 25)] private int keyboardStepPercent = 10;
    private int strengthPercent;

    public int StrengthPercent => strengthPercent;
    public float Strength => strengthPercent / 100f;

    private void OnEnable()
    {
#if UNITY_EDITOR
        strengthPercent = ScratchGameFeelPrefs.GetInt(PreferenceKey, defaultStrengthPercent);
#else
        strengthPercent = PlayerPrefs.GetInt(PreferenceKey, defaultStrengthPercent);
#endif
        strengthPercent = Mathf.Clamp(strengthPercent, 0, 100);
        Apply();
    }

    private void OnDisable()
    {
        Shader.SetGlobalFloat(OverrideId, 0f);
    }

    private void Update()
    {
        // Temporary keyboard controls; no additional runtime UI or input capture.
        int delta = 0;
        if (Input.GetKeyDown(KeyCode.F7)) delta -= keyboardStepPercent;
        if (Input.GetKeyDown(KeyCode.F8)) delta += keyboardStepPercent;
        if (delta == 0) return;
        SetStrengthPercent(strengthPercent + delta);
        Debug.Log("CRT Strength: " + strengthPercent + "%", this);
    }

    // Bind directly to a future options Slider with min=0 and max=1.
    public void SetStrength(float normalized)
    {
        SetStrengthPercent(Mathf.RoundToInt(Mathf.Clamp01(normalized) * 100f));
    }

    public void SetStrengthPercent(int percent)
    {
        int clamped = Mathf.Clamp(percent, 0, 100);
        if (strengthPercent == clamped) return;
        strengthPercent = clamped;
        if (isActiveAndEnabled) Apply();
#if UNITY_EDITOR
        ScratchGameFeelPrefs.SetInt(PreferenceKey, strengthPercent);
        ScratchGameFeelPrefs.Save();
#else
        PlayerPrefs.SetInt(PreferenceKey, strengthPercent);
        PlayerPrefs.Save();
#endif
    }

    public void ResetToDefault() => SetStrengthPercent(defaultStrengthPercent);

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (EffectActive) Graphics.Blit(source, destination, crtMaterial);
        else Graphics.Blit(source, destination);
    }

    private void Apply()
    {
        Shader.SetGlobalFloat(StrengthId, Strength);
        Shader.SetGlobalFloat(OverrideId, 1f);

    }
}
