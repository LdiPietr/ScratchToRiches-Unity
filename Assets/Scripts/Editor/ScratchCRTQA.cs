#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class ScratchCRTQA
{
    private const string Key = "STR.CRTQA.Pending";
    private const string Started = "STR.CRTQA.Started";
    private static bool running, previousBackground;
    private static double deadline;
    private static string folder;
    private static readonly List<string> Rows = new List<string>();
    private static int failed, passed;
    static ScratchCRTQA()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.ExitingPlayMode && running) Finish("Interrupted", false);
            if (change == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Key, false))
            {
                ScratchGameFeelPrefs.End();
                SessionState.SetBool(Key, false);
                SessionState.SetBool(Started, false);
            }
        };
    }

    [MenuItem("Tools/Scratch to Riches/QA CRT - screenshot e report")]
    public static void Start()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || ScratchGameFeelPrefs.Active ||
            ScratchAutoplayWindow.AnyTestRunning || ScratchManualTelemetry.IsRecording ||
            ScratchTransitionQA.Busy || SceneManager.GetActiveScene().isDirty ||
            SceneManager.GetActiveScene().path != "Assets/Scenes/ScratchToRiches.unity" ||
            (EditorSettings.enterPlayModeOptionsEnabled &&
            (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableSceneReload) != 0))
        {
            Debug.LogError("CRT QA: open saved ScratchToRiches scene, enable scene reload and stop other tests.");
            return;
        }
        ScratchGameFeelPrefs.Begin();
        SessionState.SetBool(Key, true);
        SessionState.SetBool(Started, false);
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
        if (running)
        {
            if (EditorApplication.timeSinceStartup > deadline) Finish("Timeout");
            return;
        }
        if (SessionState.GetBool(Started, false)) return;
        SessionState.SetBool(Started, true);
        folder = Path.Combine(Application.persistentDataPath, "CRTQA",
            DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0,6));
        Directory.CreateDirectory(folder);
        Rows.Clear(); Rows.Add("check;status;detail"); passed = failed = 0;
        previousBackground = Application.runInBackground;
        Application.runInBackground = true;
        running = true; deadline = EditorApplication.timeSinceStartup + 90;
        var controller = UnityEngine.Object.FindAnyObjectByType<ScratchCRTController>();
        if (controller == null) { Finish("Missing controller"); return; }
        controller.StartCoroutine(Run(controller));
    }

    private static void Check(string name, bool pass, string detail = "")
    {
        if (pass) passed++; else failed++;
        Rows.Add(name + ";" + (pass ? "PASS" : "FAIL") + ";" + detail.Replace(';', ','));
    }

    private static IEnumerator WaitFor(Func<bool> condition)
    {
        float until = Time.realtimeSinceStartup + 8;
        while (running && !condition() && Time.realtimeSinceStartup < until) yield return null;
    }

    private static IEnumerator Run(ScratchCRTController crt)
    {
        yield return null;
        var game = UnityEngine.Object.FindAnyObjectByType<ScratchGameManager>();
        var flow = game != null ? game.GetComponent<ScratchFlowPresentation>() : null;
        var camera = crt.GetComponent<Camera>();
        var canvas = game != null ? game.GetComponentInParent<Canvas>() : null;
        var material = crt.CRTMaterial;
        Check("DEFAULT", crt.StrengthPercent == 82, crt.StrengthPercent.ToString());
        Check("FULLSCREEN_CAMERA", camera != null && camera.rect == new Rect(0,0,1,1));
        Check("NO_INPUT_CAPTURE", crt.GetComponent<GraphicRaycaster>() == null && crt.GetComponentInChildren<Image>() == null);
        Check("CANVAS_CAPTURE", canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == camera);
        Check("SHADER_SUPPORTED", material != null && material.shader != null && material.shader.isSupported &&
            material.shader.name == "Scratchaholic/CRT Overlay");
        Check("PIXELATION_CONFIG", material != null && material.HasProperty("_PixelBlock") && material.GetFloat("_PixelBlock") >= 4f);
        Check("BLOOM_CONFIG", material != null && material.HasProperty("_Bloom") && material.GetFloat("_Bloom") > 0f);
        if (camera == null || flow == null || material == null) { Finish("Missing scene references"); yield break; }
        crt.SetStrengthPercent(-5);
        Check("CLAMP_LOW_OFF", crt.StrengthPercent == 0 && !crt.EffectActive);
        crt.SetStrengthPercent(105);
        Check("CLAMP_HIGH", crt.StrengthPercent == 100 && crt.EffectActive);
        crt.SetStrength(.37f);
        Check("SLIDER_MAPPING", crt.StrengthPercent == 37);
        crt.enabled = false; crt.enabled = true;
        Check("PREFERENCE_RELOAD", crt.StrengthPercent == 37);
        crt.ResetToDefault();
        Check("RESET_DEFAULT", crt.StrengthPercent == 82);
        yield return WaitFor(() => flow.CanShowTicketChoices);
        Check("SELECTION_READY", flow.CanShowTicketChoices);
        if (!flow.CanShowTicketChoices) { Finish("Selection unavailable"); yield break; }
        yield return CaptureSet(crt, "selection");
        if (!running) yield break;
        flow.OpenShop();
        yield return WaitFor(() => flow.ShopVisible);
        Check("SHOP_READY", flow.ShopVisible);
        if (flow.ShopVisible) yield return CaptureSet(crt, "skill_tree");
        flow.ContinueAfterUpgrades();
        yield return WaitFor(() => flow.CanShowTicketChoices);
        bool chosen = game.ChooseNextTicket(ScratchGameManager.TicketKind.Standard);
        yield return WaitFor(() => flow.CanScratch);
        Check("GAMEPLAY_READY", chosen && flow.CanScratch);
        if (flow.CanScratch) yield return CaptureSet(crt, "gameplay");
        crt.ResetToDefault();
        Finish("");
    }

    private static IEnumerator CaptureSet(ScratchCRTController crt, string stage)
    {
        Color32[] reference = null;
        int width = 0, height = 0;
        foreach (int strength in new[] {0, 25, 50, 82, 100})
        {
            if (!running) yield break;
            crt.SetStrengthPercent(strength);
            yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex == null) { Check(stage + "_CAPTURE_" + strength, false); continue; }
            var pixels = tex.GetPixels32();
            File.WriteAllBytes(Path.Combine(folder, stage + "_" + strength.ToString("D3") + ".png"), tex.EncodeToPNG());
            if (strength == 0)
            {
                reference = pixels; width = tex.width; height = tex.height;
                Check(stage + "_BASELINE", pixels.Length == width * height && width > 0 && height > 0, width + "x" + height);
            }
            else if (reference != null && width == tex.width && height == tex.height)
            {
                double sum = 0, delta = 0, changed = 0, baseline = 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 a = reference[i], b = pixels[i];
                    double x = .2126*a.r + .7152*a.g + .0722*a.b;
                    double y = .2126*b.r + .7152*b.g + .0722*b.b;
                    baseline += x; sum += y; delta += Math.Abs(x-y);
                    if (Math.Abs(x-y) > 2) changed++;
                }
                double mad = delta / pixels.Length;
                // Gameplay has animated elements: these are descriptive frame metrics,
                // not an isolated measurement of shader strength.
                Rows.Add(stage + "_METRICS_" + strength + ";INFO;mean_luma=" + F(sum/pixels.Length) +
                    "|baseline_luma=" + F(baseline/pixels.Length) + "|mean_abs_delta=" + F(mad) +
                    "|changed_pct=" + F(100*changed/pixels.Length));
                Check(stage + "_CAPTURE_" + strength, pixels.Length == reference.Length);
            }
            else Check(stage + "_CAPTURE_" + strength, false, "Missing baseline or resolution changed");
            UnityEngine.Object.Destroy(tex);
        }
    }

    private static string F(double value) => value.ToString("F4", CultureInfo.InvariantCulture);
    private static void Finish(string reason, bool exit = true)
    {
        if (!running) return;
        running = false;
        Application.runInBackground = previousBackground;
        if (!string.IsNullOrEmpty(reason)) Check("RUN", false, reason);
        Rows.Add("FINAL;" + (failed == 0 ? "PASS" : "FAIL") + ";passed=" + passed + "|failed=" + failed);
        File.WriteAllLines(Path.Combine(folder, "crt_checks.csv"), Rows);
        if (failed == 0) Debug.Log("CRT QA PASS: " + folder);
        else Debug.LogError("CRT QA FAIL: " + folder);
        if (exit) EditorApplication.ExitPlaymode();
    }
}
#endif
