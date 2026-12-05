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
    [Min(0f)] public float blackSeconds = .65f;
    [Min(.05f)] public float lightFadeSeconds = .35f;
    [Min(0f)] public float revealHoldSeconds = .8f;
    [Range(0f, 3f)] public float lightIntensity = 1.35f;
    [Range(0f, .5f)] public float ambientIntensity = .055f;
    public Vector3 lampPosition = new Vector3(-2.3f, 5.9f, -2.5f);
    public Vector3 lampTarget = new Vector3(0f, 1.75f, -.32f);
    [Range(10f, 100f)] public float lampAngle = 53f;
    [Range(0f, 3f)] public float beamIntensity = 1.65f;
    public AnimationCurve lightCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Header("02 - Camera approach")]
    [Min(1f)] public float approachDistance = 17f;
    public Vector2 startOffset = new Vector2(-1.6f, .65f);
    [Range(15f, 80f)] public float cameraFov = 40f;
    [Min(.1f)] public float approachSeconds = 3.2f;
    [Range(1.02f, 2f)] public float framingPadding = 1.12f;
    public AnimationCurve approachCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Header("03 - Smoke")]
    [Range(0f, 3f)] public float smokeDensity = 1.45f;
    [Range(0f, 3f)] public float smokeSpeed = 1f;
    public Vector2 smokeDrift = new Vector2(.32f, .15f);
    [Range(0f, 45f)] public float smokeRotation = 11f;
    [Header("04 - CRT and final zoom")]
    [Min(.1f)] public float bootSeconds = .65f;
    [Min(.1f)] public float zoomSeconds = 1.15f;
    public AnimationCurve zoomCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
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
        physicalControls.SetActive(false);
        view.backgroundColor = Color.black;
        view.fieldOfView = cameraFov;
        view.transform.position = tvCentre.position + new Vector3(startOffset.x, startOffset.y, -approachDistance);
        view.transform.LookAt(tvCentre.position);
        Shader.SetGlobalFloat(ActiveId, 1f);
        SetLight(0f);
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
    }

    private void SetLight(float amount)
    {
        lightLevel = Mathf.Clamp01(amount);
        Shader.SetGlobalVector(LightingId, new Vector4(lightLevel, lightIntensity, smokeDensity, beamIntensity));
        Shader.SetGlobalVector(LampId, new Vector4(lampPosition.x, lampPosition.y, lampPosition.z, ambientIntensity));
        Shader.SetGlobalVector(TargetId, new Vector4(lampTarget.x, lampTarget.y, lampTarget.z, Mathf.Cos(lampAngle * Mathf.Deg2Rad * .5f)));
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
            screenWidth * .5f / (half * view.aspect)) * .96f;
        Begin(Phase.Zoom, screenCentre.position + Vector3.back * distance, Quaternion.identity);
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        smokeClock += Time.unscaledDeltaTime * smokeSpeed;
        SetLight(lightLevel); // Inspector changes to lighting remain live in Play Mode.
        for (int i = 0; i < smoke.Length; i++)
        {
            float t = smokeClock * (.12f + i * .013f) + i * 1.7f;
            smoke[i].localPosition = smokeHome[i] + new Vector3(Mathf.Sin(t) * smokeDrift.x,
                Mathf.Cos(t * .81f) * smokeDrift.y, 0f);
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
                }
                break;
            case Phase.Power:
                bool hover = HitPower(Input.mousePosition);
                powerGlow.sharedMaterial = hover || Mathf.Sin(elapsed * 5f) > .25f ? glowOn : glowOff;
                if (!qa && Input.GetMouseButtonDown(0)) TryPower(Input.mousePosition);
                break;
            case Phase.Boot:
                float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, bootSeconds));
                bootLine.transform.localScale = new Vector3(Mathf.Lerp(.04f, 1f, t),
                    Mathf.Lerp(.025f, 1f, Mathf.Clamp01((t - .2f) / .8f)), 1f);
                if (t >= 1f)
                {
                    bootLine.SetActive(false);
                    scanlines.SetActive(true);
                    titleGroup.SetActive(true);
                    Enter(Phase.Title);
                }
                break;
            case Phase.Title:
                prompt.alpha = .65f + .35f * Mathf.Sin(elapsed * 3f);
                if (!qa && Input.anyKeyDown) StartZoom();
                break;
            case Phase.Zoom:
                if (elapsed >= zoomSeconds * .5f)
                    foreach (var cloud in smoke) cloud.gameObject.SetActive(false);
                if (Move(zoomSeconds, zoomCurve))
                {
                    titleGroup.SetActive(false);
                    menuGroup.SetActive(true);
                    Cursor.visible = true;
                    Enter(Phase.Menu);
                }
                break;
        }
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
        Vector3 initialPosition = view.transform.position;
        // Hold the first frame for capture even when blackSeconds is set to zero.
        Check("INITIAL_LIGHT_OFF", Current == Phase.Black && lightLevel == 0f);
        yield return Shot(folder, "01_black");
        float until = Time.realtimeSinceStartup + blackSeconds + lightFadeSeconds + 3f;
        while (lightLevel < .99f && Time.realtimeSinceStartup < until) yield return null;
        Check("LIGHT_ON_BEFORE_APPROACH", lightLevel >= .99f &&
            Vector3.Distance(initialPosition, view.transform.position) < .05f);
        yield return Shot(folder, "02_reveal");
        yield return WaitForPhase(Phase.Power, revealHoldSeconds + approachSeconds + 3f);
        Check("CAMERA_APPROACHED", Vector3.Distance(initialPosition, tvCentre.position) >
            Vector3.Distance(view.transform.position, tvCentre.position) + .1f);
        Check("OFF_SCREEN", screen.sharedMaterial == screenOff && !titleGroup.activeSelf);
        Check("CURSOR_VISIBLE", Cursor.visible);
        yield return Shot(folder, "03_power");
        Check("OUTSIDE_CLICK_IGNORED", !TryPower(new Vector3(-1000, -1000)));
        Vector3 point = view.WorldToScreenPoint(powerButton.bounds.center);
        Check("POWER_HIT", point.z > 0 && TryPower(point));
        yield return WaitForPhase(Phase.Title, bootSeconds + 3f);
        Check("TITLE_VISIBLE", titleGroup.activeSelf && screen.sharedMaterial == screenOn);
        Check("PROMPT", !string.IsNullOrEmpty(prompt.text));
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
