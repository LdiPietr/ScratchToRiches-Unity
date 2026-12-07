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
        // Reimport the exact shader and material before entering Play Mode.
        const string crtRoot = "Assets/Art/UI/VintageDesignSystem/ScratchCRT";
        AssetDatabase.ImportAsset(crtRoot + ".shader", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(crtRoot + ".mat", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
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
        Check("V9_FINE_DETAIL_CONFIG", material.HasProperty("_FineDetail") && material.GetFloat("_FineDetail") >= .90f);
        Check("V9_SCANLINE_CONFIG", material.GetFloat("_Scanlines") >= .43f && material.GetFloat("_LinePitch") >= 5f);
        Check("V9_BLOOM_HEADROOM_CONFIG", material.GetFloat("_Bloom") <= .13f && material.GetFloat("_Brightness") <= .23f);
        CheckSyntheticRaster(crt);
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

    // Identical immutable source at every strength, independent of game animation.
    // Fine 1px alternating strokes, a flat grey panel and a broad diagonal edge.
    private static void CheckSyntheticRaster(ScratchCRTController crt)
    {
        const int w = 1920, h = 1080;
        Texture2D source = null, readback = null;
        RenderTexture target = null;
        var previous = RenderTexture.active;
        var oldStrength = crt.StrengthPercent;
        try
        {
            source = new Texture2D(w, h, TextureFormat.RGBA32, false);
            source.filterMode = FilterMode.Bilinear;
            source.wrapMode = TextureWrapMode.Clamp;
            var input = new Color32[w*h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                byte v = x < 640 ? (byte)((x & 1) == 0 ? 230 : 30) :
                    x < 1280 ? (byte)128 : (byte)(x - 1280 > y * .5f ? 230 : 30);
                input[y*w+x] = new Color32(v,v,v,255);
            }
            source.SetPixels32(input); source.Apply(false);
            target = RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            readback = new Texture2D(w,h,TextureFormat.RGBA32,false);
            var shaderPath = AssetDatabase.GetAssetPath(crt.CRTMaterial.shader);
            var materialPath = AssetDatabase.GetAssetPath(crt.CRTMaterial);
            Rows.Add("V9_RENDER_CONTEXT;INFO;shader=" + shaderPath + "|material=" + materialPath +
                "|hash=" + AssetDatabase.GetAssetDependencyHash(shaderPath) + "|gpu=" +
                SystemInfo.graphicsDeviceType + "|colorSpace=" + QualitySettings.activeColorSpace);
            crt.SetStrengthPercent(82);
            CheckGpuDiagnostics(crt.CRTMaterial, source, target, readback, w, h);
            double baselineContrast = 0, baselineFlat = 0;
            foreach (int strength in new[] {0, 25, 50, 82, 100})
            {
                crt.SetStrengthPercent(strength);
                Graphics.Blit(source,target,crt.CRTMaterial);
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0,0,w,h),0,0,false);
                readback.Apply(false);
                var pixels = readback.GetPixels32();
                File.WriteAllBytes(Path.Combine(folder,"synthetic_" + strength.ToString("D3") + ".png"),readback.EncodeToPNG());
                double light = 0, dark = 0, flat = 0, rowMin = 255, rowMax = 0;
                int count = 0;
                // Central ROI: excludes the panel boundaries and vignette extremes.
                for (int y = 480; y < 600; y++)
                {
                    double row = 0;
                    for (int x = 256; x < 384; x += 2)
                    {
                        light += PixelLuma(pixels[y*w+x]);
                        dark += PixelLuma(pixels[y*w+x+1]);
                        count++;
                    }
                    for (int x = 896; x < 1024; x++)
                        row += PixelLuma(pixels[y*w+x]);
                    row /= 128;
                    flat += row;
                    rowMin = Math.Min(rowMin,row); rowMax = Math.Max(rowMax,row);
                }
                // Signed contrast: a phase-reversed raster is not retained detail.
                double contrast = (light-dark)/count;
                flat /= 120;
                if (strength == 0)
                {
                    baselineContrast = contrast; baselineFlat = flat;
                    Check("SYNTHETIC_OFF_IDENTITY", contrast > 150 && Math.Abs(flat-128) <= 3,
                        "contrast=" + F(contrast) + "|flat=" + F(flat));
                    continue;
                }
                double retention = contrast/Math.Max(1,baselineContrast);
                double lumaRatio = flat/Math.Max(1,baselineFlat);
                double scan = (rowMax-rowMin)/Math.Max(1,flat);
                Rows.Add("SYNTHETIC_METRICS_" + strength + ";INFO;contrast_retention=" + F(retention) +
                    "|flat_luma_ratio=" + F(lumaRatio) + "|scanline_modulation=" + F(scan));
                if (strength == 82 || strength == 100)
                {
                    Check("SYNTHETIC_FINE_STROKES_" + strength, retention >= .60, F(retention));
                    Check("SYNTHETIC_FLAT_LUMA_" + strength, lumaRatio >= .80 && lumaRatio <= 1.15, F(lumaRatio));
                    Check("SYNTHETIC_SCANLINES_" + strength, scan >= (strength == 82 ? .18 : .22) && scan <= .35, F(scan));
                }
            }
        }
        catch (Exception ex) { Check("SYNTHETIC_RENDER",false,ex.Message); }
        finally
        {
            RenderTexture.active = previous;
            if (target != null) RenderTexture.ReleaseTemporary(target);
            if (readback != null) UnityEngine.Object.Destroy(readback);
            if (source != null) UnityEngine.Object.Destroy(source);
            crt.SetStrengthPercent(oldStrength);
        }
    }

    private static void CheckGpuDiagnostics(Material original, Texture2D source,
        RenderTexture target, Texture2D readback, int w, int h)
    {
        if (!original.HasProperty("_CRTDiagnostic"))
        {
            Check("V9_GPU_DIAGNOSTIC_PROPERTY", false, "Shader lacks V9 probe property");
            return;
        }
        Check("V9_GPU_DIAGNOSTIC_PROPERTY", true);
        var probe = new Material(original);
        try
        {
            for (int mode = 1; mode <= 4; mode++)
            {
                probe.SetFloat("_CRTDiagnostic", mode);
                Graphics.Blit(source, target, probe);
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0,0,w,h),0,0,false);
                readback.Apply(false);
                var pixels = readback.GetPixels32();
                File.WriteAllBytes(Path.Combine(folder, "diagnostic_" + mode + ".png"), readback.EncodeToPNG());
                if (mode == 1)
                {
                    Color32 c = pixels[(h/2)*w+w/2];
                    Check("V9_GPU_SIGNATURE", Math.Abs(c.r-41)<=3 && Math.Abs(c.g-149)<=3 &&
                        Math.Abs(c.b-237)<=3, c.r + "," + c.g + "," + c.b);
                }
                else if (mode == 4)
                {
                    Color32 even = pixels[540*w+320], odd = pixels[540*w+321], flat = pixels[540*w+960];
                    Check("V9_GPU_RGB_NEIGHBOURS", even.r>=180 && odd.r>=180 &&
                        even.g>=180 && odd.g>=180 && flat.r<=10 && flat.g<=10 &&
                        even.b>=230 && odd.b>=230 && flat.b>=230,
                        "even=" + even + "|odd=" + odd + "|flat=" + flat);
                }
                else
                {
                    double even=0, odd=0, flat=0;
                    int count=0;
                    for (int y=480; y<600; y++)
                    for (int x=256; x<384; x+=2)
                    {
                        even += PixelLuma(pixels[y*w+x]);
                        odd += PixelLuma(pixels[y*w+x+1]);
                        flat += PixelLuma(pixels[y*w+x+640]);
                        count++;
                    }
                    even /= count; odd /= count; flat /= count;
                    string detail = "even=" + F(even) + "|odd=" + F(odd) + "|flat=" + F(flat);
                    if (mode == 2)
                        Check("V9_GPU_PROTECTION_MASK", even>=200 && odd>=200 && flat<=10, detail);
                    else
                        Check("V9_GPU_EXACT_SOURCE", Math.Abs(even-230)<=3 &&
                            Math.Abs(odd-30)<=3 && Math.Abs(flat-128)<=3, detail);
                }
            }
        }
        finally { UnityEngine.Object.Destroy(probe); }
    }

    private static double PixelLuma(Color32 c) => .2126*c.r + .7152*c.g + .0722*c.b;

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
