using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Scene-authored options curtain. No runtime UI construction.</summary>
[DisallowMultipleComponent]
public sealed class ScratchOptionsMenu : MonoBehaviour
{
    private static readonly Vector2Int[] Resolutions = {
        new Vector2Int(1280,720), new Vector2Int(1600,900), new Vector2Int(1920,1080),
        new Vector2Int(2560,1440), new Vector2Int(3840,2160)
    };
    private static readonly int[] CRTLevels = {0,50,82};
    private const string Prefix = "STR_Options_";
    [SerializeField] private GameObject overlay, optionsPage, titlePage, exitConfirm;
    [SerializeField] private RectTransform curtain;
    [SerializeField] private CanvasGroup curtainGroup;
    [SerializeField] private Button[] openButtons, previousButtons, nextButtons;
    private readonly ScratchChoiceHoverBindings optionEntryHovers = new();
    [SerializeField] private Button closeButton, mainMenuButton, exitButton, resumeButton, titleOptionsButton, titleExitButton, cancelExitButton, confirmExitButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private TMP_Text newGameLabel;
    [SerializeField] private RawImage titleFoil, titleResumeFoil, titleOptionsFoil, titleExitFoil;
    [SerializeField] private Image startupSignalVeil;
    [SerializeField] private RectTransform printedTicket;
    private const float TicketRevealDelay = .31f;
    private const float TicketImpactTime = .66f;
    private const float TicketArrivalDuration = .84f;
    public bool AcceptingStartupInput => ShowingTitle && startupBackdropMatch == null;
    internal static readonly Color StartupSignalColor = new Color32(38,67,54,255);
    private static readonly int ScratchProgress = Shader.PropertyToID("_ScratchProgress");
    private Material animatedFoil, animatedResumeFoil, animatedOptionsFoil, animatedExitFoil, channelMaterial;
    private Material originalSignalMaterial;
    private Color originalSignalColor;
    private bool channelBusy, leavingUnderSignal;
    private static readonly int ChannelSignal = Shader.PropertyToID("_Signal");
#if UNITY_EDITOR
    private System.Action quitForChannelQA;
#endif
    public bool IsChangingChannel => channelBusy;
    private ScratchGameManager titleGame;
    private ScratchSlotMenuView slotView;
    private bool UseSlots => titleGame != null && titleGame.UsesSaveSlots && slotView != null;
    private bool confirmingNewGame;
    private bool HasRun => Read("StartedGame",0)==1 || (titleGame != null && titleGame.HasSavedProgress);
    private bool scratchingTitle;
    public bool IsScratchingTitle => scratchingTitle;
    [SerializeField] private TMP_Text[] labels, values, volumeValues;
    [SerializeField] private Slider[] volumeSliders;
    [SerializeField] private ScratchCRTController crt;
    private static readonly string[] Italian = {
        "OPZIONI","SCHERMO","RISOLUZIONE","CRT","SCHERMO INTERO","AUDIO",
        "VOLUME GENERALE","VOLUME MUSICA","VOLUME SFX","GENERALE","LINGUA",
        "MENU PRINCIPALE","ESCI","CONTINUA","OPZIONI","ESCI","USCIRE DAL GIOCO?",
        "ANNULLA","ESCI"
    };
    private static readonly string[] English = {
        "OPTIONS","DISPLAY","RESOLUTION","CRT","FULLSCREEN","AUDIO",
        "MASTER VOLUME","MUSIC VOLUME","SFX VOLUME","GENERAL","LANGUAGE",
        "MAIN MENU","EXIT","CONTINUE","OPTIONS","EXIT","EXIT THE GAME?",
        "CANCEL","EXIT"
    };
    private Vector2Int nativeResolution;
    private int resolution, crtIndex, language;
    private bool fullscreen, atTitle, closing, ownsPause, waitingAtStartup;
    private float oldTimeScale = 1f;
    private Coroutine motion;
    private Coroutine startupBackdropMatch;
    private readonly int[] volume = {100,100,100};
    public static float MusicGain { get; private set; } = 1f;
    public static float SfxGain { get; private set; } = 1f;
    public static bool IsOpen { get; private set; }
    public static bool EnglishSelected { get; private set; }
    public static string StartupPrompt => ScratchLocalization.StartupUsesEnglish ? "PRESS ANY KEY" : "PREMI UN TASTO";
    public static event System.Action LanguageChanged;
    public static event System.Action AudioSettingsChanged;
    private static bool startupTitleRequested;
    internal static void RequestStartupTitle() => startupTitleRequested = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStartupTitle() => startupTitleRequested = false;

    public bool ShowingTitle => atTitle && IsOpen;
    public int LanguageIndex => language;
    public int GetVolume(int i) => volume[i];
    private static bool IsQA
    {
        get {
#if UNITY_EDITOR
            return ScratchGameFeelPrefs.Active || ScratchGameFeelPrefs.IsolatedPreview;
#else
            return false;
#endif
        }
    }
    private static int Read(string key,int fallback)
    {
#if UNITY_EDITOR
        return ScratchGameFeelPrefs.GetInt(Prefix+key,fallback);
#else
        return PlayerPrefs.GetInt(Prefix+key,fallback);
#endif
    }
    private static void Write(string key,int value)
    {
#if UNITY_EDITOR
        ScratchGameFeelPrefs.SetInt(Prefix+key,value);
#else
        PlayerPrefs.SetInt(Prefix+key,value);
#endif
    }
    private static void Save()
    {
#if UNITY_EDITOR
        ScratchGameFeelPrefs.Save();
#else
        PlayerPrefs.Save();
#endif
    }
    private void Awake()
    {
        IsOpen=false;
        if (overlay==null || curtain==null || curtainGroup==null || crt==null)
        {
            Debug.LogError("Options menu: missing authored scene references.",this);
            enabled=false; return;
        }
        overlay.SetActive(false);
        foreach (var b in openButtons)
        {
            b.onClick.AddListener(Open);
            optionEntryHovers.Add(b, () => isActiveAndEnabled && !IsOpen);
        }
        for (int i=0;i<previousButtons.Length;i++)
        {
            int row=i; previousButtons[i].onClick.AddListener(()=>Cycle(row,-1));
            nextButtons[i].onClick.AddListener(()=>Cycle(row,1));
            optionEntryHovers.Add(previousButtons[i], CanSoundOptions);
            optionEntryHovers.Add(nextButtons[i], CanSoundOptions);
        }
        closeButton.onClick.AddListener(Back);
        mainMenuButton.onClick.AddListener(OpenTitleFromOptions);
        exitButton.onClick.AddListener(ClickExitFromOptions);
        optionEntryHovers.Add(closeButton, CanSoundOptions);
        optionEntryHovers.Add(mainMenuButton, CanSoundOptions);
        optionEntryHovers.Add(exitButton, CanSoundOptions);
        optionEntryHovers.Add(cancelExitButton, CanSoundConfirmation);
        optionEntryHovers.Add(confirmExitButton, CanSoundConfirmation);
        if (newGameButton != null)
        {
            titleGame=GetComponent<ScratchGameManager>();
            slotView=GetComponent<ScratchSlotMenuView>();
            slotView?.Bind(this,titleGame);
            newGameButton.onClick.AddListener(StartNewGame);
            BindFoilContact(newGameButton, CanScratchTitle);
            BindFoilContact(resumeButton, CanScratchTitle);
            BindFoilContact(titleOptionsButton, CanScratchTitle);
            BindFoilContact(titleExitButton, CanScratchTitle);
            optionEntryHovers.Add(newGameButton, CanScratchTitle);
            optionEntryHovers.Add(resumeButton, CanScratchTitle);
            optionEntryHovers.Add(titleOptionsButton, CanScratchTitle);
            optionEntryHovers.Add(titleExitButton, CanScratchTitle);
            resumeButton.onClick.AddListener(()=>BeginScratch(animatedResumeFoil,
                ()=>{ if (UseSlots) ShowSlots(false); else LeaveForGameplay(); }));
            animatedFoil = AnimateFoil(titleFoil);
            animatedResumeFoil = AnimateFoil(titleResumeFoil);
            animatedOptionsFoil = AnimateFoil(titleOptionsFoil);
            animatedExitFoil = AnimateFoil(titleExitFoil);
            resumeButton.interactable = false;
        }
        else
        {
            resumeButton.onClick.AddListener(Close);
            optionEntryHovers.Add(resumeButton, CanSoundOptions);
        }
        titleOptionsButton.onClick.AddListener(()=>BeginScratch(animatedOptionsFoil,ShowOptions));
        titleExitButton.onClick.AddListener(()=>BeginScratch(animatedExitFoil,AskExit));
        cancelExitButton.onClick.AddListener(DismissConfirmation);
        confirmExitButton.onClick.AddListener(ConfirmDialog);
        Resolution detected=Screen.currentResolution;
        nativeResolution=ResolveNativeResolution(detected.width,detected.height);
#if UNITY_STANDALONE && !UNITY_EDITOR
        // Do not reapply an earlier session's smaller mode after the native fullscreen boot.
        resolution=NativeResolutionIndex(nativeResolution);
        fullscreen=Screen.fullScreen;
#else
        resolution=ResolveStartupResolutionIndex(Read("ResolutionIndex",-1),nativeResolution);
        fullscreen=Read("Fullscreen",Screen.fullScreen?1:0)!=0;
#endif
        language=ScratchLocalization.StartupUsesEnglish?1:0;
        EnglishSelected=language==1;
        for(int i=0;i<volume.Length;i++)
        {
            int row=i;
            volume[i]=Mathf.Clamp(Read("Volume"+i,100),0,100);
            volumeSliders[i].SetValueWithoutNotify(volume[i]);
            volumeSliders[i].onValueChanged.AddListener(v=>SetVolume(row,Mathf.RoundToInt(v)));
            optionEntryHovers.Add(volumeSliders[i], CanSoundOptions);
            // Preview once on release rather than ticking through the entire drag.
            {
                var trigger=volumeSliders[i].GetComponent<EventTrigger>() ?? volumeSliders[i].gameObject.AddComponent<EventTrigger>();
                var release=new EventTrigger.Entry { eventID=EventTriggerType.PointerUp };
                release.callback.AddListener(data=>
                {
                    if (data is PointerEventData pointer && pointer.button==PointerEventData.InputButton.Left &&
                        volumeSliders[row].isActiveAndEnabled && volumeSliders[row].IsInteractable() && CanSoundOptions())
                    {
                        var audio = ScratchIntroAudio.GetOrCreate();
                        if (row==2) audio.PreviewEffects();
                        else audio.ChoiceClick();
                    }
                });
                trigger.triggers.Add(release);
            }
        }
        if(!IsQA) ApplyAudio();
        Refresh();
    }
    private void Start()
    {
#if !UNITY_STANDALONE || UNITY_EDITOR
        if (!IsQA && Read("DisplayConfigured",0)!=0) ApplyDisplay();
#endif
        ApplyGameLanguage();
        Refresh();
        if (startupTitleRequested || UseSlots)
        {
            startupTitleRequested = false;
            ShowStartupTitle();
        }
    }

    private void ShowStartupTitle()
    {
        if (!enabled || IsOpen) return;
        closing=false; IsOpen=true;
        oldTimeScale=Time.timeScale; ownsPause=true; Time.timeScale=0f;
        overlay.transform.SetAsLastSibling();
        overlay.SetActive(true);
        curtain.anchoredPosition=Vector2.zero;
        curtainGroup.interactable=false;
        Cursor.visible=false;
        ShowTitle();
        EventSystem.current?.SetSelectedGameObject(null);

        waitingAtStartup = true;
        if (startupSignalVeil != null)
        {
            startupSignalVeil.transform.SetAsLastSibling();
            startupSignalVeil.gameObject.SetActive(true);
        }
        startupBackdropMatch = StartCoroutine(MatchStartupBackdrop());
    }

    private IEnumerator MatchStartupBackdrop()
    {
        ApplyStartupFrame(0f);
        Canvas.ForceUpdateCanvases();
        // Keep the first render covered even after a slow scene activation.
        yield return null;
        yield return new WaitForEndOfFrame();
        var audio = ScratchIntroAudio.GetOrCreate();
        audio.EnsureTableMusic();
        bool ticketLanded = false;
        bool ticketFluttered = false;
        for (float elapsed = 0f; elapsed < TicketArrivalDuration; elapsed += Mathf.Min(.04f,Time.unscaledDeltaTime))
        {
            ApplyStartupFrame(elapsed);
            if (!ticketFluttered && printedTicket != null && elapsed >= TicketRevealDelay)
            {
                ticketFluttered = true;
                audio.FlutterTicket();
            }
            if (!ticketLanded && printedTicket != null && elapsed >= TicketImpactTime)
            {
                ticketLanded = true;
                audio.LandTicket();
            }
            yield return null;
        }
        ApplyStartupFrame(1f);
        startupBackdropMatch = null;
        if (startupSignalVeil != null) startupSignalVeil.gameObject.SetActive(false);
        curtainGroup.interactable=true;
        Cursor.visible=true;
        if (titlePage.activeSelf && newGameButton != null)
            EventSystem.current?.SetSelectedGameObject(newGameButton.gameObject);
    }

    private void ApplyStartupFrame(float time)
    {
        if (startupSignalVeil != null)
        {
            Color signal = StartupSignalColor;
            signal.a = 1f - Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.015f,.22f,time));
            startupSignalVeil.color = signal;
        }
        if (printedTicket == null) return;
        bool visible = time >= TicketRevealDelay;
        if (printedTicket.gameObject.activeSelf != visible) printedTicket.gameObject.SetActive(visible);
        if (!visible) return;

        if (time < TicketImpactTime)
        {
            float t = Mathf.InverseLerp(TicketRevealDelay,TicketImpactTime,time);
            printedTicket.anchoredPosition = new Vector2(0f, 1040f * (1f - t*t));
            printedTicket.localRotation = Quaternion.Euler(0f,0f,Mathf.Lerp(-6f,2.2f,t));
        }
        else
        {
            float t = Mathf.InverseLerp(TicketImpactTime,TicketArrivalDuration,time);
            // A small compression and rebound reads as paper touching the table.
            float settle = (1f-t) * Mathf.Sin(t*2f*Mathf.PI);
            printedTicket.anchoredPosition = new Vector2(0f,-9f*settle);
            printedTicket.localRotation = Quaternion.Euler(0f,0f,2.2f+.62f*settle);
        }
    }

    private void EndStartupBackdropMatch()
    {
        if (startupBackdropMatch == null) return;
        StopCoroutine(startupBackdropMatch);
        startupBackdropMatch = null;
        ApplyStartupFrame(1f);
        if (startupSignalVeil != null) startupSignalVeil.gameObject.SetActive(false);
    }

    internal static Vector2Int ResolveNativeResolution(int width,int height) =>
        width>0&&height>0 ? new Vector2Int(width,height) : new Vector2Int(1920,1080);

    private static int NativeResolutionIndex(Vector2Int native)
    {
        for(int i=0;i<Resolutions.Length;i++)
            if(Resolutions[i]==native) return i;
        return Resolutions.Length;
    }

    private static int ResolveStartupResolutionIndex(int saved,Vector2Int native) =>
        saved>=0 && saved<Resolutions.Length ? saved : NativeResolutionIndex(native);

    private int ResolutionCount => Resolutions.Length+(NativeResolutionIndex(nativeResolution)==Resolutions.Length?1:0);
    private Vector2Int SelectedResolution =>
        resolution==Resolutions.Length ? nativeResolution : Resolutions[resolution];


    private void Update()
    {
        if (IsOpen && !closing && !channelBusy && startupBackdropMatch == null && Input.GetKeyDown(KeyCode.Escape)) Back();
    }
    public void Open()
    {
        if (!enabled || IsOpen) return;
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        atTitle=false; closing=false; IsOpen=true;
        oldTimeScale=Time.timeScale; ownsPause=true; Time.timeScale=0f;
        overlay.transform.SetAsLastSibling(); overlay.SetActive(true);
        closeButton.gameObject.SetActive(true);
        optionsPage.SetActive(true); titlePage.SetActive(false); exitConfirm.SetActive(false);
        Refresh();
        StartSlide(true);
        EventSystem.current?.SetSelectedGameObject(null);
    }
    private void StartSlide(bool opening)
    {
        if(motion!=null) StopCoroutine(motion);
        ScratchIntroAudio.GetOrCreate().Curtain();
        motion=StartCoroutine(Slide(opening));
    }
    private IEnumerator Slide(bool opening)
    {
        float height=((RectTransform)overlay.transform).rect.height;
        Vector2 start=opening?new Vector2(0,height):curtain.anchoredPosition;
        Vector2 end=opening?Vector2.zero:new Vector2(0,height);
        curtainGroup.interactable=false;
        curtain.anchoredPosition=start;
        float elapsed=0;
        while(elapsed<.38f)
        {
            elapsed+=Time.unscaledDeltaTime;
            float t=Mathf.Clamp01(elapsed/.38f);
            t=t*t*(3-2*t);
            curtain.anchoredPosition=Vector2.LerpUnclamped(start,end,t);
            yield return null;
        }
        curtain.anchoredPosition=end;
        motion=null;
        if(opening) curtainGroup.interactable=true;
        else FinishClose();
    }

    private void FinishClose()
    {
        overlay.SetActive(false);
        curtain.gameObject.SetActive(true);
        curtain.anchoredPosition=Vector2.zero;
        if(ownsPause) Time.timeScale=oldTimeScale;
        ownsPause=false; IsOpen=false; closing=false; atTitle=false; waitingAtStartup=false;
        crt.SuppressForMainMenu = false;
        Save();
    }

    private static Material AnimateFoil(RawImage foil)
    {
        if (foil == null) return null;
        return foil.material = new Material(foil.material);
    }

    private void StartNewGame()
    {
        if (titleGame == null || (!UseSlots && !titleGame.CanStartFromTitle)) return;
        BeginScratch(animatedFoil,()=>{
            if (UseSlots) { ShowSlots(true); return; }
            if (HasRun) OpenConfirmation(true);
            else LaunchClassico(false);
        });
    }

    private void LaunchClassico(bool replace)
    {
        if (!titleGame.StartClassicoFromTitle(replace)) { ResetTitleFoils(); return; }
        Write("StartedGame",1);
        Save();
        LeaveForGameplay();
    }

    private void LeaveForGameplay()
    {
        if (!channelBusy) { Close(); return; }
        leavingUnderSignal = true;
        crt.SuppressForMainMenu = false;
        curtain.gameObject.SetActive(false);
        Cursor.visible = true;
        // Start the reveal on the actual destination, not on a sliding duplicate menu.
        if (ownsPause) Time.timeScale = oldTimeScale;
        ownsPause = false;
    }

    internal static void BindFoilContact(Button button, System.Func<bool> canPress)
    {
        if (button == null) return;
        var trigger = button.GetComponent<EventTrigger>() ?? button.gameObject.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID=EventTriggerType.PointerDown };
        entry.callback.AddListener(data=>
        {
            if (data is PointerEventData pointer && pointer.button==PointerEventData.InputButton.Left &&
                button.isActiveAndEnabled && button.IsInteractable() && canPress())
                ScratchIntroAudio.GetOrCreate().FoilContact();
        });
        trigger.triggers.Add(entry);
    }

    private bool CanScratchTitle() => ShowingTitle && titlePage.activeSelf && !closing &&
        !channelBusy && !scratchingTitle && startupBackdropMatch == null && !exitConfirm.activeSelf;

    private void BeginScratch(Material foil, System.Action action)
    {
        if (!CanScratchTitle()) return;
        StartCoroutine(ScratchAndEnter(foil,action));
    }

    private IEnumerator ScratchAndEnter(Material foil, System.Action action)
    {
        scratchingTitle = true;
        EndStartupBackdropMatch();
        curtainGroup.interactable = false;
        EventSystem.current?.SetSelectedGameObject(null);
        ScratchIntroAudio.GetOrCreate().ScratchMenuFoil();
        const float Duration = .77f;
        for (float time=0f;time<Duration;time+=Mathf.Min(.04f,Time.unscaledDeltaTime))
        {
            if (foil != null) foil.SetFloat(ScratchProgress,time/Duration);
            yield return null;
        }
        if (foil != null) foil.SetFloat(ScratchProgress,1f);
        // Let the player see the finished scratch on the stationary ticket before leaving.
        yield return new WaitForSecondsRealtime(1f);
        scratchingTitle = false;
        ChangeChannel(() =>
        {
            action();
            // The foil stays fully scratched until the picture is covered.
            if (foil != null && foil != animatedFoil) foil.SetFloat(ScratchProgress,0f);
        });
    }

    private bool PrepareChannelVeil()
    {
        if (startupSignalVeil == null) return false;
        if (channelMaterial == null)
        {
            var shader = Resources.Load<Shader>("ScratchMenuChannel");
            if (shader == null || !shader.isSupported) return false;
            channelMaterial = new Material(shader);
        }

        originalSignalMaterial = startupSignalVeil.material;
        originalSignalColor = startupSignalVeil.color;
        var rect = startupSignalVeil.rectTransform;
        rect.SetParent(overlay.transform,false);
        rect.SetAsLastSibling();
        startupSignalVeil.material = channelMaterial;
        startupSignalVeil.color = Color.white;
        startupSignalVeil.gameObject.SetActive(true);
        return true;
    }

    private void RestoreChannelVeil()
    {
        startupSignalVeil.gameObject.SetActive(false);
        startupSignalVeil.material = originalSignalMaterial;
        startupSignalVeil.color = originalSignalColor;
        startupSignalVeil.rectTransform.SetParent(curtain,false);
        startupSignalVeil.rectTransform.SetAsLastSibling();
    }

    private void ChangeChannel(System.Action handoff)
    {
        if (channelBusy || closing) return;
        EndStartupBackdropMatch();
        if (!PrepareChannelVeil())
        {
            curtainGroup.interactable = true;
            handoff();
            return;
        }
        StartCoroutine(ChannelChange(handoff));
    }

    private IEnumerator ChannelChange(System.Action handoff)
    {
        channelBusy = true;
        leavingUnderSignal = false;
        curtainGroup.interactable = false;
        EventSystem.current?.SetSelectedGameObject(null);
        float palette = atTitle ? 1f : 0f;
        ScratchIntroAudio.GetOrCreate().MenuChannel();
        yield return SweepChannel(0f,.5f,.19f,palette);
        handoff();
        // Keep the new picture under the interference for at least one render.
        yield return null;
        yield return SweepChannel(.5f,1f,.19f,palette);
        RestoreChannelVeil();
        channelBusy = false;
        if (leavingUnderSignal) FinishClose();
        else curtainGroup.interactable = true;
        leavingUnderSignal = false;
    }

    private IEnumerator SweepChannel(float from, float to, float duration, float palette)
    {
        for (float time=0f;time<duration;time+=Mathf.Min(.04f,Time.unscaledDeltaTime))
        {
            channelMaterial.SetVector(ChannelSignal,new Vector4(Mathf.Lerp(from,to,time/duration),0f,palette,0f));
            yield return null;
        }
        channelMaterial.SetVector(ChannelSignal,new Vector4(to,0f,palette,0f));
    }

    private IEnumerator PowerDown()
    {
        const float Duration = .54f;
        for (float time=0f;time<Duration;time+=Mathf.Min(.04f,Time.unscaledDeltaTime))
        {
            channelMaterial.SetVector(ChannelSignal,new Vector4(time/Duration,1f,0f,0f));
            yield return null;
        }
        channelMaterial.SetVector(ChannelSignal,new Vector4(1f,1f,0f,0f));
        // Present black before the desktop replaces the game window.
        yield return null;
        yield return new WaitForSecondsRealtime(.095f);
        CompleteQuit();
    }

    public void Close()
    {
        if(!IsOpen || closing || scratchingTitle || channelBusy || (UseSlots && atTitle) || !CheckpointOptions()) return;
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        EndStartupBackdropMatch();
        closing=true; exitConfirm.SetActive(false);
        EventSystem.current?.SetSelectedGameObject(null);
        StartSlide(false);
    }
    private void Back()
    {
        if (scratchingTitle || channelBusy) return;
        if(exitConfirm.activeSelf) { DismissConfirmation(); return; }
        if (slotView?.IsVisible == true)
        {
            if (!slotView.TryDismissDelete())
            {
                ScratchIntroAudio.GetOrCreate().ChoiceClick();
                ChangeChannel(ShowTitle);
            }
            return;
        }
        if(atTitle && optionsPage.activeSelf) { OpenTitleFromOptions(); return; }
        if(waitingAtStartup || (UseSlots && atTitle)) { ChangeChannel(AskExit); return; }
        Close();
    }
    private void ShowTitle()
    {
        if (scratchingTitle) return;
        crt.SuppressForMainMenu = true;
        ResetTitleFoils();
        slotView?.Hide();
        atTitle=true; optionsPage.SetActive(false); titlePage.SetActive(true);
        exitConfirm.SetActive(false); Refresh();
        if (newGameButton != null)
            EventSystem.current?.SetSelectedGameObject(newGameButton.gameObject);
    }
    private void ShowOptions()
    {
        if (scratchingTitle) return;
        slotView?.Hide();
        crt.SuppressForMainMenu = false;
        closeButton.gameObject.SetActive(false);
        titlePage.SetActive(false); optionsPage.SetActive(true); Refresh();
        EventSystem.current?.SetSelectedGameObject(mainMenuButton.gameObject);
    }
    private void ResetTitleFoils()
    {
        if (animatedFoil != null) animatedFoil.SetFloat(ScratchProgress,0f);
        if (animatedResumeFoil != null) animatedResumeFoil.SetFloat(ScratchProgress,0f);
        if (animatedOptionsFoil != null) animatedOptionsFoil.SetFloat(ScratchProgress,0f);
        if (animatedExitFoil != null) animatedExitFoil.SetFloat(ScratchProgress,0f);
    }

    private bool CanSoundOptions() => IsOpen && !closing && !channelBusy && !scratchingTitle &&
        optionsPage.activeInHierarchy && !exitConfirm.activeInHierarchy;

    private bool CanSoundConfirmation() => IsOpen && !closing && !channelBusy &&
        exitConfirm.activeInHierarchy;

    private void ClickExitFromOptions()
    {
        if (!CanSoundOptions()) return;
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        AskExit();
    }

    private void AskExit() => OpenConfirmation(false);
    private void OpenConfirmation(bool replace)
    {
        if (scratchingTitle) return;
        confirmingNewGame=replace;
        Refresh();
        exitConfirm.SetActive(true); exitConfirm.transform.SetAsLastSibling();
        EventSystem.current?.SetSelectedGameObject(cancelExitButton.gameObject);
    }

    private void DismissConfirmation()
    {
        if (channelBusy) return;
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        var focus=confirmingNewGame ? newGameButton : titlePage.activeSelf ? titleExitButton : exitButton;
        confirmingNewGame=false;
        exitConfirm.SetActive(false);
        ResetTitleFoils();
        Refresh();
        EventSystem.current?.SetSelectedGameObject(focus.gameObject);
    }

    private void ConfirmDialog()
    {
        if (!exitConfirm.activeSelf || channelBusy) return;
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        if (!confirmingNewGame) { Quit(); return; }
        ChangeChannel(() =>
        {
            confirmingNewGame=false;
            exitConfirm.SetActive(false);
            LaunchClassico(true);
        });
    }
    private void Quit()
    {
        if (channelBusy || closing || !CheckpointOptions()) return;
        Save();
        ScratchIntroAudio.GetOrCreate().PowerOff();
        if (!PrepareChannelVeil()) { channelBusy=true; StartCoroutine(QuitAfterSound()); return; }
        channelBusy = true;
        curtainGroup.interactable = false;
        Cursor.visible = false;
        EventSystem.current?.SetSelectedGameObject(null);
        StartCoroutine(PowerDown());
    }

    private IEnumerator QuitAfterSound()
    {
        yield return new WaitForSecondsRealtime(.55f);
        CompleteQuit();
    }

    private void CompleteQuit()
    {
#if UNITY_EDITOR
        if (quitForChannelQA != null) { quitForChannelQA(); return; }
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    public void Cycle(int row,int direction)
    {
        if(!IsOpen || closing || channelBusy || exitConfirm.activeSelf || row<0 || row>3 || direction==0) return;
        switch(row)
        {
            case 0:
                int count=ResolutionCount;
                resolution=(resolution+direction+count)%count;
                Write("ResolutionIndex",resolution); Write("DisplayConfigured",1); ApplyDisplay(); break;
            case 1:
                crtIndex=NearestCRT();
                crtIndex=(crtIndex+direction+CRTLevels.Length)%CRTLevels.Length;
                crt.SetStrengthPercent(CRTLevels[crtIndex]); break;
            case 2:
                fullscreen=!fullscreen; Write("Fullscreen",fullscreen?1:0);
                Write("DisplayConfigured",1); ApplyDisplay(); break;
            case 3:
                language=1-language; EnglishSelected=language==1; Write("Language",language);
                ApplyGameLanguage();
                LanguageChanged?.Invoke(); break;
        }
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        Save(); Refresh();
    }
    private int NearestCRT()
    {
        int best=0;
        for(int i=1;i<CRTLevels.Length;i++)
            if(Mathf.Abs(CRTLevels[i]-crt.StrengthPercent)<Mathf.Abs(CRTLevels[best]-crt.StrengthPercent)) best=i;
        return best;
    }
    private void ApplyDisplay()
    {
        if(IsQA) return;
#if !UNITY_EDITOR && !UNITY_WEBGL
        var r=SelectedResolution;
        Screen.SetResolution(r.x,r.y,fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
#elif UNITY_WEBGL && !UNITY_EDITOR
        Screen.fullScreen=fullscreen;
#endif
    }
    public void SetVolume(int index,int value)
    {
        if(channelBusy || index<0 || index>=volume.Length) return;
        volume[index]=Mathf.Clamp(value,0,100);
        Write("Volume"+index,volume[index]);
        if(!IsQA) ApplyAudio();
        Refresh();
    }
    internal static void ApplySavedAudio() => ApplyAudioGains(Read("Volume0",100),Read("Volume1",100),Read("Volume2",100));
    private void ApplyAudio() => ApplyAudioGains(volume[0],volume[1],volume[2]);
    private static void ApplyAudioGains(int master, int music, int effects)
    {
        AudioListener.volume = Mathf.Clamp01(master / 100f);
        MusicGain = Mathf.Clamp01(music / 100f);
        SfxGain = Mathf.Clamp01(effects / 100f);
        AudioSettingsChanged?.Invoke();
    }
    private void ApplyGameLanguage()
    {
        ScratchLocalization.ApplyScene(transform,overlay.transform,EnglishSelected);
        // Skill detail panels position their text using measured widths. Reflow
        // existing labels after the language change, without changing progression.
        var skillUi=GetComponentInChildren<ScratchSkillTreeUI>(true);
        if(skillUi!=null)skillUi.Refresh();
    }

    private void Refresh()
    {
        bool en=EnglishSelected;
        if (newGameLabel != null) newGameLabel.text = en ? "NEW GAME" : "NUOVA PARTITA";
        for(int i=0;i<labels.Length && i<Italian.Length;i++)
            if(labels[i]!=null) labels[i].text=(en?English:Italian)[i];
        // Only reposition existing scene-authored title groups; no UI is constructed at runtime.
        foreach(int section in new[]{1,5,9})
            if(section<labels.Length && labels[section]!=null) CenterSectionTitle(labels[section]);
        if (newGameButton != null)
        {
            labels[13].text = en ? "CONTINUE" : "CONTINUA";
            labels[14].text = en ? "OPTIONS" : "OPZIONI";
            labels[15].text = en ? "EXIT" : "ESCI";
            if (UseSlots)
            {
                if (titlePage.activeSelf)
                    resumeButton.interactable=System.Array.Exists(titleGame.ReadSlotList(),slot=>slot.CanContinue);
                newGameButton.interactable=true;
            }
            else
            {
                resumeButton.interactable=HasRun || (titleGame != null && titleGame.TicketActive);
                newGameButton.interactable=titleGame != null && titleGame.CanStartFromTitle;
            }
            labels[13].color=resumeButton.interactable ? newGameLabel.color : new Color(.41f,.39f,.35f);
            var nav=newGameButton.navigation;
            nav.selectOnRight=resumeButton.interactable ? resumeButton : titleOptionsButton;
            newGameButton.navigation=nav;
            var exitNav=titleExitButton.navigation;
            exitNav.selectOnUp=resumeButton.interactable ? resumeButton : newGameButton;
            titleExitButton.navigation=exitNav;
        }
        if (confirmingNewGame)
        {
            labels[16].text=en ? "REPLACE THE SAVED\nGAME?" : "SOSTITUIRE LA PARTITA\nSALVATA?";
            labels[18].text=en ? "NEW GAME" : "NUOVA PARTITA";
        }
        var r=SelectedResolution;
        values[0].text=r.x+" x "+r.y;
        crtIndex=NearestCRT();
        values[1].text=CRTLevels[crtIndex]==crt.StrengthPercent?(crtIndex==0?"OFF":crtIndex==1?"SOFT":"RETRO"):crt.StrengthPercent+"%";
        values[2].text=fullscreen?(en?"YES":"SÌ"):(en?"NO":"NO");
        values[3].text=en?"ENGLISH":"ITALIANO";
        for(int i=0;i<volume.Length;i++) volumeValues[i].text=volume[i]+"%";
    }
    public static void CenterSectionTitle(TMP_Text title)
    {
        if(title==null || !(title.transform.parent is RectTransform lockup) ||
            lockup.name!="SectionLockup" || !(lockup.parent is RectTransform panel))return;
        // GetPreferredValues works for inactive authored objects too, including the editor bake.
        float textWidth=Mathf.Ceil(title.GetPreferredValues(title.text).x)+2f;
        const float badgeLeft=4f, titleLeft=84f;
        float width=titleLeft+textWidth;
        var textRect=title.rectTransform;
        textRect.sizeDelta=new Vector2(textWidth,textRect.sizeDelta.y);
        lockup.sizeDelta=new Vector2(width,80f);
        lockup.anchoredPosition=new Vector2((panel.rect.width-(width-badgeLeft))*.5f-badgeLeft,-19f);
    }

    private bool CheckpointOptions()
    {
        if (!UseSlots || !optionsPage.activeSelf) return true;
        Save(); // Options remain global and are never rolled back with a slot.
        return titleGame.SaveOnOptionsExit();
    }

    private void OpenTitleFromOptions()
    {
        if (channelBusy || closing || !CheckpointOptions()) return;
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        ChangeChannel(ShowTitle);
    }

    private void ShowSlots(bool create)
    {
        if (!UseSlots) return;
        titlePage.SetActive(false);
        optionsPage.SetActive(false);
        slotView.Show(create);
    }

    internal void NavigateBack() => Back();
    internal void ReportSaveFailure() => slotView?.Warn();

    internal void SelectSaveSlot(int number,bool create,Material foil)
    {
        if (!UseSlots || !slotView.IsVisible || channelBusy || scratchingTitle || closing) return;
        StartCoroutine(ScratchAndEnter(foil,()=>
        {
            if (!titleGame.EnterSlot(number,create)) { slotView.RefreshSlots(); return; }
            slotView.Hide();
            LeaveForGameplay();
        }));
    }

    internal void PrepareFinaleActions()
    {
        if (slotView == null) return;
        crt.SuppressForMainMenu = true;
        slotView.PresentFinale();
    }
    internal void ContinueFromFinale()
    {
        if (channelBusy) return;
        crt.SuppressForMainMenu = false;
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        titleGame.ResumeAfterFinale();
    }
    internal void MainMenuFromFinale()
    {
        if (channelBusy || IsOpen) return;
        var audio = ScratchIntroAudio.GetOrCreate();
        audio.ChoiceClick();
        audio.MenuChannel();
        titleGame.ResumeAfterFinale();
        ShowStartupTitle();
    }
    internal void QuitFromFinale()
    {
        if (channelBusy || IsOpen) return;
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        // The saved finale stays under the power-off veil until the window closes.
        overlay.transform.SetAsLastSibling();
        overlay.SetActive(true);
        optionsPage.SetActive(false);
        titlePage.SetActive(false);
        exitConfirm.SetActive(false);
        curtain.gameObject.SetActive(false);
        Quit();
    }

    private void OnDestroy()
    {
        optionEntryHovers.Clear();
        if(ownsPause) Time.timeScale=oldTimeScale;
        if (animatedFoil != null) Destroy(animatedFoil);
        if (animatedResumeFoil != null) Destroy(animatedResumeFoil);
        if (animatedOptionsFoil != null) Destroy(animatedOptionsFoil);
        if (animatedExitFoil != null) Destroy(animatedExitFoil);
        if (channelMaterial != null) Destroy(channelMaterial);
        if (crt != null) crt.SuppressForMainMenu = false;
        IsOpen=false;
    }
}
