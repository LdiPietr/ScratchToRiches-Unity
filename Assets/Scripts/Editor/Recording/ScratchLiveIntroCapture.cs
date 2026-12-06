#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class ScratchLiveIntroCapture
{
    private const string RunKey = "Scratchaholic.LiveIntroCapture";
    private const string IntroPath = "Assets/MainMenuPrototype/MainMenuPrototype.unity";
    private const string GamePath = "Assets/Scenes/ScratchToRiches.unity";
    private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
    private static ScratchAutoplayMovieRecorder recorder;
    private static double started, entered;
    private static int stage;
    private static string folder;

    static ScratchLiveIntroCapture() => EditorApplication.playModeStateChanged += OnPlayMode;

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/9 - Capture intro to ticket selection")]
    private static void Start()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetBool(RunKey, true);
        if (!EditorApplication.ExecuteMenuItem("Tools/Scratch to Riches/Main Menu Prototype/2 - Play manual")
            || !EditorApplication.isPlayingOrWillChangePlaymode)
            SessionState.EraseBool(RunKey);
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(RunKey, false))
        {
            SessionState.EraseBool(RunKey);
            entered = started = EditorApplication.timeSinceStartup;
            stage = 0;
            EditorApplication.update += Tick;
        }
        else if (state == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update -= Tick;
            recorder?.Stop();
            recorder = null;
        }
    }

    private static void Tick()
    {
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - started > 65) { Finish(false, "Timed out in stage " + stage); return; }
            var scene = SceneManager.GetActiveScene();
            switch (stage)
            {
                case 0:
                    if (scene.path != IntroPath) { Finish(false, "Wrong scene"); return; }
                    folder = Path.Combine(Application.persistentDataPath, "LiveIntroQA", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                    recorder = new ScratchAutoplayMovieRecorder();
                    if (!recorder.Start(folder, 1080, 30, false, "Scratchaholic_intro_menu_reale", 5f, false))
                    { Finish(false, recorder.LastError); return; }
                    stage = 1;
                    break;
                case 1:
                case 2:
                case 3:
                    var intro = UnityEngine.Object.FindFirstObjectByType<ScratchMainMenuPrototype>();
                    if (intro == null) { Finish(false, "Missing intro controller"); return; }
                    if (stage == 1 && intro.Current == ScratchMainMenuPrototype.Phase.Power && intro.powerHint.alpha > .86f)
                    {
                        var hit = intro.view.WorldToScreenPoint(intro.powerButton.bounds.center);
                        if (!(bool)typeof(ScratchMainMenuPrototype).GetMethod("TryPower", InstancePrivate).Invoke(intro, new object[]{hit}))
                        { Finish(false, "Unable to activate CRT"); return; }
                        stage = 2;
                    }
                    else if (stage == 2 && intro.TitleReady)
                    {
                        entered = now;
                        stage = 3;
                    }
                    else if (stage == 3)
                    {
                        if (!intro.TitleReady)
                        { Finish(false,"Title advanced without a second input"); return; }
                        if (now-entered < 2.2) return;
                        if (intro.crtBrand == null || intro.crtBrand.color.a <= .68f ||
                            !intro.prompt.isActiveAndEnabled || intro.prompt.text != "PRESS ANY KEY")
                        { Finish(false, "The title or prompt was not visible"); return; }
                        if (!(bool)typeof(ScratchMainMenuPrototype).GetMethod("TryAdvanceTitle",InstancePrivate).Invoke(intro,null))
                        { Finish(false, "The second input did not start the zoom"); return; }
                        stage = 4;
                    }
                    break;
                case 4:
                    if (scene.path != GamePath) return;
                    var choice = UnityEngine.Object.FindFirstObjectByType<ScratchTicketChoiceUI>();
                    var game = UnityEngine.Object.FindFirstObjectByType<ScratchGameManager>();
                    if (choice == null || game == null || !choice.ChoicePanelVisible || !game.WaitingForTicketChoice) return;
                    if (ScratchOptionsMenu.IsOpen || game.TicketActive)
                    { Finish(false,"A menu blocked the game or a ticket was selected"); return; }
                    entered = now;
                    stage = 5;
                    break;
                case 5:
                    if (now - entered < 1.65) return;
                    Finish(scene.path == GamePath && !ScratchOptionsMenu.IsOpen,
                        "CRT power, flickering title waits for a new input, zoom into real ticket selection; no ticket selected");
                    break;
            }
        }
        catch (Exception ex) { Finish(false, ex.ToString()); }
    }

    private static void Finish(bool pass, string detail)
    {
        EditorApplication.update -= Tick;
        recorder?.Stop();
        recorder = null;
        string result = (pass ? "PASS " : "FAIL ") + detail;
        if (!string.IsNullOrEmpty(folder)) File.WriteAllText(Path.Combine(folder, "report.txt"), result);
        if (pass) Debug.Log("LIVE INTRO QA " + result); else Debug.LogError("LIVE INTRO QA " + result);
        EditorApplication.isPlaying = false;
    }
}
#endif
