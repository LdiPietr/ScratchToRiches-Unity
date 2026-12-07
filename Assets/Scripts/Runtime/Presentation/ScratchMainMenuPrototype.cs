using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
#endif

/// <summary>Isolated TV intro proof of concept. All scene geometry and UI are editor-baked.</summary>
public sealed class ScratchMainMenuPrototype : MonoBehaviour
{
    public enum Phase { Black, LightOn, RevealHold, Approach, Power, Boot, Title, Zoom, Menu, Handoff, SwitchPress }
    [Header("Baked references")]
    public Camera view;
    public Transform tvCentre, screenCentre;
    public Renderer screen, powerGlow;
    public Collider powerButton;
    public Transform powerHardware;
    public Material screenOff, screenOn, glowOff, glowOn;
    public GameObject titleGroup, menuGroup, bootLine, scanlines;
    public TMP_Text prompt, powerHint;
    public Image crtBrand;
    public Transform smokeSource, cigarEmber;
    public Transform cigarPlume;
    public Transform lightShaft;
    public Transform foregroundHaze, nearRoomHaze;
    public Transform cinematicOverlay;
    [Header("01 - Opening and light")]
    [Min(0f)] public float blackSeconds = 1f;
    [Min(.05f)] public float lightFadeSeconds = 6.2f;
    [Min(0f)] public float revealHoldSeconds = 1.2f;
    [Range(0f, 3f)] public float lightIntensity = 1.35f;
    [Range(0f, .5f)] public float ambientIntensity = .022f;
    [Header("Classic warm noir lighting")]
    public Color lampTint = new Color(1f, .85f, .67f, 1f);
    [Range(0f, .30f)] public float lampInstability = .30f;
    [Range(.05f, 1f)] public float lampBreathingFrequency = .18f;
    [Range(.01f, .2f)] public float shadowFloor = .065f;
    [Range(0f, 2f)] public float smokeHighlight = 1.35f;
    [Range(0f, 1f)] public float foregroundSideLight = .55f;
    [Range(.05f, .35f)] public float smokeExtinction = .095f;
    [Range(0f, 1f)] public float keyEdgeHighlight = .26f;
    public Transform practicalFixture;
    public Vector3 lampPosition = new Vector3(-.37f, 5.65f, -2.05f);
    public Vector3 lampTarget = new Vector3(-.37f, 2.03f, -.975f);
    [Range(10f, 100f)] public float lampAngle = 47f;
    [Min(.05f)] public float lampIgnitionSeconds = 3.2f;
    [Min(.1f)] public float lampSwingSeconds = 5.8f;
    [Range(0f, 4f)] public float lampSweepAmplitudeX = .04f;
    [Range(0f, 1f)] public float lampSweepAmplitudeY = .01f;
    [Range(.1f, 1f)] public float lampSweepFrequency = .18f;
    [Range(0f, 2f)] public float lampSweepDamping = .65f;
    [Range(0f, 1f)] public float lampPhysicalSwing = .015f;
    [Range(.01f, .20f)] public float lampEdgeSoftness = .095f;
    [Min(.1f)] public float beamLength = 12f;
    [Min(.1f)] public float beamWidth = 12f;
    public float beamDepth = .85f;
    [Header("Atmospheric scattering")]
    [Range(0f, 1f)] public float hazeDensity = .64f;
    [Range(0f, 1f)] public float dustIntensity = .42f;
    [Range(0f, 2f)] public float dustSpeed = .32f;
    [Range(0f, 1f)] public float shaftTurbulence = .68f;
    [Range(.5f, 2f)] public float dustSize = 1.25f;
    [Range(0f, .25f)] public float dustPopulation = .075f;
    [Range(0f, 1f)] public float dustScreenClear = .80f;
    [Range(1f, 2f)] public float atmosphereEdgeFeather = 1.40f;
    [Range(0f, 1f)] public float foregroundMist = .46f;
    [Range(0f, 2f)] public float roomSmokeDensity = 1.65f;
    [Range(0f, 1f)] public float upperSmokeAccumulation = .85f;
    public float nearRoomDepth = -20f;
    [Min(1f)] public float nearRoomWidth = 48f;
    [Min(1f)] public float nearRoomHeight = 28f;
    [Range(0f, 1f)] public float beamIrregularity = .62f;
    [Range(0f, 1f)] public float smokeInBeam = .72f;
    public Vector2 airCurrent = new Vector2(.10f, .045f);
    public float hazeFrontDepth = -2.4f;
    public float hazeNearDepth = -7.5f;
    [Range(0f, 1f)] public float diffuseFill = .075f;
    [Range(.5f, 4f)] public float beamFeather = 2.4f;
    [Range(0f, 3f)] public float beamIntensity = .78f;
    public AnimationCurve lightCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Header("02 - Camera approach")]
    [Min(1f)] public float approachDistance = 36f;
    public Vector2 startOffset = new Vector2(-3.2f, 1.2f);
    [Range(15f, 80f)] public float cameraFov = 40f;
    [Min(.1f)] public float approachSeconds = 4.65f;
    [Min(0f)] public float approachStartDelay = .35f;
    [Range(1.02f, 2f)] public float framingPadding = 1.12f;
    [Tooltip("World-distance progress. Authored speed ramp; no additional perspective remapping.")]
    public AnimationCurve approachCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 0f), new Keyframe(.10f, .025f, .65f, .65f),
        new Keyframe(.20f, .165f, 2.0f, 2.0f), new Keyframe(.35f, .55f, 2.4f, 2.4f),
        new Keyframe(.50f, .865f, .9f, .9f), new Keyframe(.70f, .96f, .25f, .25f),
        new Keyframe(.88f, .992f, .10f, .10f), new Keyframe(1f, 1f, 0f, 0f));
    [Header("Human camera movement")]
    public Vector2 walkingArc = new Vector2(.72f, -.16f);
    [Min(0f)] public float walkingFrequency = .82f;
    [Range(.05f, .5f)] public float walkingRampIn = .22f;
    public Vector2 walkingSway = new Vector2(.085f, .042f);
    public Vector3 walkingRotation = new Vector3(.23f, .32f, .22f);
    [Range(0f, 1f)] public float walkingIrregularity = .42f;
    [Range(0f, 2f)] public float headDrift = .35f;
    [Range(0f, 1f)] public float stepHesitation = .08f;
    [Range(0f, 1f)] public float weightTransfer = .22f;
    [Header("Standing camera / breathing")]
    [Range(0f, .5f)] public float breathingFrequency = .22f;
    public Vector2 breathingOffset = new Vector2(.012f, .022f);
    public Vector3 breathingRotation = new Vector3(.10f, .06f, .04f);
    [Min(.05f)] public float breathingBlendSeconds = 1.15f;
    [Header("03 - Smoke")]
    [Range(0f, 3f)] public float smokeDensity = .82f;
    [Range(0f, 3f)] public float smokeSpeed = .9f;
    [Range(0f, 2f)] public float smokeSourceStrength = .55f;
    [Range(.05f, 1f)] public float smokeRiseSpeed = .36f;
    [Range(0f, .8f)] public float smokeCurl = .34f;
    [Range(.05f, .8f)] public float smokeSpread = .34f;
    [Header("04 - CRT and final zoom")]
    [Min(.1f)] public float bootSeconds = 1.4f;
    [Min(.1f)] public float zoomSeconds = 2.8f;
    public AnimationCurve zoomCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Min(.05f)] public float titleFadeSeconds = .85f;
    [Min(.05f)] public float menuFadeSeconds = .85f;
    [Min(.05f)] public float powerFadeSeconds = .65f;
    [Range(0f, .20f)] public float crtFlicker = .065f;
    [Range(0f, .5f)] public float crtWarmup = .16f;
    [Range(0f, 1f)] public float zoomCrossfade = .65f;
    [Range(0f, 1f)] public float crtFlashIntensity = .64f;
    [Header("Cinematic finish")]
    [Range(0f, .5f)] public float vignetteStrength = .23f;
    [Range(0f, .1f)] public float filmGrain = .082f;
    public float screenWidth = 2.94f, screenHeight = 2.16f;
    public Phase Current { get; private set; }

    private static string StartPrompt => ScratchOptionsMenu.StartupPrompt;
    public bool TitleReady => Current == Phase.Title && elapsed >= Mathf.Max(.12f,titleFadeSeconds*.8f);



    private float elapsed;
    private ScratchIntroAudio introAudio;
    private int nextFootfall;
    private bool introChannelPlayed, tubeSettled;
    private Vector3 from, to;
    private Quaternion rotationFrom, rotationTo;
    private float earlyApproachProgress = -1f;
    private float delayDisplacement;
    private bool qa;
    private bool qaReady;
    private bool handoffStarted;
    private float phosphorMatch;
    private static readonly int PhosphorMatchId = Shader.PropertyToID("_ScratchIntroPhosphorMatch");
    private AsyncOperation preloadedMenu;
    private const string GameScenePath = "Assets/Scenes/ScratchToRiches.unity";
    private float qaClock;
#if UNITY_EDITOR
    private RecorderController qaRecorder;
    private RecorderControllerSettings qaRecorderSettings;
    private MovieRecorderSettings qaMovieSettings;
    private bool qaRecordingStarted;
    private const int QaVideoFps = 30;
#endif
    private float lightLevel, lightSweep;
    private float lampSwingClock, minLampOffset, maxLampOffset;
    private float minLampModulation = 1f, maxLampModulation;
    private float lastWorldProgress, maxBacktrack;
    private Vector3 activeLampTarget;
    private float activeLampAngle;
    private Vector3 lastApproachBase;
    private Vector3 standingPosition;
    private Quaternion standingRotation;
    private float standingClock;
    private float maxBreathingOffset;
    private float maxApproachDeviation;
    private float apparentMidProgress = -1f;
    private GameObject physicalControls;
    private float smokeClock;
    private float smokeOpacity = 1f, crtLevel, bootFlash, powerLevel;
    private float titleAlpha, menuAlpha, zoomBrandStart, zoomPromptStart;
    private TMP_Text[] titleLabels, menuLabels;
    private CanvasGroup titleOrnament;
    private Canvas screenCanvas, controlsCanvas;
    private RectTransform titleRect, menuRect;
    private Vector3 powerCentre, powerRestPosition;
    private const float SwitchTravel = .048f;
    private const float SwitchPressSeconds = .19f;
    private static readonly int StandbyLensId = Shader.PropertyToID("_ScratchIntroStandbyLens");
    private static readonly int FxId = Shader.PropertyToID("_ScratchIntroFx");
    private static readonly int LightingId = Shader.PropertyToID("_ScratchIntroLighting");
    private static readonly int LampId = Shader.PropertyToID("_ScratchIntroLamp");
    private static readonly int TargetId = Shader.PropertyToID("_ScratchIntroTarget");
    private static readonly int BeamId = Shader.PropertyToID("_ScratchIntroBeam");
    private static readonly int AtmospherePolishId = Shader.PropertyToID("_ScratchIntroAtmospherePolish");
    private static readonly int ScreenRegionId = Shader.PropertyToID("_ScratchIntroScreenRegion");
    private static readonly int BrandOpacityId = Shader.PropertyToID("_ScratchIntroBrandOpacity");
    private static readonly int BrandTextureId = Shader.PropertyToID("_CRTBrandTex");
    private static readonly int SourceId = Shader.PropertyToID("_ScratchIntroSmokeSource");
    private static readonly int PlumeId = Shader.PropertyToID("_ScratchIntroPlume");
    private static readonly int ChiaroscuroId = Shader.PropertyToID("_ScratchIntroChiaroscuro");
    private static readonly int NoirId = Shader.PropertyToID("_ScratchIntroNoir");
    private static readonly int RoomSmokeId = Shader.PropertyToID("_ScratchIntroRoomSmoke");
    private static readonly int AirId = Shader.PropertyToID("_ScratchIntroAir");
    private static readonly int AtmosphereId = Shader.PropertyToID("_ScratchIntroAtmosphere");
    private static readonly int VolumeId = Shader.PropertyToID("_ScratchIntroVolume");
    private static readonly int CrtId = Shader.PropertyToID("_ScratchIntroCRT");
    private static readonly int HandoffId = Shader.PropertyToID("_ScratchIntroHandoff");
    private static readonly int SignalColorId = Shader.PropertyToID("_ScratchIntroSignalColor");
    private static readonly int ChannelBandId = Shader.PropertyToID("_ScratchIntroChannelBand");
    private float handoffCover, channelBand;
    private static readonly int CinemaId = Shader.PropertyToID("_ScratchIntroCinema");
    private static readonly int ActiveId = Shader.PropertyToID("_ScratchIntroActive");
    private bool oldCursor;
    private readonly List<string> report = new List<string>();
    private const string QaKey = "Scratchaholic.MainMenuPrototype.QA";

    private void Awake()
    {
        oldCursor = Cursor.visible;
        Cursor.visible = false;
        bool english = ScratchLocalization.English;
        prompt.text = StartPrompt;
        prompt.gameObject.SetActive(false);
        powerHint.text = english ? "SWITCH ON" : "ACCENDI";
        titleGroup.SetActive(false);
        menuGroup.SetActive(false);
        bootLine.SetActive(false);
        scanlines.SetActive(false);
        powerHint.gameObject.SetActive(false);
        screen.sharedMaterial = screenOff;
        powerGlow.sharedMaterial = glowOn;
        physicalControls = powerHint.transform.parent.gameObject;
        screenCanvas = titleGroup.GetComponentInParent<Canvas>(true);
        controlsCanvas = physicalControls.GetComponent<Canvas>();
        titleRect = (RectTransform)titleGroup.transform;
        menuRect = (RectTransform)menuGroup.transform;
        titleLabels = titleGroup.GetComponentsInChildren<TMP_Text>(true);
        if (crtBrand != null)
        {
            foreach (var label in titleLabels) label.enabled = label == prompt;
            // Keep the baked sprite reference, but only the tube's material renders it.
            crtBrand.enabled = false;
        }
        titleOrnament = titleGroup.transform.Find("CRT typographic rule")?.GetComponent<CanvasGroup>();
        menuLabels = menuGroup.GetComponentsInChildren<TMP_Text>(true);
        powerCentre = powerButton.bounds.center;
        powerRestPosition = powerButton.transform.localPosition;
        Vector3 jewel = powerGlow.bounds.center;
        Shader.SetGlobalVector(StandbyLensId, new Vector4(jewel.x,jewel.y,jewel.z,powerHardware != null ? 1f : 0f));
        ApplyBrandOpacity(0f);
        if (titleOrnament != null)
        {
            titleOrnament.alpha = 0f;
            if (crtBrand != null) titleOrnament.gameObject.SetActive(false);
        }
        SetAlpha(menuLabels, 0f);
        physicalControls.SetActive(false);
        view.backgroundColor = Color.black;
        view.fieldOfView = cameraFov;
        view.transform.position = tvCentre.position + new Vector3(startOffset.x, startOffset.y, -approachDistance);
        view.transform.LookAt(tvCentre.position);
        Shader.SetGlobalFloat(ActiveId, 1f);
        lightSweep = 0f;
        SetLight(0f);
        powerLevel = StandbyPulse(0f);
        Shader.SetGlobalVector(FxId, new Vector4(0f,0f,0f,powerLevel));
        Shader.SetGlobalVector(CinemaId, Vector4.zero);
        UpdateCinematicOverlay();
        ScratchOptionsMenu.ApplySavedAudio();
        introAudio = ScratchIntroAudio.GetOrCreate();
        introAudio.BeginIntro();
        Enter(Phase.Black);
#if UNITY_EDITOR
        qa = UnityEditor.EditorPrefs.GetBool(QaKey, false);
        UnityEditor.EditorPrefs.DeleteKey(QaKey);
        if (qa) StartCoroutine(RunQA());
#endif
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR
        StopQaRecording();
#endif
        Cursor.visible = oldCursor;
        Shader.SetGlobalFloat(ActiveId, 0f);
        Shader.SetGlobalFloat(HandoffId, 0f);
        Shader.SetGlobalFloat(PhosphorMatchId, 0f);
        Shader.SetGlobalVector(FxId, Vector4.zero);
        Shader.SetGlobalVector(StandbyLensId, Vector4.zero);
        Shader.SetGlobalVector(CinemaId, Vector4.zero);
        Shader.SetGlobalVector(AirId, Vector4.zero);
        Shader.SetGlobalVector(RoomSmokeId, Vector4.zero);
        Shader.SetGlobalVector(NoirId, Vector4.zero);
        Shader.SetGlobalVector(ChiaroscuroId, Vector4.zero);
        Shader.SetGlobalVector(SourceId, Vector4.zero);
        Shader.SetGlobalVector(PlumeId, Vector4.zero);
        Shader.SetGlobalVector(AtmospherePolishId, Vector4.zero);
        Shader.SetGlobalVector(ScreenRegionId, Vector4.zero);
        Shader.SetGlobalFloat(BrandOpacityId, 0f);
    }

    private float LampModulation(float clock)
    {
        // Suggest an unstable ballast through a shallow, non-periodic shimmer,
        // not literal mains-frequency flashing or a lamp that cuts out.
        float activity = Mathf.PerlinNoise(clock * lampBreathingFrequency + 5.41f, 4.83f);
        float envelope = Mathf.Lerp(.72f, 1f, Mathf.Clamp01(activity));
        float irregular = Mathf.Clamp01(Mathf.PerlinNoise(clock * 5.2f + 13.42f, 3.19f));
        float texture = Mathf.Clamp01(Mathf.PerlinNoise(clock * 9.1f + 2.73f, 6.37f));
        float grain = .85f * irregular + .15f * texture;
        float instability = Mathf.Clamp(lampInstability, 0f, .30f);
        return Mathf.Clamp(.945f + instability * envelope * (grain - .48f), .83f, .997f);
    }

    private float LampVariation(float from, float to)
    {
        float low=1f, high=0f;
        for(float t=from;t<=to+.001f;t+=1f/30f)
        {
            float gain=LampModulation(t);
            low=Mathf.Min(low,gain);
            high=Mathf.Max(high,gain);
        }
        return high-low;
    }

    private void SetLight(float amount)
    {
        lightLevel = Mathf.Clamp01(amount);
        float modulation = LampModulation(Mathf.Max(0f, qaClock - blackSeconds));
        if (lightLevel > .99f)
        {
            minLampModulation = Mathf.Min(minLampModulation, modulation);
            maxLampModulation = Mathf.Max(maxLampModulation, modulation);
        }
        Shader.SetGlobalVector(NoirId, new Vector4(lampTint.r, lampTint.g, lampTint.b, shadowFloor));
        Shader.SetGlobalVector(ChiaroscuroId, new Vector4(smokeHighlight, foregroundSideLight, smokeExtinction, keyEdgeHighlight));
        Shader.SetGlobalVector(LightingId, new Vector4(lightLevel * modulation, lightIntensity, smokeDensity * smokeOpacity, beamIntensity * smokeOpacity));
        float swingT = Mathf.Clamp01(lampSwingClock / Mathf.Max(.1f, lampSwingSeconds));
        float damping = Mathf.Exp(-lampSweepDamping * lampSwingClock) * (1f - Smooth(swingT));
        float swing = Mathf.Sin(lampSwingClock * lampSweepFrequency * 2f * Mathf.PI) * damping;
        float swayY = Mathf.Sin(lampSwingClock * lampSweepFrequency * Mathf.PI * 4f) * damping;
        activeLampTarget = lampTarget + new Vector3(swing * lampSweepAmplitudeX, swayY * lampSweepAmplitudeY, 0f);
        activeLampAngle = lampAngle;
        Vector3 actualLamp = lampPosition + new Vector3(swing * lampPhysicalSwing, 0f, 0f);
        if (practicalFixture != null)
        {
            Quaternion tilt = Quaternion.FromToRotation(lampTarget - lampPosition, activeLampTarget - actualLamp);
            practicalFixture.SetPositionAndRotation(actualLamp, tilt);
        }
        Shader.SetGlobalVector(LampId, new Vector4(actualLamp.x, actualLamp.y, actualLamp.z, ambientIntensity));
        if (lightLevel > .2f)
        {
            float offset = activeLampTarget.x - lampTarget.x;
            minLampOffset = Mathf.Min(minLampOffset, offset);
            maxLampOffset = Mathf.Max(maxLampOffset, offset);
        }
        Shader.SetGlobalVector(TargetId, new Vector4(activeLampTarget.x, activeLampTarget.y, activeLampTarget.z,
            Mathf.Cos(activeLampAngle * Mathf.Deg2Rad * .5f)));
        Shader.SetGlobalVector(BeamId, new Vector4(lampEdgeSoftness, diffuseFill, beamFeather, 0f));
        // Two baked proxy planes integrate separate world-space depth intervals.
        // The front layer is disabled before the camera passes it during the CRT zoom.
        Shader.SetGlobalVector(AtmosphereId, new Vector4(hazeDensity * smokeOpacity,
            dustIntensity * smokeOpacity, dustSpeed, shaftTurbulence));
        Shader.SetGlobalVector(VolumeId, new Vector4(hazeNearDepth, hazeFrontDepth, beamDepth, smokeInBeam * smokeOpacity));
        Shader.SetGlobalVector(AirId, new Vector4(airCurrent.x, airCurrent.y, beamIrregularity, dustSize));
        Shader.SetGlobalVector(RoomSmokeId, new Vector4(nearRoomDepth, roomSmokeDensity * smokeOpacity,
            upperSmokeAccumulation, smokeOpacity));
        Vector3 source = smokeSource != null ? smokeSource.position : Vector3.zero;
        Shader.SetGlobalVector(SourceId, new Vector4(source.x, source.y, source.z, smokeSource != null ? smokeSourceStrength * smokeOpacity : 0f));
        Shader.SetGlobalVector(PlumeId, new Vector4(smokeRiseSpeed, smokeCurl, smokeSpread, smokeDensity));
        if (cigarPlume != null)
        {
            // Fixed authored proxy, aligned to the actual ember; no runtime mesh generation.
            cigarPlume.position = source + new Vector3(.35f, 1.31f, -.18f);
            bool visible = smokeOpacity > .001f && smokeSource != null;
            if (cigarPlume.gameObject.activeSelf != visible) cigarPlume.gameObject.SetActive(visible);
        }
        Shader.SetGlobalVector(AtmospherePolishId, new Vector4(dustPopulation, dustScreenClear,
            atmosphereEdgeFeather, foregroundMist * smokeOpacity));
        Shader.SetGlobalVector(ScreenRegionId, new Vector4(screenCentre.position.x, screenCentre.position.y,
            screenWidth * .5f, screenHeight * .5f));
        UpdateHazeProxy(lightShaft, beamDepth);
        UpdateHazeProxy(foregroundHaze, hazeFrontDepth);
        UpdateHazeProxy(nearRoomHaze, hazeNearDepth, true);
    }

    private void UpdateHazeProxy(Transform proxy, float depth, bool nearRoom = false)
    {
        if (proxy == null) return;
        proxy.position = new Vector3(0f, 4.25f, depth);
        proxy.rotation = Quaternion.identity;
        proxy.localScale = nearRoom ? new Vector3(nearRoomWidth, nearRoomHeight, 1f) : new Vector3(beamWidth, beamLength, 1f);
        bool visible = smokeOpacity > .001f && view.transform.position.z < depth - .10f;
        if (proxy.gameObject.activeSelf != visible) proxy.gameObject.SetActive(visible);
    }

    private void UpdateCinematicOverlay()
    {
        if (cinematicOverlay == null) return;
        // A baked camera-attached quad covers the viewport, not the HUD.
        const float depth = .12f;
        float halfHeight = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f) * depth;
        cinematicOverlay.localPosition = new Vector3(0f, 0f, depth);
        cinematicOverlay.localRotation = Quaternion.identity;
        cinematicOverlay.localScale = new Vector3(2f * halfHeight * view.aspect * 1.01f, 2f * halfHeight * 1.01f, 1f);
        Shader.SetGlobalVector(CinemaId, new Vector4(vignetteStrength, filmGrain,
            lightLevel * smokeOpacity, qaClock));
        Shader.SetGlobalFloat(HandoffId, handoffCover);
        Shader.SetGlobalColor(SignalColorId, ScratchOptionsMenu.StartupSignalColor);
        Shader.SetGlobalFloat(ChannelBandId, channelBand);
        bool visible = handoffCover > .001f || channelBand > .001f ||
            (lightLevel > .001f && smokeOpacity > .001f);
        if (cinematicOverlay.gameObject.activeSelf != visible) cinematicOverlay.gameObject.SetActive(visible);
    }

    private void ApplyStandingBreath(float delta)
    {
        standingClock += delta;
        float blend = Smooth(standingClock / Mathf.Max(.05f, breathingBlendSeconds));
        float angle = standingClock * breathingFrequency * 2f * Mathf.PI;
        float rise = Mathf.Sin(angle);
        float sway = Mathf.Sin(angle * .51f + .5f);
        Vector3 offset = new Vector3(breathingOffset.x * sway, breathingOffset.y * rise, 0f) * blend;
        Quaternion rotation = standingRotation * Quaternion.Euler(
            breathingRotation.x * rise * blend, breathingRotation.y * sway * blend,
            breathingRotation.z * sway * blend);
        view.transform.SetPositionAndRotation(standingPosition + offset, rotation);
        maxBreathingOffset = Mathf.Max(maxBreathingOffset, offset.magnitude);
    }

    private static float Smooth(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }

    private static void SetAlpha(TMP_Text[] labels, float alpha)
    {
        foreach (var label in labels) label.alpha = alpha;
    }

    private void ApplyBrandOpacity(float alpha)
    {
        Shader.SetGlobalFloat(BrandOpacityId, alpha);
        foreach (var label in titleLabels)
            if (label != prompt) label.alpha = alpha;
        if (crtBrand != null)
        {
            var color = crtBrand.color;
            color.a = alpha;
            crtBrand.color = color;
        }
    }



    private void ProjectText()
    {
        // Baked overlay canvases: project their existing authored rects onto the physical glass.
        if (screenCanvas == null || controlsCanvas == null) return;
        var center = view.WorldToScreenPoint(screenCentre.position);
        var left = view.WorldToScreenPoint(screenCentre.position - Vector3.right * screenWidth * .5f);
        var right = view.WorldToScreenPoint(screenCentre.position + Vector3.right * screenWidth * .5f);
        float scale = Mathf.Max(.001f, Vector2.Distance(left, right) / 800f);
        var screenSize = ((RectTransform)screenCanvas.transform).rect.size;
        Vector2 pos = new Vector2(center.x - screenSize.x * .5f, center.y - screenSize.y * .5f);
        menuRect.anchoredPosition = pos;
        menuRect.localScale = Vector3.one * scale;
        // The title is part of the picture on the tube. It cannot animate separately
        // into a menu graphic. Only the camera moves until the CRT fills the screen.
        titleRect.anchoredPosition = pos;
        titleRect.localScale = Vector3.one * scale;
        if (physicalControls.activeSelf)
        {
            var p = view.WorldToScreenPoint(powerCentre);
            var size = ((RectTransform)controlsCanvas.transform).rect.size;
            foreach (var label in controlsCanvas.GetComponentsInChildren<TMP_Text>(true))
            {
                var rt = label.rectTransform;
                bool hint = label == powerHint;
                rt.anchoredPosition = new Vector2(p.x-size.x*.5f, p.y-size.y*.5f-(hint?32f:0f));
                rt.localScale = Vector3.one * Mathf.Clamp(scale * .7f, .35f, 1.2f);
            }
        }
    }

    private void StartApproach()
    {
        float half = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
        float distance = Mathf.Max(1.48f / half, 2.03f / (half * view.aspect)) * framingPadding;
        Begin(Phase.Approach, tvCentre.position + Vector3.back * distance, Quaternion.identity);
    }

    private void Begin(Phase phase, Vector3 destination, Quaternion rotation)
    {
        Current = phase;
        elapsed = 0f;
        from = view.transform.position;
        to = destination;
        rotationFrom = view.transform.rotation;
        rotationTo = rotation;
    }

    private void Enter(Phase phase)
    {
        Current = phase;
        elapsed = 0f;
    }

    private bool Move(float duration, AnimationCurve curve)
    {
        bool walking = Current == Phase.Approach;
        float movingTime = walking ? Mathf.Max(0f, elapsed - approachStartDelay) : elapsed;
        float t = Mathf.Clamp01(movingTime / Mathf.Max(.01f, duration));
        if (walking && elapsed <= approachStartDelay)
        {
            delayDisplacement = Mathf.Max(delayDisplacement, Vector3.Distance(from, view.transform.position));
            view.transform.SetPositionAndRotation(from, rotationFrom);
            return false;
        }
        // A single authored world-distance curve avoids double easing and reciprocal-depth speed spikes.
        float ease = t >= 1f ? 1f : curve == null ? Smooth(t) : Mathf.Clamp01(curve.Evaluate(t));
        if (Current == Phase.Approach)
        {
            // Gentle unevenness in pace, with zero endpoint displacement.
            float rhythm = Mathf.Sin(2f * Mathf.PI * t) * Mathf.Sin(Mathf.PI * t) * Smooth(t / .35f) * (1f - Smooth(t));
            ease = Mathf.Clamp01(ease + rhythm * stepHesitation * .035f);
        }
        float distanceProgress = ease;
        if (Current == Phase.Approach)
        {
            // Measure projected growth for QA only; it no longer drives camera position.
            float startDepth = Mathf.Max(.01f, tvCentre.position.z - from.z);
            float endDepth = Mathf.Max(.01f, tvCentre.position.z - to.z);
            if (startDepth > endDepth + .01f)
            {
                maxBacktrack = Mathf.Max(maxBacktrack, lastWorldProgress - distanceProgress);
                lastWorldProgress = distanceProgress;
                if (earlyApproachProgress < 0f && t >= .20f) earlyApproachProgress = distanceProgress;
                if (apparentMidProgress < 0f && t >= .5f)
                {
                    float actualDepth = Mathf.Lerp(startDepth, endDepth, distanceProgress);
                    apparentMidProgress = (1f / actualDepth - 1f / startDepth) / (1f / endDepth - 1f / startDepth);
                }
            }
        }
        Vector3 position = Vector3.Lerp(from, to, distanceProgress);
        Quaternion rotation = Quaternion.Slerp(rotationFrom, rotationTo, ease);
        if (Current == Phase.Approach && t < 1f)
        {
            // Arc is independent of the footstep motion. All offsets vanish at both ends.
            float envelope = Mathf.Pow(Mathf.Sin(Mathf.PI * t), 2f);
            float stepEnvelope = Smooth(t / Mathf.Max(.05f, walkingRampIn)) * Smooth((1f - t) / .22f);
            float rampTime = Mathf.Max(.05f, duration * walkingRampIn);
            float stepTime = movingTime < rampTime ? .5f * movingTime * movingTime / rampTime : movingTime - .5f * rampTime;
            float phase = stepTime * walkingFrequency * Mathf.PI * 2f;
            float irregular = Mathf.Sin(phase * .37f + .8f) * walkingIrregularity;
            float sway = Mathf.Sin(phase * .5f + irregular);
            float bob = Mathf.Sin(phase + irregular);
            float landing = Mathf.Sin(phase * 2f + irregular + .7f) * weightTransfer * .22f;
            bob = (bob + landing) / (1f + weightTransfer * .22f);
            lastApproachBase = position;
            position += new Vector3(walkingArc.x * envelope + walkingSway.x * sway * stepEnvelope,
                walkingArc.y * envelope + walkingSway.y * bob * stepEnvelope, 0f);
            maxApproachDeviation = Mathf.Max(maxApproachDeviation, Vector3.Distance(lastApproachBase, position));
            // Head orientation is not mechanically locked to the TV: the gaze drifts
            // slowly on top of the smaller, independent footstep oscillation.
            float gazeX = Mathf.Sin(movingTime * .82f + .3f) * headDrift * stepEnvelope;
            float gazeY = Mathf.Sin(movingTime * .57f + 1.4f) * headDrift * .45f * stepEnvelope;
            rotation = Quaternion.LookRotation(tvCentre.position - position, Vector3.up) *
                Quaternion.Euler(walkingRotation.x * bob * stepEnvelope + gazeY,
                    walkingRotation.y * sway * stepEnvelope + gazeX, walkingRotation.z * sway * stepEnvelope);
        }
        view.transform.SetPositionAndRotation(position, rotation);
        return t >= 1f;
    }

    private bool HitPower(Vector3 pointer)
    {
        return powerButton.Raycast(view.ScreenPointToRay(pointer), out _, 30f);
    }

    private bool TryPower(Vector3 pointer)
    {
        if (Current != Phase.Power || !HitPower(pointer)) return false;
        Cursor.visible = false;
        powerHint.gameObject.SetActive(false);
        introAudio.PressSwitch();
        if (powerHardware != null) Enter(Phase.SwitchPress);
        else StartBoot();
        if (!qa)
        {
            int scene = SceneUtility.GetBuildIndexByScenePath(GameScenePath);
            if (scene >= 0)
            {
                preloadedMenu = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
                if (preloadedMenu != null) preloadedMenu.allowSceneActivation = false;
            }
        }
        return true;
    }

    private void StartBoot()
    {
        powerGlow.sharedMaterial = glowOn;
        screen.sharedMaterial = screenOn;
        crtLevel = 0f;
        bootFlash = 0f;
        bootLine.SetActive(true);
        Enter(Phase.Boot);
        tubeSettled = false;
        introAudio.PowerOn();
    }

    private bool TryAdvanceTitle()
    {
        if (!TitleReady) return false;
        zoomBrandStart = titleAlpha;
        zoomPromptStart = prompt.alpha;
        Cursor.visible = false;
        float half = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
        // Cover the viewport, rather than letterbox a 4:3 physical screen.
        float distance = Mathf.Min(screenHeight * .5f / half,
            screenWidth * .5f / (half * view.aspect)) * .90f;

        Begin(Phase.Zoom, screenCentre.position + Vector3.back * distance, Quaternion.identity);
        menuGroup.SetActive(false);
        SetAlpha(menuLabels, 0f);
        return true;
    }

    private static bool TitleInputPressed()
    {
        if (Input.touchCount > 0) return Input.GetTouch(0).phase == TouchPhase.Began;
        return Input.anyKeyDown || Input.GetMouseButtonDown(0) ||
            Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
    }

    private const float StandbyPeriod = 1.65f;
    private static float StandbyPulse(float time)
    {
        float pulse = .5f - .5f*Mathf.Cos((time+.20f) * (2f*Mathf.PI/StandbyPeriod));
        return Mathf.Lerp(.28f,.86f,pulse);
    }

    private void Update()
    {
        if (qa && !qaReady) return; // Stay black until capture is prepared.
        float delta = Time.unscaledDeltaTime;
#if UNITY_EDITOR
        // Advance exactly one simulation tick per recorded frame, independent of encoder speed.
        if (qa && qaRecordingStarted) delta = 1f / QaVideoFps;
#endif
        qaClock += delta;
        elapsed += delta;
        smokeClock += delta * smokeSpeed;
        if (Current == Phase.Black || Current == Phase.LightOn || Current == Phase.RevealHold ||
            Current == Phase.Approach || Current == Phase.Power)
            powerLevel = StandbyPulse(qaClock);

        if (Current == Phase.Power || Current == Phase.SwitchPress || Current == Phase.Boot || Current == Phase.Title)
            ApplyStandingBreath(delta);

        switch (Current)
        {
            case Phase.Black:
                if (elapsed >= blackSeconds) Enter(Phase.LightOn);
                break;
            case Phase.LightOn:
                lampSwingClock = Mathf.Min(elapsed, lampSwingSeconds);
                lightSweep = Mathf.Clamp01(elapsed / Mathf.Max(.1f, lightFadeSeconds));
                float fade = Mathf.Clamp01(elapsed / Mathf.Max(.05f, lampIgnitionSeconds));
                SetLight(fade >= 1f ? 1f : lightCurve == null ? Smooth(fade) : lightCurve.Evaluate(fade));
                if (elapsed >= Mathf.Max(lightFadeSeconds, Mathf.Max(lampIgnitionSeconds, lampSwingSeconds))) Enter(Phase.RevealHold);
                break;
            case Phase.RevealHold:
                if (elapsed >= revealHoldSeconds) StartApproach();
                break;
            case Phase.Approach:
                introAudio.ApplyFootfalls((elapsed - approachStartDelay) / Mathf.Max(.01f, approachSeconds), ref nextFootfall);
                if (Move(approachSeconds, approachCurve))
                {
                    standingPosition = view.transform.position;
                    standingRotation = view.transform.rotation;
                    standingClock = 0f;
                    Enter(Phase.Power);
                    Cursor.visible = true;
                    physicalControls.SetActive(powerHardware == null);
                    powerHint.gameObject.SetActive(powerHardware == null);
                    powerHint.alpha = 0f;
                }
                break;
            case Phase.Power:
                float lensRise = Smooth(elapsed / Mathf.Max(.05f, powerFadeSeconds));
                powerHint.alpha = lensRise;
                if (!qa)
                {
                    if (Input.touchCount > 0)
                    {
                        Touch touch = Input.GetTouch(0);
                        if (touch.phase == TouchPhase.Began) TryPower(touch.position);
                    }
                    else if (Input.GetMouseButtonDown(0)) TryPower(Input.mousePosition);
                    else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0))
                        TryPower(view.WorldToScreenPoint(powerCentre));
                }
                break;
            case Phase.SwitchPress:
                float stroke = Smooth(elapsed / SwitchPressSeconds);
                powerButton.transform.localPosition = powerRestPosition + Vector3.forward * (SwitchTravel * stroke);
                if (elapsed >= SwitchPressSeconds) StartBoot();
                break;
            case Phase.Boot:
                float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, bootSeconds));
                if (!tubeSettled && t >= .32f)
                {
                    tubeSettled = true;
                    introAudio.SettleTube();
                }
                float warm = Mathf.Clamp01((t - crtWarmup) / Mathf.Max(.01f, 1f - crtWarmup));
                crtLevel = Smooth(warm);
                powerLevel = 1f;
                bootFlash = Mathf.Sin(t * Mathf.PI) * crtFlashIntensity;
                // The shader expands the illuminated line on the curved glass itself.
                bootLine.transform.localScale = new Vector3(Mathf.Lerp(.06f, 1f, Smooth(t * 3f)), 1f, 1f);
                if (t >= 1f)
                {
                    bootLine.SetActive(false);
                    scanlines.SetActive(true);
                    titleGroup.SetActive(true);
                    Enter(Phase.Title);
                }
                break;
            case Phase.Title:
                float titleFade = Smooth(elapsed / Mathf.Max(.05f, titleFadeSeconds));
                // Small, uneven dips in the phosphor output, never a full-screen flash.
                float dip = Mathf.Pow(.5f+.5f*Mathf.Sin(elapsed*8.6f+Mathf.Sin(elapsed*1.7f)),5f);
                float ripple = .5f+.5f*Mathf.Sin(elapsed*15.3f+.8f);
                titleAlpha = titleFade * (1f - .24f*dip - .045f*ripple);
                ApplyBrandOpacity(titleAlpha);
                if (titleOrnament != null) titleOrnament.alpha = titleAlpha;
                if (TitleReady)
                {
                    if (!prompt.gameObject.activeSelf) prompt.gameObject.SetActive(true);
                    prompt.alpha = .92f * Smooth((elapsed-Mathf.Max(.12f,titleFadeSeconds*.8f))/.18f);
                    if (!qa && TitleInputPressed()) TryAdvanceTitle();
                }
                break;
            case Phase.Zoom:
                float z = Mathf.Clamp01(elapsed / Mathf.Max(.1f, zoomSeconds));
                phosphorMatch = Smooth((z - .48f) / .52f);
                smokeOpacity = 1f - Smooth(Mathf.Clamp01(z / .78f));
                if (!introChannelPlayed && z >= .67f)
                {
                    introChannelPlayed = true;
                    introAudio.ChangeIntroChannel();
                }
                if (!qa)
                {
                    handoffCover = Smooth((z-.64f)/.36f);
                    channelBand = Mathf.Clamp01((z-.67f)/.29f);
                }
                // Keep the title locked to the glass until it dissolves into phosphor.
                prompt.alpha = zoomPromptStart * (1f-Smooth(z/.28f));
                titleAlpha = zoomBrandStart * (1f-Smooth((z-.53f)/.43f));
                ApplyBrandOpacity(titleAlpha);
                if (titleOrnament != null) titleOrnament.alpha = 1f-Smooth(z/.5f);
                foreach (var label in controlsCanvas.GetComponentsInChildren<TMP_Text>(true))
                    label.alpha = 1f-Smooth(z/.46f);
                if (Move(zoomSeconds, zoomCurve))
                {
                    prompt.gameObject.SetActive(false);
                    titleGroup.SetActive(false);
                    menuGroup.SetActive(qa);
                    physicalControls.SetActive(false);
                    Cursor.visible = qa;
                    introAudio.EnsureTableMusic();
                    Enter(qa ? Phase.Menu : Phase.Handoff);
                }
                break;
            case Phase.Handoff:
                // Keep the same green as the menu's first frame while activation finishes.
                handoffCover = 1f;
                channelBand = 0f;
                if (!handoffStarted && (preloadedMenu == null || preloadedMenu.progress >= .9f))
                {
                    handoffStarted = true;
                    StartCoroutine(LoadGameMenu());
                }
                break;
            case Phase.Menu:
                menuAlpha = Smooth(elapsed / Mathf.Max(.05f, menuFadeSeconds));
                SetAlpha(menuLabels, menuAlpha);
                break;
        }
        SetLight(lightLevel);
        Shader.SetGlobalVector(FxId, new Vector4(smokeClock, crtLevel, bootFlash, powerLevel));
        Shader.SetGlobalFloat(PhosphorMatchId, phosphorMatch);
        Shader.SetGlobalVector(CrtId, new Vector4(crtFlicker, crtWarmup, qaClock, 0f));
        UpdateCinematicOverlay();
        ProjectText();
    }

    private IEnumerator LoadGameMenu()
    {
        // Present the final phosphor frame before activating the authored menu.
        yield return null;
        int gameScene = SceneUtility.GetBuildIndexByScenePath(GameScenePath);
        if (gameScene < 0)
        {
            Debug.LogError("Scratchaholic intro: gameplay scene is missing from this build profile.");
            handoffCover = channelBand = 0f;
            titleGroup.SetActive(false);
            menuGroup.SetActive(true);
            Cursor.visible = true;
            Enter(Phase.Menu);
            yield break;
        }
        // As the zoom clears the bezel, the authored main menu takes over.
        ScratchOptionsMenu.RequestStartupTitle();
        if (preloadedMenu != null)
            preloadedMenu.allowSceneActivation = true;
        else
            SceneManager.LoadSceneAsync(gameScene, LoadSceneMode.Single);
    }

    private IEnumerator WaitQA(float seconds)
    {
        float end = qaClock + Mathf.Max(0f, seconds);
        while (qaClock < end) yield return null;
    }

#if UNITY_EDITOR
    private bool StartQaRecording(string folder)
    {
        try
        {
            qaRecorderSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            qaMovieSettings = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            qaMovieSettings.name = "Main Menu QA";
            qaMovieSettings.Enabled = true;
#pragma warning disable 0618 // Recorder 5.1 still exposes these compatibility setters.
            qaMovieSettings.OutputFormat = MovieRecorderSettings.VideoRecorderOutputFormat.MP4;
            qaMovieSettings.EncodingQuality = MovieRecorderSettings.VideoEncodingQuality.Medium;
#pragma warning restore 0618
            qaMovieSettings.CaptureAudio = false;
            qaMovieSettings.ImageInputSettings = new GameViewInputSettings
            {
                OutputWidth = 1920,
                OutputHeight = 1080
            };
            qaMovieSettings.OutputFile = Path.Combine(folder, "intro").Replace('\\', '/');
            qaRecorderSettings.AddRecorderSettings(qaMovieSettings);
            qaRecorderSettings.SetRecordModeToManual();
            qaRecorderSettings.FrameRate = QaVideoFps;
            qaRecorderSettings.CapFrameRate = true;
            qaRecorderSettings.ExitPlayMode = false;
            qaRecorder = new RecorderController(qaRecorderSettings);
            qaRecorder.PrepareRecording();
            qaRecordingStarted = qaRecorder.StartRecording();
            return qaRecordingStarted;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("Main Menu QA recording could not start: " + ex);
            StopQaRecording();
            return false;
        }
    }

    private void StopQaRecording()
    {
        try { if (qaRecorder != null) qaRecorder.StopRecording(); }
        catch (System.Exception ex) { Debug.LogWarning("Main Menu QA recording stop: " + ex); }
        finally
        {
            qaRecorder = null;
            qaRecordingStarted = false;
            if (qaMovieSettings != null) Destroy(qaMovieSettings);
            if (qaRecorderSettings != null) Destroy(qaRecorderSettings);
            qaMovieSettings = null;
            qaRecorderSettings = null;
        }
    }
#endif

    private IEnumerator WaitForPhase(Phase phase, float timeout)
    {
        float until = qaClock + timeout;
        while (Current != phase && qaClock < until) yield return null;
        Check("STATE_" + phase, Current == phase);
    }

    private void Check(string id, bool pass)
    {
        report.Add((pass ? "PASS " : "FAIL ") + id);
        Debug.Log("Main Menu prototype: " + report[report.Count - 1]);
    }

    private IEnumerator Shot(string folder, string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            if (name == "04_title" || name == "06_menu")
            {
                var pixels = image.GetPixels32();
                int gold = 0;
                // Gold lettering must be visible in the central area of the CRT, not merely active in the hierarchy.
                for (int y = image.height / 5; y < image.height * 4 / 5; y += 2)
                    for (int x = image.width / 4; x < image.width * 3 / 4; x += 2)
                    {
                        var px = pixels[y * image.width + x];
                        if (px.r > 150 && px.g > 95 && px.r > px.b + 55) gold++;
                    }
                Check(name == "04_title" ? "TITLE_GOLD_PIXELS" : "MENU_GOLD_PIXELS", gold > 35);
            }
            if (name == "03a_standby_cue")
            {
                var pixels = image.GetPixels32();
                int CountWarmNear(Vector3 world, int radius)
                {
                    Vector3 pixel = view.WorldToViewportPoint(world);
                    int cx = Mathf.RoundToInt(pixel.x * image.width);
                    int cy = Mathf.RoundToInt(pixel.y * image.height);
                    int count = 0;
                    for (int y = Mathf.Max(0,cy-radius); y < Mathf.Min(image.height,cy+radius+1); y++)
                    for (int x = Mathf.Max(0,cx-radius); x < Mathf.Min(image.width,cx+radius+1); x++)
                    {
                        Color32 c = pixels[y*image.width+x];
                        if (c.r > 112 && c.g < c.r*.72f && c.b < c.r*.35f) count++;
                    }
                    return count;
                }
                Check("VISIBLE_RED_STANDBY_JEWEL", CountWarmNear(powerGlow.bounds.center,14) > 10);
                Check("LIVE_EMBER_VISIBLE_IN_THE_DARK", CountWarmNear(cigarEmber.position,18) > 10);
            }
            if (name == "01_black")
            {
                var pixels = image.GetPixels32();
                Vector3 led = view.WorldToViewportPoint(powerGlow.bounds.center);
                Vector3 ember = view.WorldToViewportPoint(cigarEmber.position);
                int ledPixels = 0, emberPixels = 0, other = 0;
                for (int y=0; y<image.height; y++)
                for (int x=0; x<image.width; x++)
                {
                    Color32 c = pixels[y*image.width+x];
                    if (c.r <= 4 && c.g <= 4 && c.b <= 4) continue;
                    if (Mathf.Abs(x-led.x*image.width) < 14 && Mathf.Abs(y-led.y*image.height) < 14)
                        { if (c.r > 45 && c.r > c.g*1.25f) ledPixels++; }
                    else if (Mathf.Abs(x-ember.x*image.width) < 16 && Mathf.Abs(y-ember.y*image.height) < 16)
                        { if (c.r > 25 && c.r > c.g*1.25f) emberPixels++; }
                    else other++;
                }
                report.Add($"DARK OPENING red pixels LED / ember / stray: {ledPixels} / {emberPixels} / {other}");
                Check("OPENING_DARK_EXCEPT_FOR_LED_AND_EMBER", ledPixels > 1 && emberPixels > 1 && other == 0);
            }
        }
        finally { Destroy(image); }
    }

    private IEnumerator RunQA()
    {
        string folder = Path.Combine(Application.persistentDataPath, "MainMenuPrototypeQA",
            System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(folder);
        // Let the Game View render once before initializing Recorder, with the intro held black.
        yield return null;
#if UNITY_EDITOR
        bool recording = StartQaRecording(folder);
        Check("VIDEO_RECORDING_STARTED", recording);
#endif
        var meshFilters = GetComponentsInChildren<MeshFilter>(true);
        Check("BAKED_MESH_REFERENCES", meshFilters.Length > 0 && System.Array.TrueForAll(meshFilters, filter => filter.sharedMesh != null));
        Mesh glassMesh = screen.GetComponent<MeshFilter>().sharedMesh;
        Check("CURVED_CRT_GLASS", glassMesh != null && glassMesh.vertexCount > 100 && glassMesh.bounds.size.z > .02f);
        var cabinet = tvCentre.parent.Find("CRT cabinet/Front casing");
        var cabinetMesh = cabinet != null ? cabinet.GetComponent<MeshFilter>().sharedMesh : null;
        Check("ROUNDED_CABINET", cabinetMesh != null && cabinetMesh.vertexCount > 100);
        Vector3 initialPosition = view.transform.position;
        // Hold the first frame for capture even when blackSeconds is set to zero.
        Check("BAKED_ATMOSPHERE_LAYERS", lightShaft != null && foregroundHaze != null && lightShaft != foregroundHaze);
        Check("INITIAL_LIGHT_OFF", Current == Phase.Black && lightLevel == 0f);
        yield return Shot(folder, "01_black");
        qaReady = true;
        float initialLed = powerLevel;
        yield return WaitQA(.30f);
        Check("LED_ALREADY_PULSES_WITH_LAMP_OFF", lightLevel == 0f && powerLevel > initialLed+.20f);
        float until = qaClock + blackSeconds + Mathf.Max(lightFadeSeconds, Mathf.Max(lampIgnitionSeconds, lampSwingSeconds)) + 3f;
        while (lightLevel < .30f && qaClock < until) yield return null;
        Check("GRADUAL_LIGHT_SAMPLE", lampIgnitionSeconds < .2f || (lightLevel > 0f && lightLevel < 1f));
        yield return Shot(folder, "01a_light_early");
        while (lampSwingClock < lampSwingSeconds * .70f && Current == Phase.LightOn && qaClock < until) yield return null;
        yield return Shot(folder, "01b_light_unstable");
        Check("NO_SEARCHLIGHT", maxLampOffset - minLampOffset <= .15f);
        Check("WARM_CENTERED_KEY", Mathf.Abs(lampPosition.x - screenCentre.position.x) <= .06f && Vector3.Distance(lampTarget, screenCentre.position) <= .06f && lampAngle >= 45f && lampTint.r > lampTint.g && lampTint.g > lampTint.b);
        while (Current == Phase.Black || Current == Phase.LightOn)
        {
            if (qaClock >= until) break;
            yield return null;
        }
        Check("LIGHT_ON_BEFORE_APPROACH", lightLevel >= .99f &&
            Vector3.Distance(initialPosition, view.transform.position) < .05f);
        Check("LOW_KEY_LIGHT_CONFIGURED", ambientIntensity <= .03f && diffuseFill <= .10f && beamIntensity <= 1f);
        report.Add("LAMP offsets: " + minLampOffset.ToString("F3") + " / " + maxLampOffset.ToString("F3"));
        Check("LAMP_SETTLED_DIRECTION", Vector3.Distance(activeLampTarget, lampTarget) < .10f && Mathf.Abs(activeLampAngle - lampAngle) < 1f);
        Check("VISIBLE_FIXTURE_AT_LAMP_ORIGIN", practicalFixture != null &&
            Vector3.Distance(practicalFixture.position, lampPosition) < .02f &&
            practicalFixture.GetComponentsInChildren<MeshRenderer>().Length >= 3);
        yield return Shot(folder, "02_reveal");
        Check("SMOKE_FOREGROUND_PRESENT", nearRoomHaze != null && nearRoomHaze.gameObject.activeSelf && nearRoomDepth < hazeNearDepth && hazeNearDepth < hazeFrontDepth && roomSmokeDensity > .1f);
        Check("UPPER_HAZE_CONFIGURED", upperSmokeAccumulation > .1f && smokeInBeam > .1f);
        Check("SMOKE_SOURCE_PRESENT", smokeSource != null && cigarEmber != null && cigarPlume != null &&
            Vector3.Distance(smokeSource.position, cigarEmber.position) < .06f);
        Check("SMOKE_BEGINS_LOW_BESIDE_GLASS", smokeSource != null &&
            smokeSource.position.y < screenCentre.position.y - screenHeight * .5f &&
            smokeSource.position.x < screenCentre.position.x - screenWidth * .5f);
        if (smokeSource != null)
        {
            Transform tray = cigarEmber != null ? cigarEmber.parent : null;
            Transform body = tray != null ? tray.Find("Cigar body") : null;
            Vector3 tip = cigarEmber != null ? cigarEmber.localPosition : Vector3.zero;
            Check("CIGAR_TILTS_INTO_ASH_WELL", body != null && body.localPosition.y - tip.y > .035f &&
                new Vector2(tip.x,tip.z).magnitude < .05f && tip.y > .075f &&
                Vector3.Angle(body.localRotation*Vector3.forward,Vector3.right) > 8f);
            var ashTip = tray != null ? tray.Find("Ash tip")?.GetComponent<MeshFilter>() : null;
            bool coalAndAshOverWell = ashTip != null && cigarEmber != null;
            if (coalAndAshOverWell)
            {
                foreach (var filter in new[]{ashTip,cigarEmber.GetComponent<MeshFilter>()})
                    foreach (Vector3 v in filter.sharedMesh.vertices)
                    {
                        Vector3 local = tray.InverseTransformPoint(filter.transform.TransformPoint(v));
                        // Well floor radius .134; its elliptical depth is .86 of its width.
                        if (new Vector2(local.x,local.z/.86f).magnitude > .12f || local.y < .05f)
                            coalAndAshOverWell = false;
                    }
            }
            Check("ALL_ASH_AND_COAL_DIRECTLY_OVER_THE_WELL",coalAndAshOverWell);
            var room = tray != null ? tray.parent : null;
            var bowl = tray != null ? tray.Find("Ceramic ashtray")?.GetComponent<MeshFilter>() : null;
            var top = room != null ? room.Find("Tabletop")?.GetComponent<MeshRenderer>() : null;
            var cabinetFace = screenCentre.parent.Find("Front casing")?.GetComponent<MeshRenderer>();
            bool adjacent = false;
            if (bowl != null && top != null && cabinetFace != null)
            {
                // A rotated square bounding box exaggerates the footprint of a round bowl.
                var bowlBounds = new Bounds(bowl.transform.position,Vector3.zero);
                foreach (Vector3 vertex in bowl.sharedMesh.vertices)
                    bowlBounds.Encapsulate(bowl.transform.TransformPoint(vertex));
                adjacent = bowlBounds.max.x < cabinetFace.bounds.min.x - .10f &&
                    bowlBounds.min.x > top.bounds.min.x + .18f &&
                    bowlBounds.min.z > top.bounds.min.z + .15f &&
                    bowlBounds.center.z < cabinetFace.bounds.min.z-.06f &&
                    Mathf.Abs(bowlBounds.min.y - top.bounds.max.y) < .03f;
                report.Add($"ASH clearance from cabinet={cabinetFace.bounds.min.x-bowlBounds.max.x:F3}, " +
                    $"table left/front={bowlBounds.min.x-top.bounds.min.x:F3}/{bowlBounds.min.z-top.bounds.min.z:F3}, " +
                    $"base offset={bowlBounds.min.y-top.bounds.max.y:F3}");
            }
            Check("ASHTRAY_BESIDE_CABINET_AND_SUPPORTED",adjacent);
            Vector3 ember = smokeSource.position;
            Vector3 axis = (lampTarget - lampPosition).normalized;
            float cutoff = Mathf.Cos(lampAngle * Mathf.Deg2Rad * .5f);
            Vector3 mid = ember + new Vector3(airCurrent.x, smokeRiseSpeed, airCurrent.y) * 5.5f;
            float midCos=Vector3.Dot((mid-lampPosition).normalized,axis);
            float midGain=1f/(1f+.038f*(mid-lampPosition).sqrMagnitude);
            float emberGain=1f/(1f+.038f*(ember-lampPosition).sqrMagnitude);
            Check("LAMP_INTERSECTS_CIGAR_PLUME", midCos > cutoff &&
                midGain >= emberGain*1.24f && mid.z < screenCentre.position.z);
            Check("DRAFT_CARRIES_SMOKE_ACROSS_GLASS", mid.x > screenCentre.position.x-screenWidth*.5f &&
                mid.y > screenCentre.position.y-screenHeight*.5f && mid.z < screenCentre.position.z-.08f);
        }
        float smokeStart = smokeClock;
        yield return WaitQA(.5f);
        Check("SMOKE_ANIMATION_CLOCK", smokeSpeed <= 0f || smokeClock > smokeStart);
        yield return Shot(folder, "02b_smoke_motion");
        float walkDeadline = qaClock + revealHoldSeconds + approachStartDelay + approachSeconds + 3f;
        while (Current != Phase.Approach && qaClock < walkDeadline) yield return null;
        while (Current == Phase.Approach && elapsed < approachStartDelay + approachSeconds * .20f && qaClock < walkDeadline) yield return null;
        yield return Shot(folder, "02c_first_steps");
        while (Current == Phase.Approach && elapsed < approachStartDelay + approachSeconds * .33f && qaClock < walkDeadline) yield return null;
        yield return Shot(folder, "02c_walk_early");
        while (Current == Phase.Approach && elapsed < approachStartDelay + approachSeconds * .67f && qaClock < walkDeadline) yield return null;
        yield return Shot(folder, "02d_walk_late");
        yield return WaitForPhase(Phase.Power, revealHoldSeconds + approachStartDelay + approachSeconds + 3f);
        report.Add("First interaction at: " + qaClock.ToString("F2") + " s");
        Check("FIRST_INPUT_IN_7_TO_8_SECONDS", Current == Phase.Power && qaClock >= 7f && qaClock <= 8f);
        Check("APPROACH_DELAY_STILL", delayDisplacement < .01f);
        Check("APPROACH_START_IS_SLOW", earlyApproachProgress >= 0f && earlyApproachProgress <= .22f);
        Check("APPARENT_PROGRESS_HALF_OK", apparentMidProgress >= .40f && apparentMidProgress <= .55f);
        Check("APPROACH_MONOTONIC", maxBacktrack < .001f);
        report.Add("CAMERA world progress at 20%: " + earlyApproachProgress.ToString("F3"));
        Check("HUMAN_CAMERA_PATH", (walkingArc.sqrMagnitude + walkingSway.sqrMagnitude < .0001f) || maxApproachDeviation > .01f);
        Check("CAMERA_SETTLES", Quaternion.Angle(standingRotation, Quaternion.identity) < .05f &&
            Vector3.Distance(view.transform.position, standingPosition) < .04f);
        report.Add("CAMERA apparent growth at midpoint: " + apparentMidProgress.ToString("F3") + " (authored world curve)");
        Check("CAMERA_APPROACHED", Vector3.Distance(initialPosition, tvCentre.position) >
            Vector3.Distance(view.transform.position, tvCentre.position) + .1f);
        Check("OFF_SCREEN", screen.sharedMaterial == screenOff && !titleGroup.activeSelf);
        Check("CURSOR_VISIBLE", Cursor.visible);
        float nextPeak = Mathf.Repeat(StandbyPeriod*.5f-.20f-qaClock, StandbyPeriod);
        yield return WaitQA(nextPeak);
        float cuePeak = powerLevel;
        yield return Shot(folder, "03a_standby_cue");
        yield return WaitQA(StandbyPeriod*.5f);
        float cueLow = powerLevel;
        yield return Shot(folder, "03b_standby_dim");
        yield return WaitQA(StandbyPeriod*.5f);
        Check("STANDBY_LED_PULSES_WITHOUT_GOING_DARK", cuePeak > .78f && cueLow > .22f &&
            cueLow < .38f && powerLevel > .78f && screen.sharedMaterial == screenOff);
        report.Add($"STANDBY LED high / low / high: {cuePeak:F3} / {cueLow:F3} / {powerLevel:F3}");
        Check("CHIAROSCURO_CONFIGURED", ambientIntensity <= .03f && lightIntensity >= 1.1f && smokeHighlight > .5f && foregroundSideLight > .1f && smokeExtinction < .21f);
        float flickerStart=LampVariation(2.8f,5.15f), flickerMiddle=LampVariation(5.15f,7.5f),
            flickerStandby=LampVariation(7.5f,11.0f);
        Check("LAMP_CONTINUOUS_FLICKER", minLampModulation >= .83f && maxLampModulation <= 1f &&
            Mathf.Min(flickerStart,Mathf.Min(flickerMiddle,flickerStandby)) >= .09f &&
            maxLampModulation-minLampModulation <= .17f);
        report.Add($"LAMP variation reveal/walk/standby: {flickerStart:F3} / {flickerMiddle:F3} / {flickerStandby:F3}");
        report.Add("LAMP modulation min/max: " + minLampModulation.ToString("F3") + " / " + maxLampModulation.ToString("F3"));
        Check("STANDING_BREATH", breathingFrequency <= .001f || breathingOffset.sqrMagnitude < .000001f || maxBreathingOffset > .001f);
        yield return Shot(folder, "03_power");
        Check("PHYSICAL_POWER_SWITCH_WITHOUT_OVERLAY", powerHardware != null &&
            powerHardware.GetComponentsInChildren<MeshRenderer>().Length == 4 && !physicalControls.activeSelf);
        Check("OUTSIDE_CLICK_IGNORED", !TryPower(new Vector3(-1000, -1000)));
        Vector3 point = view.WorldToScreenPoint(powerButton.bounds.center);
        float restDepth = powerButton.transform.localPosition.z;
        var keyFace = powerButton.GetComponent<MeshRenderer>();
        var socketLip = powerHardware.Find("Chamfered switch seat").GetComponent<MeshRenderer>();
        Check("SWITCH_PROTRUDES_AT_REST", keyFace.bounds.min.z < socketLip.bounds.min.z - .025f);
        Check("SWITCH_HIT_ALONE_DOES_NOT_PRESS", HitPower(point) &&
            Current == Phase.Power && screen.sharedMaterial == screenOff &&
            Mathf.Abs(powerButton.transform.localPosition.z-restDepth) < .001f);
        Check("POWER_HIT", point.z > 0 && TryPower(point));
        yield return WaitQA(SwitchPressSeconds*.49f);
        float travelled = powerButton.transform.localPosition.z-restDepth;
        Check("SWITCH_MOVES_BEFORE_THE_CRT_LIGHTS", Current == Phase.SwitchPress &&
            travelled > .012f && travelled < SwitchTravel-.004f && screen.sharedMaterial == screenOff);
        yield return Shot(folder,"03c_switch_travel");
        yield return WaitForPhase(Phase.Boot,.5f);
        Check("SWITCH_SEATS_ON_PRESS", powerButton.transform.localPosition.z > restDepth + .043f &&
            keyFace.bounds.min.z > socketLip.bounds.min.z + .005f);
        yield return WaitQA(bootSeconds * .22f);
        yield return Shot(folder, "03a_crt_line");
        yield return WaitQA(bootSeconds * .28f);
        yield return Shot(folder, "03b_crt_boot");
        yield return WaitForPhase(Phase.Title, bootSeconds + 3f);
        Check("TITLE_VISIBLE", titleGroup.activeSelf && screen.sharedMaterial == screenOn);
        Check("LED_STOPS_PULSING_WHEN_CRT_IS_ON", Mathf.Approximately(powerLevel,1f) && Mathf.Approximately(crtLevel,1f));
        Check("BOOT_INPUT_DOES_NOT_TRIGGER_ZOOM", !TitleReady && !TryAdvanceTitle());
        yield return WaitQA(titleFadeSeconds + .28f);
        yield return Shot(folder, "04_title");
        Check("PRESS_ANY_KEY_VISIBLE", TitleReady && prompt.isActiveAndEnabled &&
            prompt.text == StartPrompt && prompt.alpha > .8f && prompt.textInfo.characterCount == StartPrompt.Length);
        float holdEnd = qaClock + 1.35f;
        float dimmest = titleAlpha, brightest = titleAlpha;
        while (qaClock < holdEnd && Current == Phase.Title)
        {
            yield return null;
            dimmest = Mathf.Min(dimmest,titleAlpha);
            brightest = Mathf.Max(brightest,titleAlpha);
        }
        Check("TITLE_WAITS_FOR_NEW_INPUT", Current == Phase.Title);
        Check("LOGO_PHOSPHOR_FLICKERS_WITHOUT_BLANKING", dimmest > .68f && brightest-dimmest > .14f);
        Check("FRESH_INPUT_STARTS_ZOOM", TryAdvanceTitle() && Current == Phase.Zoom);
        yield return WaitForPhase(Phase.Zoom, .6f);
        yield return WaitQA(zoomSeconds * .45f);
        yield return Shot(folder, "05_zoom");
        Check("LOGO_RENDERED_BY_CRT_NOT_UI", crtBrand != null && !crtBrand.enabled &&
            crtBrand.sprite != null && screenOn.GetTexture(BrandTextureId) is Texture2D bakedBrand && bakedBrand.width > 128);
        yield return WaitForPhase(Phase.Menu, zoomSeconds + 3f);
        Check("MENU_VISIBLE", menuGroup.activeSelf && !titleGroup.activeSelf);
        Check("ATMOSPHERE_CLEARS_CRT", smokeOpacity <= .001f && (foregroundHaze == null || !foregroundHaze.gameObject.activeSelf) && (cigarPlume == null || !cigarPlume.gameObject.activeSelf) && (nearRoomHaze == null || !nearRoomHaze.gameObject.activeSelf));
        Check("CINEMATIC_OVERLAY_CLEARS", cinematicOverlay != null && !cinematicOverlay.gameObject.activeSelf);
        Vector3 bottomLeft = view.WorldToViewportPoint(screenCentre.position +
            new Vector3(-screenWidth * .5f, -screenHeight * .5f, 0));
        Vector3 topRight = view.WorldToViewportPoint(screenCentre.position +
            new Vector3(screenWidth * .5f, screenHeight * .5f, 0));
        Check("SCREEN_FILLS_VIEWPORT", bottomLeft.z > 0 && bottomLeft.x <= 0 &&
            bottomLeft.y <= 0 && topRight.x >= 1 && topRight.y >= 1);
        yield return WaitQA(menuFadeSeconds + .15f);
        yield return Shot(folder, "06_menu");
        yield return WaitQA(2f);
#if UNITY_EDITOR
        StopQaRecording();
        // StopRecording finalizes the MP4 container before exiting Play Mode.
        string video = Path.Combine(folder, "intro.mp4");
        float videoDeadline = Time.realtimeSinceStartup + 5f;
        while ((!File.Exists(video) || new FileInfo(video).Length == 0) && Time.realtimeSinceStartup < videoDeadline)
            yield return null;
        bool videoExists = File.Exists(video) && new FileInfo(video).Length > 1024;
        Check("VIDEO_FILE_SAVED", videoExists);
        if (videoExists) report.Add("VIDEO: intro.mp4 (" + new FileInfo(video).Length + " bytes)");
#endif
        int fails = report.FindAll(s => s.StartsWith("FAIL")).Count;
        report.Add("TOTAL: " + report.FindAll(s => s.StartsWith("PASS")).Count + " PASS, " + fails + " FAIL");
        report.Add("Resolution: " + Screen.width + "x" + Screen.height);
        report.Add("Intro: black=" + blackSeconds + "; fade=" + lightFadeSeconds + "; hold=" + revealHoldSeconds + "; distance=" + approachDistance + "; approach=" + approachSeconds + "; intensity=" + lightIntensity + "; smoke=" + smokeDensity + "; stepsHz=" + walkingFrequency + "; ambient=" + ambientIntensity + "; beam=" + beamIntensity + "; haze=" + hazeDensity + "; dust=" + dustIntensity + "; breathingHz=" + breathingFrequency + "; vignette=" + vignetteStrength + "; grain=" + filmGrain + "; smokeInBeam=" + smokeInBeam + "; beamIrregularity=" + beamIrregularity + "; dustSize=" + dustSize + "; dustPopulation=" + dustPopulation + "; dustScreenClear=" + dustScreenClear + "; atmosphereEdgeFeather=" + atmosphereEdgeFeather + "; foregroundMist=" + foregroundMist + "; approachDelay=" + approachStartDelay + "; roomSmoke=" + roomSmokeDensity + "; upperSmoke=" + upperSmokeAccumulation + "; lampSwing=" + lampSwingSeconds + "; walkingRamp=" + walkingRampIn + "; sourceStrength=" + smokeSourceStrength + "; instability=" + lampInstability + "; shadowFloor=" + shadowFloor + "; smokeHighlight=" + smokeHighlight + "; foregroundSideLight=" + foregroundSideLight + "; smokeExtinction=" + smokeExtinction + "; keyEdgeHighlight=" + keyEdgeHighlight);
        File.WriteAllLines(Path.Combine(folder, "report.txt"), report);
        Debug.Log("Main Menu prototype QA: " + folder + " | " + report[report.Count - 3]);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
