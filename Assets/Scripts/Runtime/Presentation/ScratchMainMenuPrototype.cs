using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

/// <summary>Isolated TV intro proof of concept. All scene geometry and UI are editor-baked.</summary>
public sealed class ScratchMainMenuPrototype : MonoBehaviour
{
    public enum Phase { Approach, Power, Boot, Title, Zoom, Menu }
    [Header("Baked references")]
    public Camera view;
    public Transform tvCentre, screenCentre;
    public Renderer screen, powerGlow;
    public Collider powerButton;
    public Material screenOff, screenOn, glowOff, glowOn;
    public GameObject titleGroup, menuGroup, bootLine, scanlines;
    public TMP_Text prompt, powerHint;
    public Transform[] smoke;
    [Header("Tuning")]
    public float approachSeconds = 2.8f, bootSeconds = .65f, zoomSeconds = 1.15f;
    public float screenWidth = 2.94f, screenHeight = 2.16f;
    public float approachDistance = 8.6f;
    public Phase Current { get; private set; }

    private float elapsed;
    private Vector3 from, to;
    private Quaternion rotationFrom, rotationTo;
    private Vector3[] smokeHome;
    private bool qa;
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
        view.transform.position = tvCentre.position + new Vector3(-.85f, .35f, -approachDistance);
        view.transform.LookAt(tvCentre.position);
        float half = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
        float distance = Mathf.Max(1.48f / half, 2.03f / (half * view.aspect)) * 1.12f;
        Begin(Phase.Approach, tvCentre.position + Vector3.back * distance, Quaternion.identity);
#if UNITY_EDITOR
        qa = UnityEditor.EditorPrefs.GetBool(QaKey, false);
        UnityEditor.EditorPrefs.DeleteKey(QaKey);
        if (qa) StartCoroutine(RunQA());
#endif
    }

    private void OnDestroy() { Cursor.visible = oldCursor; }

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

    private bool Move(float duration)
    {
        float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, duration));
        float ease = t * t * (3f - 2f * t);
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
        for (int i = 0; i < smoke.Length; i++)
        {
            float t = Time.unscaledTime * (.12f + i * .013f) + i * 1.7f;
            smoke[i].localPosition = smokeHome[i] + new Vector3(Mathf.Sin(t) * .32f,
                Mathf.Cos(t * .81f) * .15f, 0f);
            smoke[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * .6f) * 11f);
        }

        switch (Current)
        {
            case Phase.Approach:
                if (Move(approachSeconds))
                {
                    Enter(Phase.Power);
                    Cursor.visible = true;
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
                if (Move(zoomSeconds))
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
        try { File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG()); }
        finally { Destroy(image); }
    }

    private IEnumerator RunQA()
    {
        string folder = Path.Combine(Application.persistentDataPath, "MainMenuPrototypeQA",
            System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(folder);
        yield return Shot(folder, "01_room");
        yield return WaitForPhase(Phase.Power, approachSeconds + 3f);
        Check("OFF_SCREEN", screen.sharedMaterial == screenOff && !titleGroup.activeSelf);
        Check("CURSOR_VISIBLE", Cursor.visible);
        yield return Shot(folder, "02_power");
        Check("OUTSIDE_CLICK_IGNORED", !TryPower(new Vector3(-1000, -1000)));
        Vector3 point = view.WorldToScreenPoint(powerButton.bounds.center);
        Check("POWER_HIT", point.z > 0 && TryPower(point));
        yield return WaitForPhase(Phase.Title, bootSeconds + 3f);
        Check("TITLE_VISIBLE", titleGroup.activeSelf && screen.sharedMaterial == screenOn);
        Check("PROMPT", !string.IsNullOrEmpty(prompt.text));
        yield return Shot(folder, "03_title");
        StartZoom();
        yield return new WaitForSecondsRealtime(zoomSeconds * .45f);
        yield return Shot(folder, "04_zoom");
        yield return WaitForPhase(Phase.Menu, zoomSeconds + 3f);
        Check("MENU_VISIBLE", menuGroup.activeSelf && !titleGroup.activeSelf);
        Vector3 bottomLeft = view.WorldToViewportPoint(screenCentre.position +
            new Vector3(-screenWidth * .5f, -screenHeight * .5f, 0));
        Vector3 topRight = view.WorldToViewportPoint(screenCentre.position +
            new Vector3(screenWidth * .5f, screenHeight * .5f, 0));
        Check("SCREEN_FILLS_VIEWPORT", bottomLeft.z > 0 && bottomLeft.x <= 0 &&
            bottomLeft.y <= 0 && topRight.x >= 1 && topRight.y >= 1);
        yield return Shot(folder, "05_menu");
        int fails = report.FindAll(s => s.StartsWith("FAIL")).Count;
        report.Add("TOTAL: " + (report.Count - fails) + " PASS, " + fails + " FAIL");
        report.Add("Resolution: " + Screen.width + "x" + Screen.height);
        File.WriteAllLines(Path.Combine(folder, "report.txt"), report);
        Debug.Log("Main Menu prototype QA: " + folder + " | " + report[report.Count - 2]);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
