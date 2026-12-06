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
    [SerializeField] private Button closeButton, mainMenuButton, exitButton, resumeButton, titleOptionsButton, titleExitButton, cancelExitButton, confirmExitButton;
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
    private int resolution, crtIndex, language;
    private bool fullscreen, atTitle, closing, ownsPause;
    private float oldTimeScale = 1f;
    private Coroutine motion;
    private Coroutine startupBackdropMatch;
    private Image curtainBackdrop;
    private Color curtainTint;
    private RectTransform startupBrand;
    private Vector2 authoredBrandPosition, startupBrandOffset;
    private Vector3 authoredBrandScale;
    private float startupBrandRatio = 1f;
    private Graphic[] startupContinueGraphics, startupOptionsGraphics, startupExitGraphics;
    private readonly int[] volume = {100,100,100};
    public static float MusicGain { get; private set; } = 1f;
    public static float SfxGain { get; private set; } = 1f;
    public static bool IsOpen { get; private set; }
    public static bool EnglishSelected { get; private set; }
    public static event System.Action LanguageChanged;
    public static event System.Action AudioSettingsChanged;
    private static bool startupTitleRequested;
    private static Vector2 previousBrandCenter;
    private static float previousBrandHeight;

    internal static void RequestStartupTitle(Vector2 viewportCenter, float viewportHeight)
    {
        startupTitleRequested = true;
        previousBrandCenter = viewportCenter;
        previousBrandHeight = viewportHeight;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStartupTitle()
    {
        startupTitleRequested = false;
        previousBrandCenter = Vector2.zero;
        previousBrandHeight = 0f;
    }

    public bool ShowingTitle => atTitle && IsOpen;
    public int LanguageIndex => language;
    public int GetVolume(int i) => volume[i];
    private static bool IsQA
    {
        get {
#if UNITY_EDITOR
            return ScratchGameFeelPrefs.Active;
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
        curtain.TryGetComponent(out curtainBackdrop);
        if (curtainBackdrop != null) curtainTint = curtainBackdrop.color;
        if (titlePage != null && titlePage.transform.Find("Brand") is RectTransform brand)
        {
            startupBrand = brand;
            authoredBrandPosition = brand.anchoredPosition;
            authoredBrandScale = brand.localScale;
        }
        startupContinueGraphics = resumeButton.GetComponentsInChildren<Graphic>(true);
        startupOptionsGraphics = titleOptionsButton.GetComponentsInChildren<Graphic>(true);
        startupExitGraphics = titleExitButton.GetComponentsInChildren<Graphic>(true);
        overlay.SetActive(false);
        foreach (var b in openButtons) b.onClick.AddListener(Open);
        for (int i=0;i<previousButtons.Length;i++)
        {
            int row=i; previousButtons[i].onClick.AddListener(()=>Cycle(row,-1));
            nextButtons[i].onClick.AddListener(()=>Cycle(row,1));
        }
        closeButton.onClick.AddListener(Back);
        mainMenuButton.onClick.AddListener(ShowTitle);
        exitButton.onClick.AddListener(AskExit);
        resumeButton.onClick.AddListener(Close);
        titleOptionsButton.onClick.AddListener(ShowOptions);
        titleExitButton.onClick.AddListener(AskExit);
        cancelExitButton.onClick.AddListener(()=>exitConfirm.SetActive(false));
        confirmExitButton.onClick.AddListener(Quit);
        resolution=Mathf.Clamp(Read("ResolutionIndex",NearestResolution()),0,Resolutions.Length-1);
        fullscreen=Read("Fullscreen",Screen.fullScreen?1:0)!=0;
        language=Mathf.Clamp(Read("Language",0),0,1);
        EnglishSelected=language==1;
        for(int i=0;i<volume.Length;i++)
        {
            int row=i;
            volume[i]=Mathf.Clamp(Read("Volume"+i,100),0,100);
            volumeSliders[i].SetValueWithoutNotify(volume[i]);
            volumeSliders[i].onValueChanged.AddListener(v=>SetVolume(row,Mathf.RoundToInt(v)));
        }
        if(!IsQA) ApplyAudio();
        Refresh();
    }
    private void Start()
    {
        if (!IsQA && Read("DisplayConfigured",0)!=0) ApplyDisplay();
        ApplyGameLanguage();
        Refresh();
        if (startupTitleRequested)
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
        curtainGroup.interactable=true;
        Cursor.visible=true;
        ShowTitle();
        CacheBrandHandoff();
        startupBackdropMatch = StartCoroutine(MatchStartupBackdrop());
        EventSystem.current?.SetSelectedGameObject(null);
    }

    private void CacheBrandHandoff()
    {
        startupBrandOffset = Vector2.zero;
        startupBrandRatio = 1f;
        if (startupBrand == null || previousBrandHeight <= 0f || !(startupBrand.parent is RectTransform parent))
            return;
        Canvas.ForceUpdateCanvases();
        Vector2 arrival = Vector2.Scale(previousBrandCenter,new Vector2(Screen.width,Screen.height));
        var canvas = startupBrand.GetComponentInParent<Canvas>().rootCanvas;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 localCenter = (Vector2)parent.InverseTransformPoint(startupBrand.TransformPoint(startupBrand.rect.center));
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,arrival,uiCamera,out Vector2 previous))
            startupBrandOffset = previous-localCenter;
        float authoredHeight = Mathf.Abs(RectTransformUtility.WorldToScreenPoint(uiCamera,
            startupBrand.TransformPoint(new Vector3(0,startupBrand.rect.yMax,0))).y -
            RectTransformUtility.WorldToScreenPoint(uiCamera,
            startupBrand.TransformPoint(new Vector3(0,startupBrand.rect.yMin,0))).y);
        startupBrandRatio = Mathf.Clamp(Screen.height*previousBrandHeight/Mathf.Max(1f,authoredHeight),.4f,2f);
    }

    private IEnumerator MatchStartupBackdrop()
    {
        const float Duration = .42f;
        for (float elapsed = 0f; elapsed < Duration; elapsed += Time.unscaledDeltaTime)
        {
            ApplyStartupFrame(Mathf.Clamp01(elapsed / Duration));
            yield return null;
        }
        ApplyStartupFrame(1f);
        startupBackdropMatch = null;
    }

    private void ApplyStartupFrame(float time)
    {
        float ease = time * time * (3f - 2f * time);
        if (curtainBackdrop != null)
        {
            float gain = Mathf.Lerp(.77f, 1f, ease);
            curtainBackdrop.color = new Color(curtainTint.r * gain, curtainTint.g * gain,
                curtainTint.b * gain, curtainTint.a);
        }
        if (startupBrand != null)
        {
            startupBrand.localScale = authoredBrandScale * Mathf.Lerp(startupBrandRatio,1f,ease);
            // The authored Brand rectangle is top-left pivoted, so scaling also shifts its centre.
            Vector2 correction = (Vector2)Vector3.Scale(startupBrand.rect.center,authoredBrandScale-startupBrand.localScale);
            startupBrand.anchoredPosition = authoredBrandPosition + startupBrandOffset * (1f-ease) + correction;
        }
        SetStartupOpacity(startupContinueGraphics, Mathf.SmoothStep(0f,1f,time));
        SetStartupOpacity(startupOptionsGraphics, Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.08f,1f,time)));
        SetStartupOpacity(startupExitGraphics, Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.16f,1f,time)));
    }

    private static void SetStartupOpacity(Graphic[] graphics, float alpha)
    {
        foreach (var graphic in graphics)
            graphic.canvasRenderer.SetAlpha(alpha);
    }

    private void EndStartupBackdropMatch()
    {
        if (startupBackdropMatch == null) return;
        StopCoroutine(startupBackdropMatch);
        startupBackdropMatch = null;
        ApplyStartupFrame(1f);
    }

    private int NearestResolution()
    {
        int best=0;
        for(int i=1;i<Resolutions.Length;i++)
            if(Mathf.Abs(Resolutions[i].x-Screen.width)<Mathf.Abs(Resolutions[best].x-Screen.width)) best=i;
        return best;
    }
    private void Update()
    {
        if (IsOpen && !closing && Input.GetKeyDown(KeyCode.Escape)) Back();
    }
    public void Open()
    {
        if (!enabled || IsOpen) return;
        atTitle=false; closing=false; IsOpen=true;
        oldTimeScale=Time.timeScale; ownsPause=true; Time.timeScale=0f;
        overlay.transform.SetAsLastSibling(); overlay.SetActive(true);
        optionsPage.SetActive(true); titlePage.SetActive(false); exitConfirm.SetActive(false);
        Refresh();
        StartSlide(true);
        EventSystem.current?.SetSelectedGameObject(null);
    }
    private void StartSlide(bool opening)
    {
        if(motion!=null) StopCoroutine(motion);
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
        else
        {
            overlay.SetActive(false); curtain.anchoredPosition=Vector2.zero;
            if(ownsPause) Time.timeScale=oldTimeScale;
            ownsPause=false; IsOpen=false; closing=false; atTitle=false;
            Save();
        }
    }
    public void Close()
    {
        if(!IsOpen || closing) return;
        EndStartupBackdropMatch();
        closing=true; exitConfirm.SetActive(false);
        EventSystem.current?.SetSelectedGameObject(null);
        StartSlide(false);
    }
    private void Back()
    {
        if(exitConfirm.activeSelf) { exitConfirm.SetActive(false); return; }
        if(atTitle && optionsPage.activeSelf) { ShowTitle(); return; }
        Close();
    }
    private void ShowTitle()
    {
        atTitle=true; optionsPage.SetActive(false); titlePage.SetActive(true);
        exitConfirm.SetActive(false); Refresh();
    }
    private void ShowOptions()
    {
        titlePage.SetActive(false); optionsPage.SetActive(true); Refresh();
    }
    private void AskExit() { exitConfirm.SetActive(true); exitConfirm.transform.SetAsLastSibling(); }
    private void Quit()
    {
        Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    public void Cycle(int row,int direction)
    {
        if(!IsOpen || closing || exitConfirm.activeSelf) return;
        switch(row)
        {
            case 0:
                resolution=(resolution+direction+Resolutions.Length)%Resolutions.Length;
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
        var r=Resolutions[resolution];
        Screen.SetResolution(r.x,r.y,fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
#elif UNITY_WEBGL && !UNITY_EDITOR
        Screen.fullScreen=fullscreen;
#endif
    }
    public void SetVolume(int index,int value)
    {
        if(index<0||index>=volume.Length) return;
        volume[index]=Mathf.Clamp(value,0,100);
        Write("Volume"+index,volume[index]);
        if(!IsQA) ApplyAudio();
        Refresh();
    }
    private void ApplyAudio()
    {
        AudioListener.volume=volume[0]/100f;
        MusicGain=volume[1]/100f; SfxGain=volume[2]/100f;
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
        for(int i=0;i<labels.Length && i<Italian.Length;i++)
            if(labels[i]!=null) labels[i].text=(en?English:Italian)[i];
        // Only reposition existing scene-authored title groups; no UI is constructed at runtime.
        foreach(int section in new[]{1,5,9})
            if(section<labels.Length && labels[section]!=null) CenterSectionTitle(labels[section]);
        var r=Resolutions[resolution];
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

    private void OnDestroy()
    {
        if(ownsPause) Time.timeScale=oldTimeScale;
        IsOpen=false;
    }
}
