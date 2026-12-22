#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Pattern = ScratchSymbolManager.TestPattern;
using Tier = ScratchSymbolManager.MatchTier;
using Kind = ScratchGameManager.TicketKind;

[InitializeOnLoad]
internal static partial class ScratchGameFeelQA
{
    private const string LaunchedKey = "STR.GameFeelQA.Launched";
    private const int ExpectedCases = 6;
    private const string SkillTreeKey = "STR.GameFeelQA.SkillTree";
    private static bool SkillTreeMode => SessionState.GetBool(SkillTreeKey, false);
    private static string TestName => SkillTreeMode ? "SKILL TREE QA" : "TICKET SELECTION QA";
    private static ScratchGameManager game;
    private static ScratchFlowPresentation flow;
    private static ScratchEconomyManager wallet;
    private static ScratchSkillTree skills;
    private static ScratchAutoplayMovieRecorder recorder;
    private static Coroutine routine;
    private static string directory, video, failure;
    private static bool running, validating, stopOk, previousBackground, leaving;
    private static double deadline, verifyUntil, readyUntil;
    private static int frameCount, passed;
    private static readonly List<string> rows = new List<string>();

    static ScratchGameFeelQA()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
                readyUntil = EditorApplication.timeSinceStartup + 20;
            if (change == PlayModeStateChange.ExitingPlayMode && running)
                Finish("Play Mode interrotto", false);
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                leaving = false;
                ScratchGameFeelPrefs.End();
                SessionState.SetBool(LaunchedKey, false);
                SessionState.SetBool(SkillTreeKey, false);
            }
        };
        AssemblyReloadEvents.beforeAssemblyReload += () => { if (running) Finish("Reload script", false); };
    }

    [MenuItem("Tools/Scratch to Riches/Test selezione biglietti (video)")]
    public static void Start() => Launch(false);

    [MenuItem("Tools/Scratch to Riches/Audit albero potenziamenti (video + report)")]
    public static void StartSkillTree() => Launch(true);

    private static void Launch(bool treeMode)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || ScratchGameFeelPrefs.Active ||
            ScratchAutoplayWindow.AnyTestRunning || ScratchManualTelemetry.IsRecording)
        { EditorUtility.DisplayDialog("Ticket Selection QA", "Esci dal Play Mode e ferma gli altri test.", "OK"); return; }
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/ScratchToRiches.unity" || scene.isDirty ||
            (EditorSettings.enterPlayModeOptionsEnabled &&
             (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableSceneReload) != 0))
        { EditorUtility.DisplayDialog("Ticket Selection QA", "Apri e salva ScratchToRiches. Scene Reload deve essere attivo.", "OK"); return; }
        string description = treeMode ? "Audit diagnostico di 90 nodi, stati, geometria, zoom e hold-to-buy. " : "Sei scenari selezione, blocchi, saldo e acquisto. ";
        if (!EditorUtility.DisplayDialog("Ticket Selection QA", description +
            " Profilo temporaneo in memoria. Il test entra ed esce dal Play Mode automaticamente. Lascia attiva la Game View.", "Avvia", "Annulla")) return;
        leaving = false;
        SessionState.SetBool(SkillTreeKey, treeMode);
        ScratchGameFeelPrefs.Begin();
        SessionState.SetBool(LaunchedKey, false);
        readyUntil = EditorApplication.timeSinceStartup + 30;
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (leaving || SessionState.GetBool("STR.CRTQA.Pending", false) ||
            SessionState.GetBool("STR.OptionsQA.Pending", false)) return;
        if (validating)
        {
            try
            {
                long bytes = File.Exists(video) ? new FileInfo(video).Length : 0;
                if (bytes >= 4096 && ScratchAutoplayVideoBudget.TryDuration(video, out double duration))
                {
                    bool videoOk = stopOk && bytes < 400000000L && duration > 0;
                    bool ok = videoOk && string.IsNullOrEmpty(failure) && passed == ExpectedCases;
                    rows.Add("VIDEO;" + (videoOk ? "PASS" : "FAIL") + ";bytes=" + bytes + "|seconds=" + duration.ToString("F2", CultureInfo.InvariantCulture) + "|recorderStopped=" + stopOk);
                    rows.Add("FINAL_RESULT;" + (ok ? "PASS" : "FAIL") + ";qa=" + (string.IsNullOrEmpty(failure) && passed == ExpectedCases) + "|video=" + videoOk);
                    if (!videoOk && string.IsNullOrEmpty(failure)) failure = "Video non valido";
                    Save();
                    validating = false;
                    if (ok) Debug.Log(TestName + " PASS: " + directory);
                    else Debug.LogError(TestName + " FAIL: " + failure + " " + directory);
                    ExitTestPlayMode();
                }
                else if (EditorApplication.timeSinceStartup >= verifyUntil)
                {
                    rows.Add("VIDEO;FAIL;MP4 non finalizzato");
                    Save(); validating = false;
                    Debug.LogError(TestName + ": MP4 non finalizzato " + directory);
                    ExitTestPlayMode();
                }
            }
            catch (Exception ex)
            { validating = false; Debug.LogError(ex); ExitTestPlayMode(); }
            return;
        }
        if (!ScratchGameFeelPrefs.Active || !EditorApplication.isPlaying) return;
        if (running)
        {
            if (flow == null || EditorApplication.timeSinceStartup >= deadline) Finish("Timeout / scena chiusa");
            return;
        }
        if (SessionState.GetBool(LaunchedKey, false))
        {
            // An unexpected domain reload must not resume or run a second test.
            Debug.LogError("Ticket Selection QA interrotto: ritorno al profilo normale.");
            ExitTestPlayMode();
            return;
        }
        game = UnityEngine.Object.FindAnyObjectByType<ScratchGameManager>();
        flow = game != null ? game.GetComponent<ScratchFlowPresentation>() : null;
        if (flow == null || !flow.CanShowTicketChoices || EventSystem.current == null)
        {
            if (readyUntil == 0) readyUntil = EditorApplication.timeSinceStartup + 20;
            if (EditorApplication.timeSinceStartup >= readyUntil)
            { Debug.LogError("Ticket Selection QA: selezione iniziale non disponibile."); ExitTestPlayMode(); }
            return;
        }
        SessionState.SetBool(LaunchedKey, true);
        try { BeginRun(); }
        catch (Exception ex) { if (running) Finish(ex.Message); else { Debug.LogError(ex); ExitTestPlayMode(); } }
    }

    private static void BeginRun()
    {
        wallet = game.GetComponent<ScratchEconomyManager>();
        skills = game.GetComponent<ScratchSkillTree>();
        directory = Path.Combine(Application.persistentDataPath, SkillTreeMode ? "SkillTreeQA" : "TicketSelectionQA",
            DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0,6));
        Directory.CreateDirectory(directory);
        rows.Clear(); rows.Add("case;status;detail");
        rows.Add("PROFILE;INFO;isolated in-memory save|" + (SkillTreeMode ? "skill tree fixtures" : "selection fixtures"));
        previousBackground = Application.runInBackground;
        Application.runInBackground = true;
        frameCount = passed = 0; failure = "";
        video = null; recorder = null; stopOk = false;
        deadline = EditorApplication.timeSinceStartup + (SkillTreeMode ? 360 : 120);
        running = true;
        if (wallet == null || skills == null || wallet.Coins != 500 || skills.GetLevel("C03") != 1)
        { Finish("Profilo QA non valido"); return; }
        UnityEngine.Random.InitState(41026);
        recorder = new ScratchAutoplayMovieRecorder();
        if (!recorder.Start(directory,1080,30,false,SkillTreeMode ? "skill_tree" : "ticket_selection",3f,true))
        { Finish("Recorder: " + recorder.LastError); return; }
        video = recorder.OutputPath;
        routine = flow.StartCoroutine(SkillTreeMode ? RunSkillTree() : RunSelection());
    }

    private static void Finish(string reason, bool validate = true)
    {
        if (!running) return;
        running = false; failure = reason;
        if (routine != null && flow != null) flow.StopCoroutine(routine);
        routine = null;
        Application.runInBackground = previousBackground;
        stopOk = recorder != null && recorder.Stop();
        recorder = null;
        rows.Add("END;" + (reason.Length == 0 && passed == ExpectedCases ? "PASS" : "FAIL") +
            ";cases=" + passed + "/" + ExpectedCases + "|frames=" + frameCount + "|" + reason.Replace(';', ','));
        Save();
        validating = validate && !string.IsNullOrEmpty(video);
        verifyUntil = EditorApplication.timeSinceStartup + 45;
        if (!validating)
        {
            Debug.LogError(TestName + " FAIL: " + reason + " " + directory);
            if (validate && EditorApplication.isPlaying) ExitTestPlayMode();
        }
    }

    private static void ExitTestPlayMode()
    {
        if (!EditorApplication.isPlaying || leaving) return;
        leaving = true;
        EditorApplication.ExitPlaymode();
    }

    private static void Save() => File.WriteAllLines(Path.Combine(directory, SkillTreeMode ? "skill_tree_checks.csv" : "ticket_selection_checks.csv"), rows);
}
#endif
