using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

/// <summary>Isolated TV intro proof of concept. All scene geometry and UI are editor-baked.</summary>
public sealed class ScratchMainMenuPrototype : MonoBehaviour
{
    public enum Phase { Black, LightOn, RevealHold, Approach, Power, Boot, Title, Zoom, Menu }
    [Header("Baked references")]
    public Camera view;
    public Transform tvCentre, screenCentre;
    public Renderer screen, powerGlow;
    public Collider powerButton;
    public Material screenOff, screenOn, glowOff, glowOn;
    public GameObject titleGroup, menuGroup, bootLine, scanlines;
    public TMP_Text prompt, powerHint;
    public Transform[] smoke;
    [Header("01 - Opening and light")]
    [Min(0f)] public float blackSeconds = 1f;
    [Min(.05f)] public float lightFadeSeconds = 2.4f;
    [Min(0f)] public float revealHoldSeconds = 1.2f;
    [Range(0f, 3f)] public float lightIntensity = 1.35f;
    [Range(0f, .5f)] public float ambientIntensity = .055f;
    public Vector3 lampPosition = new Vector3(-2.3f, 5.9f, -2.5f);
    public Vector3 lampTarget = new Vector3(0f, 1.75f, -.32f);
    [Range(10f, 100f)] public float lampAngle = 53f;
    [Range(0f, 3f)] public float beamIntensity = 1.65f;
    public AnimationCurve lightCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Header("02 - Camera approach")]
    [Min(1f)] public float approachDistance = 36f;
    public Vector2 startOffset = new Vector2(-3.2f, 1.2f);
    [Range(15f, 80f)] public float cameraFov = 40f;
    [Min(.1f)] public float approachSeconds = 6.5f;
    [Range(1.02f, 2f)] public float framingPadding = 1.12f;
    public AnimationCurve approachCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Header("03 - Smoke")]
    [Range(0f, 3f)] public float smokeDensity = 1.15f;
    [Range(0f, 3f)] public float smokeSpeed = 1.6f;
    public Vector2 smokeDrift = new Vector2(1.05f, .48f);
    [Range(0f, 45f)] public float smokeRotation = 16f;
    [Header("04 - CRT and final zoom")]
    [Min(.1f)] public float bootSeconds = 1.4f;
    [Min(.1f)] public float zoomSeconds = 2.8f;
    public AnimationCurve zoomCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Min(.05f)] public float titleFadeSeconds = .85f;
    [Min(.05f)] public float menuFadeSeconds = .85f;
    [Min(.05f)] public float powerFadeSeconds = .65f;
    public float screenWidth = 2.94f, screenHeight = 2.16f;
    public Phase Current { get; private set; }

    private float elapsed;
    private Vector3 from, to;
    private Quaternion rotationFrom, rotationTo;
    private Vector3[] smokeHome;
    private bool qa;
    private float lightLevel;
    private GameObject physicalControls;
    private float smokeClock;
    private float smokeOpacity = 1f, crtLevel, bootFlash, powerLevel;
    private float titleAlpha, menuAlpha;
    private TMP_Text[] titleLabels, menuLabels;
    private Canvas screenCanvas, controlsCanvas;
    private RectTransform titleRect, menuRect;
    private Vector3 powerCentre;
    private static readonly int FxId = Shader.PropertyToID("_ScratchIntroFx");
    private static readonly int LightingId = Shader.PropertyToID("_ScratchIntroLighting");
    private static readonly int LampId = Shader.PropertyToID("_ScratchIntroLamp");
    private static readonly int TargetId = Shader.PropertyToID("_ScratchIntroTarget");
    private static readonly int ActiveId = Shader.PropertyToID("_ScratchIntroActive");
    private bool oldCursor;
    private readonly List<string> report = new List<string>();
    private const string QaKey = "Scratchaholic.MainMenuPrototype.QA";

    private void Awake()
    {
        oldCursor = Cursor.visible;
        Cursor.visible = false;
        smokeHome = new Vector3[smoke.Length];
        for (int i = 0; i < smoke.Length; i++) smokeHome[i] = smoke[i].localPosition;
        bool english = ScratchLocalization.English;
        prompt.text = english ? "PRESS ANY KEY TO START" : "PREMI UN TASTO PER INIZIARE";
        powerHint.text = english ? "SWITCH ON" : "ACCENDI";
        titleGroup.SetActive(false);
        menuGroup.SetActive(false);
        bootLine.SetActive(false);
        scanlines.SetActive(false);
        powerHint.gameObject.SetActive(false);
        screen.sharedMaterial = screenOff;
        powerGlow.sharedMaterial = glowOff;
        physicalControls = powerHint.transform.parent.gameObject;
        screenCanvas = titleGroup.GetComponentInParent<Canvas>(true);
        controlsCanvas = physicalControls.GetComponent<Canvas>();
        titleRect = (RectTransform)titleGroup.transform;
        menuRect = (RectTransform)menuGroup.transform;
        titleLabels = titleGroup.GetComponentsInChildren<TMP_Text>(true);
        menuLabels = menuGroup.GetComponentsInChildren<TMP_Text>(true);
        powerCentre = powerButton.bounds.center;
        SetAlpha(titleLabels, 0f);
        SetAlpha(menuLabels, 0f);
        physicalControls.SetActive(false);
        view.backgroundColor = Color.black;
        view.fieldOfView = cameraFov;
        view.transform.position = tvCentre.position + new Vector3(startOffset.x, startOffset.y, -approachDistance);
        view.transform.LookAt(tvCentre.position);
        Shader.SetGlobalFloat(ActiveId, 1f);
        SetLight(0f);
        Shader.SetGlobalVector(FxId, Vector4.zero);
        Enter(Phase.Black);
#if UNITY_EDITOR
        qa = UnityEditor.EditorPrefs.GetBool(QaKey, false);
        UnityEditor.EditorPrefs.DeleteKey(QaKey);
        if (qa) StartCoroutine(RunQA());
#endif
    }

    private void OnDestroy()
    {
        Cursor.visible = oldCursor;
        Shader.SetGlobalFloat(ActiveId, 0f);
        Shader.SetGlobalVector(FxId, Vector4.zero);
    }

    private void SetLight(float amount)
    {
        lightLevel = Mathf.Clamp01(amount);
        Shader.SetGlobalVector(LightingId, new Vector4(lightLevel, lightIntensity, smokeDensity * smokeOpacity, beamIntensity * smokeOpacity));
        Shader.SetGlobalVector(LampId, new Vector4(lampPosition.x, lampPosition.y, lampPosition.z, ambientIntensity));
        Shader.SetGlobalVector(TargetId, new Vector4(lampTarget.x, lampTarget.y, lampTarget.z, Mathf.Cos(lampAngle * Mathf.Deg2Rad * .5f)));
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
        foreach (var rect in new[]{titleRect, menuRect})
        {
            rect.anchoredPosition = pos;
            rect.localScale = Vector3.one * scale;
        }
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
        float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, duration));
        float ease = t >= 1f ? 1f : curve == null ? t * t * (3f - 2f * t) : Mathf.Clamp01(curve.Evaluate(t));
        view.transform.SetPositionAndRotation(Vector3.Lerp(from, to, ease),
            Quaternion.Slerp(rotationFrom, rotationTo, ease));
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
        powerGlow.sharedMaterial = glowOn;
        screen.sharedMaterial = screenOn;
        crtLevel = 0f;
        bootFlash = 0f;
        bootLine.SetActive(true);
        Enter(Phase.Boot);
        return true;
    }

    private void StartZoom()
    {
        if (Current != Phase.Title) return;
        Cursor.visible = false;
        float half = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
        // Cover the viewport, rather than letterbox a 4:3 physical screen.
        float distance = Mathf.Min(screenHeight * .5f / half,
            screenWidth * .5f / (half * view.aspect)) * .90f;
        Begin(Phase.Zoom, screenCentre.position + Vector3.back * distance, Quaternion.identity);
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        smokeClock += Time.unscaledDeltaTime * smokeSpeed;
        for (int i = 0; i < smoke.Length; i++)
        {
            float t = smokeClock * (.34f + i * .029f) + i * 1.7f;
            smoke[i].localPosition = smokeHome[i] + new Vector3((Mathf.Sin(t) + .28f * Mathf.Sin(t * 1.7f + i)) * smokeDrift.x,
                (Mathf.Sin(t * .81f + i) + .25f * Mathf.Cos(t * 1.8f)) * smokeDrift.y, Mathf.Sin(t * .43f) * .10f);
            smoke[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * .6f) * smokeRotation);
        }

        switch (Current)
        {
            case Phase.Black:
                if (elapsed >= blackSeconds) Enter(Phase.LightOn);
                break;
            case Phase.LightOn:
                float fade = Mathf.Clamp01(elapsed / Mathf.Max(.05f, lightFadeSeconds));
                SetLight(fade >= 1f ? 1f : lightCurve == null ? fade : lightCurve.Evaluate(fade));
                if (fade >= 1f) Enter(Phase.RevealHold);
                break;
            case Phase.RevealHold:
                if (elapsed >= revealHoldSeconds) StartApproach();
                break;
            case Phase.Approach:
                if (Move(approachSeconds, approachCurve))
                {
                    Enter(Phase.Power);
                    Cursor.visible = true;
                    physicalControls.SetActive(true);
                    powerHint.gameObject.SetActive(true);
                    powerHint.alpha = 0f;
                    powerGlow.sharedMaterial = glowOn;
                }
                break;
            case Phase.Power:
                bool hover = HitPower(Input.mousePosition);
                powerLevel = Smooth(elapsed / Mathf.Max(.05f, powerFadeSeconds)) * (hover ? 1f : .65f + .35f * Mathf.Sin(elapsed * 2f));
                powerHint.alpha = Smooth(elapsed / Mathf.Max(.05f, powerFadeSeconds));
                if (!qa && Input.GetMouseButtonDown(0)) TryPower(Input.mousePosition);
                break;
            case Phase.Boot:
                float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, bootSeconds));
                crtLevel = Smooth(t);
                powerLevel = 1f;
                bootFlash = Mathf.Sin(t * Mathf.PI) * .95f;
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
                titleAlpha = Smooth(elapsed / Mathf.Max(.05f, titleFadeSeconds));
                SetAlpha(titleLabels, titleAlpha);
                prompt.alpha = titleAlpha * (.8f + .2f * Mathf.Sin(elapsed * 2f));
                if (!qa && Input.anyKeyDown && titleAlpha > .95f) StartZoom();
                break;
            case Phase.Zoom:
                float z = Mathf.Clamp01(elapsed / Mathf.Max(.1f, zoomSeconds));
                smokeOpacity = 1f - Smooth(z);
                titleAlpha = 1f - Smooth(z);
                SetAlpha(titleLabels, titleAlpha);
                foreach (var label in controlsCanvas.GetComponentsInChildren<TMP_Text>(true))
                    label.alpha = titleAlpha;
                if (Move(zoomSeconds, zoomCurve))
                {
                    titleGroup.SetActive(false);
                    menuGroup.SetActive(true);
                    physicalControls.SetActive(false);
                    Cursor.visible = true;
                    Enter(Phase.Menu);
                }
                break;
            case Phase.Menu:
                menuAlpha = Smooth(elapsed / Mathf.Max(.05f, menuFadeSeconds));
                SetAlpha(menuLabels, menuAlpha);
                break;
        }
        SetLight(lightLevel);
        Shader.SetGlobalVector(FxId, new Vector4(smokeClock, crtLevel, bootFlash, powerLevel));
        ProjectText();
    }

    private IEnumerator WaitForPhase(Phase phase, float timeout)
    {
        float until = Time.realtimeSinceStartup + timeout;
        while (Current != phase && Time.realtimeSinceStartup < until) yield return null;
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
            if (name == "01_black")
            {
                var pixels = image.GetPixels32();
                int bright = 0;
                foreach (var px in pixels)
                    if (px.r > 4 || px.g > 4 || px.b > 4) bright++;
                Check("BLACK_FRAME_PIXELS", bright == 0);
            }
        }
        finally { Destroy(image); }
    }

    private IEnumerator RunQA()
    {
        string folder = Path.Combine(Application.persistentDataPath, "MainMenuPrototypeQA",
            System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(folder);
        var meshFilters = GetComponentsInChildren<MeshFilter>(true);
        Check("BAKED_MESH_REFERENCES", meshFilters.Length > 0 && System.Array.TrueForAll(meshFilters, filter => filter.sharedMesh != null));
        Mesh glassMesh = screen.GetComponent<MeshFilter>().sharedMesh;
        Check("CURVED_CRT_GLASS", glassMesh != null && glassMesh.vertexCount > 100 && glassMesh.bounds.size.z > .02f);
        var cabinet = tvCentre.parent.Find("CRT cabinet/Front casing");
        var cabinetMesh = cabinet != null ? cabinet.GetComponent<MeshFilter>().sharedMesh : null;
        Check("ROUNDED_CABINET", cabinetMesh != null && cabinetMesh.vertexCount > 100);
        Vector3 initialPosition = view.transform.position;
        // Hold the first frame for capture even when blackSeconds is set to zero.
        Check("INITIAL_LIGHT_OFF", Current == Phase.Black && lightLevel == 0f);
        yield return Shot(folder, "01_black");
        float until = Time.realtimeSinceStartup + blackSeconds + lightFadeSeconds + 3f;
        while (lightLevel < .45f && Time.realtimeSinceStartup < until) yield return null;
        Check("GRADUAL_LIGHT_SAMPLE", lightFadeSeconds < .2f || (lightLevel > 0f && lightLevel < 1f));
        yield return Shot(folder, "01b_light_mid");
        while (lightLevel < .99f && Time.realtimeSinceStartup < until) yield return null;
        Check("LIGHT_ON_BEFORE_APPROACH", lightLevel >= .99f &&
            Vector3.Distance(initialPosition, view.transform.position) < .05f);
        yield return Shot(folder, "02_reveal");
        Vector3 smokeStart = smoke[0].localPosition;
        yield return new WaitForSecondsRealtime(.5f);
        Check("SMOKE_MOVES", Vector3.Distance(smokeStart, smoke[0].localPosition) > .01f);
        yield return Shot(folder, "02b_smoke_motion");
        yield return WaitForPhase(Phase.Power, revealHoldSeconds + approachSeconds + 3f);
        Check("CAMERA_APPROACHED", Vector3.Distance(initialPosition, tvCentre.position) >
            Vector3.Distance(view.transform.position, tvCentre.position) + .1f);
        Check("OFF_SCREEN", screen.sharedMaterial == screenOff && !titleGroup.activeSelf);
        Check("CURSOR_VISIBLE", Cursor.visible);
        yield return Shot(folder, "03_power");
        Check("OUTSIDE_CLICK_IGNORED", !TryPower(new Vector3(-1000, -1000)));
        Vector3 point = view.WorldToScreenPoint(powerButton.bounds.center);
        Check("POWER_HIT", point.z > 0 && TryPower(point));
        yield return new WaitForSecondsRealtime(bootSeconds * .22f);
        yield return Shot(folder, "03a_crt_line");
        yield return new WaitForSecondsRealtime(bootSeconds * .28f);
        yield return Shot(folder, "03b_crt_boot");
        yield return WaitForPhase(Phase.Title, bootSeconds + 3f);
        Check("TITLE_VISIBLE", titleGroup.activeSelf && screen.sharedMaterial == screenOn);
        Check("PROMPT", !string.IsNullOrEmpty(prompt.text));
        yield return new WaitForSecondsRealtime(titleFadeSeconds + .15f);
        yield return Shot(folder, "04_title");
        StartZoom();
        yield return new WaitForSecondsRealtime(zoomSeconds * .45f);
        yield return Shot(folder, "05_zoom");
        yield return WaitForPhase(Phase.Menu, zoomSeconds + 3f);
        Check("MENU_VISIBLE", menuGroup.activeSelf && !titleGroup.activeSelf);
        Vector3 bottomLeft = view.WorldToViewportPoint(screenCentre.position +
            new Vector3(-screenWidth * .5f, -screenHeight * .5f, 0));
        Vector3 topRight = view.WorldToViewportPoint(screenCentre.position +
            new Vector3(screenWidth * .5f, screenHeight * .5f, 0));
        Check("SCREEN_FILLS_VIEWPORT", bottomLeft.z > 0 && bottomLeft.x <= 0 &&
            bottomLeft.y <= 0 && topRight.x >= 1 && topRight.y >= 1);
        yield return new WaitForSecondsRealtime(menuFadeSeconds + .15f);
        yield return Shot(folder, "06_menu");
        int fails = report.FindAll(s => s.StartsWith("FAIL")).Count;
        report.Add("TOTAL: " + (report.Count - fails) + " PASS, " + fails + " FAIL");
        report.Add("Resolution: " + Screen.width + "x" + Screen.height);
        report.Add("Intro: black=" + blackSeconds + "; fade=" + lightFadeSeconds + "; hold=" + revealHoldSeconds + "; distance=" + approachDistance + "; approach=" + approachSeconds + "; intensity=" + lightIntensity + "; smoke=" + smokeDensity);
        File.WriteAllLines(Path.Combine(folder, "report.txt"), report);
        Debug.Log("Main Menu prototype QA: " + folder + " | " + report[report.Count - 3]);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
