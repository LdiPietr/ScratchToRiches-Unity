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
    private const string MenuOnlyKey = "Scratchaholic.LiveMenuOnly";
    private static bool menuOnly;
    private const string IntroPath = "Assets/MainMenuPrototype/MainMenuPrototype.unity";
    private const string GamePath = "Assets/Scenes/ScratchToRiches.unity";
    private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
    private static ScratchAutoplayMovieRecorder recorder;
    private static double started, entered;
    private static int stage;
    private static bool outgoingSignal, incomingSignal, incomingPixelsMatch, channelBandCaptured;
    private static UnityEngine.UI.Button menuNewGame, menuResume, menuOptions, menuExit;
    private static bool menuChannelSeen, quitSignalled;
    private static UnityEngine.UI.Image menuSignal;
    private static ScratchOptionsMenu routeMenu;
    private static UnityEngine.UI.RawImage menuFoil;
    private static string folder;

    static ScratchLiveIntroCapture() => EditorApplication.playModeStateChanged += OnPlayMode;

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/9 - Capture intro and main menu")]
    private static void Start()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || ScratchGameFeelPrefs.Active || ScratchGameFeelPrefs.IsolatedPreview) return;
        int language=PlayerPrefs.GetInt("STR_Options_Language",0);
        ScratchGameFeelPrefs.BeginPreview();
        ScratchGameFeelPrefs.SetInt("STR_Options_Language",language);
        SessionState.SetBool(RunKey, true);
        if (!EditorApplication.ExecuteMenuItem("Tools/Scratch to Riches/Main Menu Prototype/2 - Play manual")
            || !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            SessionState.EraseBool(RunKey);
            ScratchGameFeelPrefs.EndPreview();
        }
    }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/10 - Capture CRT menu actions")]
    private static void StartMenuOnly()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || ScratchGameFeelPrefs.Active ||
            ScratchGameFeelPrefs.IsolatedPreview || SceneManager.GetActiveScene().isDirty) return;
        int language=PlayerPrefs.GetInt("STR_Options_Language",0);
        ScratchGameFeelPrefs.BeginPreview();
        ScratchGameFeelPrefs.SetInt("STR_Options_Language",language);
        ScratchGameFeelPrefs.SetInt("STR_M5_Wallet",500);
        SessionState.SetBool(RunKey,true);
        SessionState.SetBool(MenuOnlyKey,true);
        try
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(GamePath);
            EditorApplication.EnterPlaymode();
        }
        catch
        {
            SessionState.EraseBool(RunKey);
            SessionState.EraseBool(MenuOnlyKey);
            ScratchGameFeelPrefs.EndPreview();
            throw;
        }
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(RunKey, false))
        {
            SessionState.EraseBool(RunKey);
            menuOnly=SessionState.GetBool(MenuOnlyKey,false);
            SessionState.EraseBool(MenuOnlyKey);
            entered = started = EditorApplication.timeSinceStartup;
            stage = 0;
            outgoingSignal = incomingSignal = incomingPixelsMatch = channelBandCaptured = false;
            EditorApplication.update += Tick;
        }
        else if (state == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update -= Tick;
            recorder?.Stop();
            recorder = null;
            if (ScratchGameFeelPrefs.IsolatedPreview) ScratchGameFeelPrefs.EndPreview();
            stage=0;
        }
    }

    private static void Tick()
    {
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - started > 90) { Finish(false, "Timed out in stage " + stage); return; }
            var scene = SceneManager.GetActiveScene();
            switch (stage)
            {
                case 0:
                    if (scene.path != (menuOnly ? GamePath : IntroPath)) { Finish(false, "Wrong scene"); return; }
                    if (menuOnly && now-started < .65) return;
                    folder = Path.Combine(Application.persistentDataPath, "LiveIntroQA", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                    recorder = new ScratchAutoplayMovieRecorder();
                    if (!recorder.Start(folder, 1080, 30, false, menuOnly ? "Scratchaholic_cambio_canale_CRT" :
                        "Scratchaholic_intro_menu_reale", 5f, false))
                    { Finish(false, recorder.LastError); return; }
                    if (menuOnly)
                    {
                        routeMenu=UnityEngine.Object.FindAnyObjectByType<ScratchOptionsMenu>();
                        if (routeMenu == null) { Finish(false,"Missing authored menu"); return; }
                        routeMenu.Open();
                        typeof(ScratchOptionsMenu).GetMethod("ShowTitle",InstancePrivate).Invoke(routeMenu,null);
                        foreach (var button in routeMenu.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                        {
                            if (button.name=="NewGame") menuNewGame=button;
                            else if (button.name=="ContinueGame") menuResume=button;
                            else if (button.name=="TitleOptions") menuOptions=button;
                            else if (button.name=="TitleExit") menuExit=button;
                        }
                        if (menuNewGame == null || menuResume == null || menuOptions == null || menuExit == null)
                        { Finish(false,"Missing title buttons"); return; }
                        menuFoil=menuNewGame.transform.Find("Classico silver foil")?.GetComponent<UnityEngine.UI.RawImage>();
                        menuSignal=routeMenu.transform.Find("OptionsOverlay/OptionsCurtain/Channel arrival veil")?.
                            GetComponent<UnityEngine.UI.Image>();
                        if (menuFoil == null || menuSignal == null)
                        { Finish(false,"Missing title foil or CRT veil"); return; }
                        menuChannelSeen=quitSignalled=false;
                        entered=now;
                        stage=22;
                    }
                    else stage = 1;
                    break;
                case 22:
                    if (now-entered < .75) return;
                    stage=7;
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
                            !intro.prompt.isActiveAndEnabled || intro.prompt.text != ScratchOptionsMenu.StartupPrompt)
                        { Finish(false, "The title or prompt was not visible"); return; }
                        if (!(bool)typeof(ScratchMainMenuPrototype).GetMethod("TryAdvanceTitle",InstancePrivate).Invoke(intro,null))
                        { Finish(false, "The second input did not start the zoom"); return; }
                        stage = 4;
                    }
                    break;
                case 4:
                    if (scene.path != GamePath)
                    {
                        float band = Shader.GetGlobalFloat("_ScratchIntroChannelBand");
                        if (!channelBandCaptured && band > .40f && band < .70f)
                        {
                            channelBandCaptured = true;
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "channel_band.png"));
                        }
                        if (!outgoingSignal && Shader.GetGlobalFloat("_ScratchIntroHandoff") > .999f && band < .01f)
                        {
                            outgoingSignal = true;
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "outgoing_signal.png"));
                        }
                        return;
                    }
                    var choice = UnityEngine.Object.FindFirstObjectByType<ScratchTicketChoiceUI>();
                    var game = UnityEngine.Object.FindFirstObjectByType<ScratchGameManager>();
                    if (choice == null || game == null || !choice.ChoicePanelVisible || !game.WaitingForTicketChoice) return;
                    var menu = UnityEngine.Object.FindAnyObjectByType<ScratchOptionsMenu>();
                    if (menu == null || !menu.ShowingTitle) return;
                    var veil = menu.transform.Find("OptionsOverlay/OptionsCurtain/Channel arrival veil")?.GetComponent<UnityEngine.UI.Image>();
                    if (veil != null && veil.gameObject.activeInHierarchy && veil.color.a > .96f)
                    {
                        incomingSignal = true;
                        menu.StartCoroutine(CheckArrivalPixels(veil.color));
                    }
                    if (!outgoingSignal || !incomingSignal || !channelBandCaptured)
                    { Finish(false,"Channel overlay not visible on both sides of scene switch"); return; }
                    var title = menu.transform.Find("OptionsOverlay/OptionsCurtain/MainMenu");
                    if (title == null || !title.gameObject.activeInHierarchy)
                    { Finish(false,"Authored main menu missing"); return; }
                    var printed = title.Find("Printed ticket");
                    if (printed == null || printed.gameObject.activeSelf || menu.AcceptingStartupInput)
                    { Finish(false,"Table must start empty and reject input"); return; }
                    var newGame = printed.Find("NewGame")?.GetComponent<UnityEngine.UI.Button>();
                    var resume = printed.Find("ContinueGame")?.GetComponent<UnityEngine.UI.Button>();
                    var options = printed.Find("TitleOptions")?.GetComponent<UnityEngine.UI.Button>();
                    var quit = printed.Find("TitleExit")?.GetComponent<UnityEngine.UI.Button>();
                    if (newGame == null || resume == null || options == null || quit == null ||
                        !newGame.interactable || !resume.interactable || !options.interactable || !quit.interactable ||
                        game.TicketActive)
                    { Finish(false,"Main menu actions were not in the expected initial state"); return; }
                    var a=(RectTransform)newGame.transform;
                    var b=(RectTransform)resume.transform;
                    var c=(RectTransform)options.transform;
                    var d=(RectTransform)quit.transform;
                    if (a.sizeDelta!=b.sizeDelta || a.sizeDelta!=c.sizeDelta || a.sizeDelta!=d.sizeDelta ||
                        a.anchoredPosition.x!=c.anchoredPosition.x || b.anchoredPosition.x!=d.anchoredPosition.x ||
                        a.anchoredPosition.y!=b.anchoredPosition.y || c.anchoredPosition.y!=d.anchoredPosition.y ||
                        Mathf.Abs(b.anchoredPosition.x-a.anchoredPosition.x-a.sizeDelta.x-22f) > .1f ||
                        Mathf.Abs(a.anchoredPosition.y-c.anchoredPosition.y-a.sizeDelta.y-22f) > .1f ||
                        a.anchoredPosition.x < 73f || b.anchoredPosition.x+b.sizeDelta.x > 719f ||
                        -a.anchoredPosition.y < 321f || -c.anchoredPosition.y+c.sizeDelta.y > 795f)
                    { Finish(false,"The four cells do not preserve equal gutters and the measured paper margins"); return; }
                    var titleText=newGame.GetComponentInChildren<TMPro.TMP_Text>();
                    if (titleText == null || titleText.GetPreferredValues("NUOVA PARTITA").x > titleText.rectTransform.rect.width ||
                        titleText.GetPreferredValues("NEW GAME").x > titleText.rectTransform.rect.width)
                    { Finish(false,"The new game label must fit inside the cell in both languages"); return; }
                    menuNewGame = newGame;
                    menuResume = resume;
                    menuOptions = options;
                    menuExit = quit;
                    menuSignal = veil;
                    menuChannelSeen = quitSignalled = false;
                    routeMenu = menu;
                    menuFoil = printed.Find("NewGame/Classico silver foil")?.GetComponent<UnityEngine.UI.RawImage>();
                    if (menuFoil == null || !menuFoil.material.shader.isSupported ||
                        !menuFoil.material.HasProperty("_ScratchProgress"))
                    { Finish(false,"Menu foil material missing or unsupported"); return; }
                    menuNewGame.onClick.Invoke();
                    if (menu.IsScratchingTitle)
                    { Finish(false,"Input was accepted before the card landed"); return; }
                    entered = now;
                    stage = 5;
                    break;
                case 5:
                    if (now - entered < 2.6) return;
                    if (!incomingPixelsMatch) { Finish(false,"Menu first rendered frame must match the green CRT signal"); return; }
                    var readyMenu = UnityEngine.Object.FindAnyObjectByType<ScratchOptionsMenu>();
                    var landed = menuNewGame.transform.parent as RectTransform;
                    if (readyMenu == null || !readyMenu.AcceptingStartupInput || !landed.gameObject.activeSelf ||
                        landed.anchoredPosition.sqrMagnitude > .1f)
                    { Finish(false,"The card did not settle into the authored menu position"); return; }
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "main_menu.png"));
                    stage = 7;
                    break;
                case 7:
                    menuResume.onClick.Invoke();
                    entered = now;
                    stage = 10;
                    break;
                case 10:
                    if (routeMenu.IsChangingChannel)
                    {
                        if (!menuChannelSeen && MenuSignalVisible())
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"continue_channel.png"));
                        if (!MenuSignalVisible()) return;
                        menuChannelSeen = true;
                        return;
                    }
                    if (now-entered < 2.45) return;
                    if (!menuChannelSeen) { Finish(false,"Continue did not change channels"); return; }
                    var resumeChoice=routeMenu.GetComponent<ScratchTicketChoiceUI>();
                    var resumeGame=routeMenu.GetComponent<ScratchGameManager>();
                    var wallet=routeMenu.GetComponent<ScratchEconomyManager>();
                    var flow=routeMenu.GetComponent<ScratchFlowPresentation>();
                    if (ScratchOptionsMenu.IsOpen || !resumeChoice.ChoicePanelVisible ||
                        resumeGame.TicketActive || flow.ScratchCursorRequested || wallet.Coins!=500)
                    { Finish(false,"Continue did not preserve the saved wallet at ticket selection"); return; }
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,"continue_ticket_selection.png"));
                    entered=now;
                    stage=11;
                    break;
                case 11:
                    if (now-entered < .85) return;
                    routeMenu.Open();
                    typeof(ScratchOptionsMenu).GetMethod("ShowTitle",InstancePrivate).Invoke(routeMenu,null);
                    entered=now;
                    stage=12;
                    break;
                case 12:
                    if (now-entered < 1) return;
                    menuNewGame.onClick.Invoke();
                    menuNewGame.onClick.Invoke();
                    entered=now;
                    stage=8;
                    break;
                case 8:
                    float scratch = menuFoil.material.GetFloat("_ScratchProgress");
                    if (scratch < .40f) return;
                    if (scratch >= .99f || !ScratchOptionsMenu.IsOpen)
                    { Finish(false,"Missed visible scratch before the menu closed"); return; }
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "scratch_during.png"));
                    stage = 9;
                    break;
                case 9:
                    if (!ScratchOptionsMenu.IsOpen || !menuNewGame.gameObject.activeInHierarchy)
                    { Finish(false,"Menu closed during the scratch"); return; }
                    if (menuFoil.material.GetFloat("_ScratchProgress") < .999f) return;
                    entered=now;
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,"scratch_finished.png"));
                    stage=6;
                    break;
                case 6:
                    if (now-entered < 1.50 || routeMenu.IsChangingChannel) return;
                    var dialog=routeMenu.transform.Find("OptionsOverlay/OptionsCurtain/ExitConfirmation");
                    var testWallet=routeMenu.GetComponent<ScratchEconomyManager>();
                    if (!dialog.gameObject.activeInHierarchy || testWallet.Coins!=500)
                    { Finish(false,"Expected untouched wallet and confirmation: wallet="+testWallet.Coins+", visible="+dialog.gameObject.activeInHierarchy); return; }
                    typeof(ScratchOptionsMenu).GetMethod("ConfirmDialog",InstancePrivate).Invoke(routeMenu,null);
                    entered=now;
                    stage=13;
                    break;
                case 13:
                    if (now-entered < 2) return;
                    var firstChoice=routeMenu.GetComponent<ScratchTicketChoiceUI>();
                    var firstGame=routeMenu.GetComponent<ScratchGameManager>();
                    var firstFlow=routeMenu.GetComponent<ScratchFlowPresentation>();
                    if (ScratchOptionsMenu.IsOpen || firstChoice.ChoicePanelVisible ||
                        !firstGame.TicketActive || firstGame.CurrentTicketKind!=ScratchGameManager.TicketKind.Standard ||
                        !firstFlow.ScratchCursorRequested || routeMenu.GetComponent<ScratchEconomyManager>().Coins!=0)
                    { Finish(false,"New Game did not open a fresh, grattable Classico with its coin cursor"); return; }
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,"new_game_classico.png"));
                    entered=now;
                    stage=14;
                    break;
                case 14:
                    if (now-entered<.6) return;
                    routeMenu.Open();
                    if (routeMenu.GetComponent<ScratchFlowPresentation>().ScratchCursorRequested)
                    { Finish(false,"Scratch coin remained active in Options"); return; }
                    typeof(ScratchOptionsMenu).GetMethod("ShowTitle",InstancePrivate).Invoke(routeMenu,null);
                    entered=now;
                    stage=15;
                    break;
                case 15:
                    if (now-entered < .6) return;
                    menuChannelSeen=false;
                    menuOptions.onClick.Invoke();
                    entered=now;
                    stage=16;
                    break;
                case 16:
                    if (routeMenu.IsChangingChannel)
                    {
                        if (!menuChannelSeen && MenuSignalVisible())
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"options_channel.png"));
                        if (!MenuSignalVisible()) return;
                        menuChannelSeen=true;
                        return;
                    }
                    if (now-entered < 2.45) return;
                    var optionsPage=routeMenu.transform.Find("OptionsOverlay/OptionsCurtain/OptionsPage");
                    if (!menuChannelSeen || !optionsPage.gameObject.activeInHierarchy)
                    { Finish(false,"Options did not appear under the channel change"); return; }
                    typeof(ScratchOptionsMenu).GetMethod("Back",InstancePrivate).Invoke(routeMenu,null);
                    entered=now;
                    stage=17;
                    break;
                case 17:
                    if (now-entered < .60 || routeMenu.IsChangingChannel) return;
                    menuChannelSeen=false;
                    menuExit.onClick.Invoke();
                    entered=now;
                    stage=18;
                    break;
                case 18:
                    if (routeMenu.IsChangingChannel)
                    {
                        if (!menuChannelSeen && MenuSignalVisible())
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"exit_channel.png"));
                        if (!MenuSignalVisible()) return;
                        menuChannelSeen=true;
                        return;
                    }
                    if (now-entered < 2.45) return;
                    var exitDialog=routeMenu.transform.Find("OptionsOverlay/OptionsCurtain/ExitConfirmation");
                    if (!menuChannelSeen || !exitDialog.gameObject.activeInHierarchy)
                    { Finish(false,"Exit did not tune to the confirmation screen"); return; }
                    typeof(ScratchOptionsMenu).GetField("quitForChannelQA",InstancePrivate).SetValue(routeMenu,
                        (Action)(()=>quitSignalled=true));
                    typeof(ScratchOptionsMenu).GetMethod("ConfirmDialog",InstancePrivate).Invoke(routeMenu,null);
                    entered=now;
                    stage=19;
                    break;
                case 19:
                    var power=menuSignal.material.GetVector("_Signal");
                    if (!routeMenu.IsChangingChannel || power.y < .9f)
                    { Finish(false,"Quit bypassed CRT power-off"); return; }
                    if (power.x >= .55f && power.x < .79f)
                    { ScreenCapture.CaptureScreenshot(Path.Combine(folder,"poweroff_line.png")); stage=20; }
                    else if (quitSignalled) { Finish(false,"Quit did not show a power-off line"); return; }
                    break;
                case 20:
                    if (!quitSignalled) return;
                    if (menuSignal.material.GetVector("_Signal").x < .999f || now-entered < .54)
                    { Finish(false,"Quit was called before the signal went black"); return; }
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,"poweroff_black.png"));
                    entered=now;
                    stage=21;
                    break;
                case 21:
                    if (now-entered < .3) return;
                    Finish(true,"Continue and New Game lead to the correct game screens; Options and Exit change channel; CRT goes black before quit");
                    break;
            }
        }
        catch (Exception ex) { Finish(false, ex.ToString()); }
    }

    private static System.Collections.IEnumerator CheckArrivalPixels(Color signal)
    {
        yield return new WaitForEndOfFrame();
        Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            Color32 expected = signal;
            incomingPixelsMatch = true;
            for(int y=16;y<frame.height-16;y+=31)
            for(int x=16;x<frame.width-16;x+=31)
            {
                Color32 pixel = frame.GetPixel(x,y);
                incomingPixelsMatch &= Mathf.Abs(pixel.r-expected.r) <= 7 && Mathf.Abs(pixel.g-expected.g) <= 7 &&
                    Mathf.Abs(pixel.b-expected.b) <= 7;
            }
            File.WriteAllBytes(Path.Combine(folder,"incoming_signal.png"),frame.EncodeToPNG());
        }
        finally { UnityEngine.Object.Destroy(frame); }
    }

    private static bool MenuSignalVisible() => menuSignal.gameObject.activeInHierarchy &&
        menuSignal.material.HasProperty("_Signal") && menuSignal.material.GetVector("_Signal").x is > .25f and < .75f;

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
