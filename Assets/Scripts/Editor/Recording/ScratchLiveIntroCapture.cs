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
    private static UnityEngine.UI.Button menuNewGame;
    private static UnityEngine.UI.RawImage menuFoil;
    private static string folder;

    static ScratchLiveIntroCapture() => EditorApplication.playModeStateChanged += OnPlayMode;

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/9 - Capture intro and main menu")]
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
                    var menu = UnityEngine.Object.FindAnyObjectByType<ScratchOptionsMenu>();
                    if (menu == null || !menu.ShowingTitle) return;
                    var title = menu.transform.Find("OptionsOverlay/OptionsCurtain/MainMenu");
                    if (title == null || !title.gameObject.activeInHierarchy)
                    { Finish(false,"Authored main menu missing"); return; }
                    var newGame = title.Find("NewGame")?.GetComponent<UnityEngine.UI.Button>();
                    var resume = title.Find("ContinueGame")?.GetComponent<UnityEngine.UI.Button>();
                    var options = title.Find("TitleOptions")?.GetComponent<UnityEngine.UI.Button>();
                    var quit = title.Find("TitleExit")?.GetComponent<UnityEngine.UI.Button>();
                    if (newGame == null || resume == null || options == null || quit == null ||
                        !newGame.interactable || resume.interactable || !options.interactable || !quit.interactable ||
                        game.TicketActive)
                    { Finish(false,"Main menu actions were not in the expected initial state"); return; }
                    menuNewGame = newGame;
                    menuFoil = title.Find("NewGame/Classico silver foil")?.GetComponent<UnityEngine.UI.RawImage>();
                    if (menuFoil == null || !menuFoil.material.shader.isSupported ||
                        !menuFoil.material.HasProperty("_ScratchProgress"))
                    { Finish(false,"Menu foil material missing or unsupported"); return; }
                    entered = now;
                    stage = 5;
                    break;
                case 5:
                    if (now - entered < 2.6) return;
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "main_menu.png"));
                    stage = 7;
                    break;
                case 7:
                    menuNewGame.onClick.Invoke();
                    menuNewGame.onClick.Invoke(); // The second activation must not bypass the scratch.
                    entered = now;
                    stage = 8;
                    break;
                case 8:
                    float scratch = menuFoil.material.GetFloat("_ScratchProgress");
                    if (scratch < .40f) return;
                    if (scratch >= .99f || !ScratchOptionsMenu.IsOpen)
                    { Finish(false,"Missed visible scratch before the menu closed"); return; }
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "scratch_during.png"));
                    stage = 6;
                    break;
                case 6:
                    if (now - entered < 1.35) return;
                    var liveChoice = UnityEngine.Object.FindAnyObjectByType<ScratchTicketChoiceUI>();
                    var liveGame = UnityEngine.Object.FindAnyObjectByType<ScratchGameManager>();
                    Finish(scene.path == GamePath && !ScratchOptionsMenu.IsOpen && liveChoice != null &&
                        liveChoice.ChoicePanelVisible && liveGame != null && !liveGame.TicketActive &&
                        menuFoil.material.GetFloat("_ScratchProgress") > .99f,
                        "CRT to horizontal menu; Continue disabled; double activation ignored; foil scratches before real ticket selection");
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
