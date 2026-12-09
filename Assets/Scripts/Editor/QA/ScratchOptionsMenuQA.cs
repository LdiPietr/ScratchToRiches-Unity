#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
internal static partial class ScratchOptionsMenuQA
{
    private const string Pending="STR.OptionsQA.Pending", Started="STR.OptionsQA.Started";
    private const string RestoreReload="STR.OptionsQA.RestoreReload", ReloadEnabled="STR.OptionsQA.ReloadEnabled",
        ReloadOptions="STR.OptionsQA.ReloadOptions";
    private const string ScenePath="Assets/Scenes/ScratchToRiches.unity";
    private static bool running, previousBackground;
    private static double deadline;
    private static string folder;
    private static int passed,failed;
    private static readonly List<string> Rows=new List<string>();
    static ScratchOptionsMenuQA()
    {
        EditorApplication.update+=Tick;
        EditorApplication.playModeStateChanged+=change=>{
            if(change==PlayModeStateChange.ExitingPlayMode && running) Finish("Interrupted",false);
            if(change==PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Pending,false))
            {
                ScratchGameFeelPrefs.End();
                SessionState.SetBool(Pending,false); SessionState.SetBool(Started,false);
                RestorePlayModeSettings();
            }
        };
    }

    [MenuItem("Tools/Scratch to Riches/QA completo - multilingue e pulizia")]
    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Options QA: stop Play Mode, then launch the command again."); return;
        }
        if(ScratchAutoplayWindow.AnyTestRunning || ScratchManualTelemetry.IsRecording)
        {
            Debug.LogError("Options QA: autoplay or manual recording is active. Stop it first."); return;
        }
        // Interrupted tests may leave a SessionState flag behind in Edit Mode.
        // Never clear a possibly active profile without explicit confirmation.
        if(ScratchGameFeelPrefs.Active || SessionState.GetBool(Pending,false) ||
           SessionState.GetBool("STR.CRTQA.Pending",false))
        {
            if(!EditorUtility.DisplayDialog("Options QA",
                "A previous QA profile is still marked active in Edit Mode. If all tests have stopped, reset only the temporary QA flags and continue? Real saves are not changed.",
                "Reset temporary QA","Cancel"))
            {
                Debug.LogWarning("Options QA: temporary QA profile is still active."); return;
            }
            ScratchGameFeelPrefs.End();
            SessionState.SetBool(Pending,false); SessionState.SetBool(Started,false);
            SessionState.SetBool("STR.CRTQA.Pending",false); SessionState.SetBool("STR.CRTQA.Started",false);
            SessionState.SetBool("STR.GameFeelQA.Launched",false); SessionState.SetBool("STR.GameFeelQA.SkillTree",false);
            RestorePlayModeSettings();
        }
        if(SceneManager.GetActiveScene().path!=ScenePath || SceneManager.GetActiveScene().isDirty ||
           SceneManager.sceneCount!=1)
        {
            // Standard Unity confirmation preserves unsaved user work; never silently discard it.
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("Options QA: scene preparation cancelled."); return;
            }
            if(SceneManager.GetActiveScene().path!=ScenePath || SceneManager.sceneCount!=1)
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            if(SceneManager.GetActiveScene().isDirty)
            {
                Debug.LogError("Options QA: ScratchToRiches still has unsaved changes. Save it before baking."); return;
            }
        }
        // Explicit editor command: no scene generation or asset creation in Play Mode.
        var authored=ScratchOptionsMenuBaker.FindAuthoredController(SceneManager.GetActiveScene());
        if(!ScratchOptionsMenuBaker.ValidateAuthored(authored,out string reason))
        {
            Debug.Log("Options QA: baking scene ("+reason+").");
            if(!ScratchOptionsMenuBaker.TryBake())
            {
                Debug.LogError("Options QA: bake failed: "+ScratchOptionsMenuBaker.LastError);return;
            }
        }
        // Unity layout/Undo callbacks can dirty the scene just after the editor bake.
        // Defer validation until the next editor tick, then save only if needed.
        EditorApplication.delayCall-=LaunchAfterBake;
        EditorApplication.delayCall+=LaunchAfterBake;
    }
    private static void LaunchAfterBake()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=ScenePath)
        {
            Debug.LogError("Options QA: scene changed during bake.");return;
        }
        var authored=ScratchOptionsMenuBaker.FindAuthoredController(scene);
        if(!ScratchOptionsMenuBaker.ValidateAuthored(authored,out string reason))
        {
            Debug.LogError("Options QA: authored validation failed: "+reason);return;
        }
        if(scene.isDirty && !EditorSceneManager.SaveScene(scene))
        {
            Debug.LogError("Options QA: cannot save baked scene "+scene.path);return;
        }
        Debug.Log("Options QA: authored scene and references validated; entering Play Mode.");
        // QA requires a clean scene and fresh statics even when Fast Enter Play Mode is enabled.
        // Restore the user's exact previous configuration on return to Edit Mode.
        SessionState.SetBool(ReloadEnabled,EditorSettings.enterPlayModeOptionsEnabled);
        SessionState.SetInt(ReloadOptions,(int)EditorSettings.enterPlayModeOptions);
        SessionState.SetBool(RestoreReload,true);
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.None;
        EditorSettings.enterPlayModeOptionsEnabled=false;
        try
        {
            ScratchGameFeelPrefs.Begin();
            SessionState.SetBool(Pending,true); SessionState.SetBool(Started,false);
            EditorApplication.EnterPlaymode();
        }
        catch
        {
            ScratchGameFeelPrefs.End();
            SessionState.SetBool(Pending,false); SessionState.SetBool(Started,false);
            RestorePlayModeSettings();
            throw;
        }
    }
    private static void RestorePlayModeSettings()
    {
        if(!SessionState.GetBool(RestoreReload,false))return;
        EditorSettings.enterPlayModeOptions=(EnterPlayModeOptions)SessionState.GetInt(ReloadOptions,0);
        EditorSettings.enterPlayModeOptionsEnabled=SessionState.GetBool(ReloadEnabled,false);
        SessionState.SetBool(RestoreReload,false);
    }
    private static void Tick()
    {
        if(!SessionState.GetBool(Pending,false)||!EditorApplication.isPlaying) return;
        if(running) { if(EditorApplication.timeSinceStartup>deadline)Finish("Timeout"); return; }
        if(SessionState.GetBool(Started,false))return;
        SessionState.SetBool(Started,true);
        folder=Path.Combine(Application.persistentDataPath,"CombinedQA",
            DateTime.Now.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,6));
        Directory.CreateDirectory(folder);
        Rows.Clear(); Rows.Add("check;status;detail"); passed=failed=0;
        previousBackground=Application.runInBackground; Application.runInBackground=true;
        running=true; deadline=EditorApplication.timeSinceStartup+180;
        var menu=UnityEngine.Object.FindAnyObjectByType<ScratchOptionsMenu>();
        if(menu==null){Finish("Missing options controller");return;}
        menu.StartCoroutine(Run(menu));
    }
    private static void Check(string name,bool ok,string detail="")
    {
        if(ok)passed++;else failed++;
        Rows.Add(name+";"+(ok?"PASS":"FAIL")+";"+detail.Replace(';',',').Replace('\n',' '));
    }
    private static IEnumerator WaitFor(Func<bool> condition)
    {
        float until=Time.realtimeSinceStartup+8f;
        while(running&&!condition()&&Time.realtimeSinceStartup<until)yield return null;
    }
    private static IEnumerator Settle(float seconds=.5f)
    {
        float until=Time.realtimeSinceStartup+seconds;
        while(running&&Time.realtimeSinceStartup<until)yield return null;
    }
    private static IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        var tex=ScreenCapture.CaptureScreenshotAsTexture();
        Check("CAPTURE_"+name,tex!=null,tex==null?"":tex.width+"x"+tex.height);
        if(tex!=null)
        {
            File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
        }
    }
    private static Button ButtonNamed(Transform root,string name)
        => root.GetComponentsInChildren<Button>(true).FirstOrDefault(b=>b.name==name);
    private static string TextOf(Transform root,string name)
        => root.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name==name)?.text;
    private static bool RaycastBlocked(Transform root)
    {
        if(EventSystem.current==null)return false;
        var data=new PointerEventData(EventSystem.current){position=new Vector2(Screen.width*.5f,Screen.height*.5f)};
        var results=new List<RaycastResult>(); EventSystem.current.RaycastAll(data,results);
        return results.Count>0 && results[0].gameObject.transform.IsChildOf(root);
    }
    private static IEnumerator OpenFrom(Button button,ScratchOptionsMenu menu,Transform root,string stage)
    {
        Check(stage+"_MENU_BUTTON",button!=null&&button.gameObject.activeInHierarchy&&button.interactable);
        if(button==null||!button.gameObject.activeInHierarchy)yield break;
        button.onClick.Invoke();
        yield return Settle();
        Check(stage+"_OPEN",ScratchOptionsMenu.IsOpen&&root.gameObject.activeInHierarchy);
        Check(stage+"_CLOSE_BUTTON_VISIBLE",ButtonNamed(root,"CloseOptions")?.gameObject.activeInHierarchy==true);
        Check(stage+"_PAUSE",Mathf.Approximately(Time.timeScale,0));
        Check(stage+"_RAYCAST",RaycastBlocked(root));
        yield return Capture(stage);
    }
    private static IEnumerator Close(ScratchOptionsMenu menu,Transform root,string stage)
    {
        var close=ButtonNamed(root,"CloseOptions");
        // On the interim title page, its own Continue button resumes the game.
        if(close!=null&&close.gameObject.activeInHierarchy) close.onClick.Invoke();
        else menu.Close();
        yield return Settle();
        Check(stage+"_CLOSE",!ScratchOptionsMenu.IsOpen&&!root.gameObject.activeSelf&&Mathf.Approximately(Time.timeScale,1f));
    }
    private static IEnumerator Run(ScratchOptionsMenu menu)
    {
        yield return null;
        var root=menu.transform.Find("OptionsOverlay");
        var flow=menu.GetComponent<ScratchFlowPresentation>();
        var game=menu.GetComponent<ScratchGameManager>();
        var crt=UnityEngine.Object.FindAnyObjectByType<ScratchCRTController>();
        Check("AUTHORED_ROOT",root!=null&&!root.gameObject.activeSelf);
        if(root==null||flow==null||game==null||crt==null){Finish("Missing references");yield break;}
        CheckCleanScene(menu,crt);
        CheckSkillCopy();
        var frames=menu.GetComponentsInChildren<Button>(true).Where(b=>b.name=="MenuFrame").ToArray();
        var header=frames.FirstOrDefault(b=>b.transform.parent.name=="VintageHeader");
        var shop=frames.FirstOrDefault(b=>b!=header);
        Check("TWO_MENU_FRAMES",frames.Length==2&&header!=null&&shop!=null);
        Check("NATIVE_SLIDERS",root.GetComponentsInChildren<Slider>(true).Length==3);
        var page=root.Find("OptionsCurtain/OptionsPage");
        var logoImage=page==null?null:page.Find("OptionsV4_Logo")?.GetComponent<Image>();
        var sourceLogo=menu.GetComponentsInChildren<Image>(true).FirstOrDefault(i=>i.name=="SkillShopLogo");
        Check("V2_ORIGINAL_LOGO",logoImage!=null&&sourceLogo!=null&&logoImage.sprite==sourceLogo.sprite);
        var panelNames=new[]{"DisplaySection","AudioSection","GeneralSection"};
        var panels=panelNames.Select(n=>page==null?null:page.Find(n) as RectTransform).ToArray();
        Check("V2_PANEL_GEOMETRY",panels.All(p=>p!=null&&p.sizeDelta==new Vector2(572,740))&&
            panels[1].anchoredPosition.x-panels[0].anchoredPosition.x==620&&
            panels[2].anchoredPosition.x-panels[1].anchoredPosition.x==620);
        Check("V2_SECTION_ART",panels.All(p=>p!=null&&p.Find("SectionLockup/SectionIcon")!=null&&
            p.Find("SectionHeader")?.GetComponent<Image>()?.sprite!=null));
        var arrows=root.GetComponentsInChildren<Button>(true).Where(b=>b.name.StartsWith("Previous_")||b.name.StartsWith("Next_")).ToArray();
        Check("V2_SPRITE_ARROWS",arrows.Length==8&&arrows.All(b=>b.transform.Find("Chevron")?.GetComponent<Image>()?.sprite!=null&&
            b.GetComponentsInChildren<TMP_Text>(true).Length==0));
        Check("V2_ACTION_STYLES",ButtonNamed(root,"MainMenu")?.GetComponent<Image>()?.sprite!=null&&
            ButtonNamed(root,"Exit")?.GetComponent<Image>()?.sprite!=null&&
            ButtonNamed(root,"MainMenu").GetComponent<Image>().sprite!=ButtonNamed(root,"Exit").GetComponent<Image>().sprite);
        Check("V2_SLIDER_ART",root.GetComponentsInChildren<Slider>(true).All(sl=>sl.transform.Find("Recess")!=null&&
            sl.transform.Find("Tick_10")!=null&&sl.fillRect!=null&&sl.fillRect.Find("FillHighlight")!=null));
        var closeMenu=ButtonNamed(root,"CloseOptions");
        var closeIcon=closeMenu==null?null:closeMenu.transform.Find("MenuIcon")?.GetComponent<Image>();
        var originalIcon=header==null?null:header.transform.parent.Find("MenuIcon")?.GetComponent<Image>();
        Check("V3_SHARED_SELECTOR_FRAME",arrows.Length==8&&arrows.All(b=>
            b.transform.parent.name.StartsWith("SelectorFrame_")&&
            b.transform.parent.Find("LeftDivider")!=null&&b.transform.parent.Find("RightDivider")!=null));
        Check("V3_SECTION_LOCKUPS",panels.All(p=>p!=null&&p.Find("SectionLockup") is RectTransform lockup&&
            lockup.sizeDelta.y==80&&
            lockup.Find("SectionIcon/Badge")!=null&&lockup.Find("SectionTitle")!=null));
        var mainText=ButtonNamed(root,"MainMenu")?.GetComponentInChildren<TMP_Text>(true);
        Check("V3_MAIN_MENU_CONTRAST",mainText!=null&&mainText.color.r<.2f&&mainText.color.g<.25f&&mainText.color.b<.25f);
        Check("V3_VISIBLE_SLIDER_TICKS",root.GetComponentsInChildren<Slider>(true).All(sl=>
            sl.transform.Find("Tick_0") is RectTransform tick&&tick.sizeDelta.y>=12&&tick.sizeDelta.x>=4));
        var confirmPanel=root.GetComponentsInChildren<Image>(true).FirstOrDefault(im=>im.name=="ConfirmPanel");
        Check("V3_EXIT_FRAME",confirmPanel!=null&&confirmPanel.sprite!=null&&
            confirmPanel.transform.Find("ConfirmDivider")!=null);
        Check("V4_CONTINUOUS_RIM",arrows.Length==8&&arrows.All(b=>{
            var rim=b.transform.parent.Find("V4_ContinuousRim")?.GetComponent<Image>();
            var rt=(RectTransform)b.transform;
            return rim!=null&&rim.type==Image.Type.Sliced&&!rim.fillCenter&&!rim.raycastTarget&&
                rim.transform.GetSiblingIndex()==rim.transform.parent.childCount-1&&
                rt.anchoredPosition.y==-8&&rt.sizeDelta.y==58;
        }));
        Check("V4_ARROW_SIZE",arrows.Length==8&&arrows.All(b=>
            b.transform.Find("Chevron") is RectTransform arrow&&arrow.sizeDelta==new Vector2(40,40)));
        Check("V4_COLUMN_CONTRAST",panels.All(p=>p!=null&&new[]{"Top","Bottom","Left","Right"}.All(side=>
            p.Find("V4_ColumnEdge"+side)?.GetComponent<Image>()?.color.r>=.6f)));
        Check("HAMBURGER_ART_MATCH",closeMenu!=null&&header!=null&&closeIcon!=null&&originalIcon!=null&&
            closeMenu.GetComponent<Image>().sprite==header.GetComponent<Image>().sprite&&
            closeIcon.sprite==originalIcon.sprite&&
            ((RectTransform)closeMenu.transform).sizeDelta==((RectTransform)header.transform).sizeDelta&&
            ((RectTransform)closeIcon.transform).sizeDelta==((RectTransform)originalIcon.transform).sizeDelta&&
            !closeIcon.raycastTarget);
        yield return WaitFor(()=>flow.CanShowTicketChoices);
        Check("SELECTION_READY",flow.CanShowTicketChoices);
        if(!flow.CanShowTicketChoices||header==null){Finish("Selection unavailable");yield break;}
        Check("L10N_INITIAL_IT",!ScratchLocalization.English&&menu.LanguageIndex==0);
        Check("L10N_SELECTION_IT",HasVisibleText(menu.transform,"SCEGLI IL TUO BIGLIETTO")&&HasVisibleText(menu.transform,"Gratis"));
        yield return Capture("selection_it");
        yield return OpenFrom(header,menu,root,"selection_options_it");
        if(!ScratchOptionsMenu.IsOpen){Finish("Options did not open");yield break;}
        Check("CRT_DEFAULT",crt.StrengthPercent==82);
        var nextCrt=ButtonNamed(root,"Next_1");
        if(nextCrt==null){Finish("Missing CRT selector");yield break;}
        nextCrt.onClick.Invoke(); Check("CRT_OFF",crt.StrengthPercent==0);
        nextCrt.onClick.Invoke(); Check("CRT_SOFT",crt.StrengthPercent==50);
        nextCrt.onClick.Invoke(); Check("CRT_RETRO",crt.StrengthPercent==82);
        var nextRes=ButtonNamed(root,"Next_0");
        var oldResolution=TextOf(root,"Value_0");
        nextRes?.onClick.Invoke();
        Check("RESOLUTION_SELECTOR",nextRes!=null&&TextOf(root,"Value_0")!=oldResolution);
        var nextFull=ButtonNamed(root,"Next_2");
        var oldFull=TextOf(root,"Value_2");
        nextFull?.onClick.Invoke(); Check("FULLSCREEN_SELECTOR",nextFull!=null&&TextOf(root,"Value_2")!=oldFull);
        Check("V3_FULLSCREEN_ACCENT",oldFull=="SÌ"||TextOf(root,"Value_2")=="SÌ");
        CheckSectionCentering(root,"V4_CENTER_IT");
        var nextLang=ButtonNamed(root,"Next_3");
        nextLang?.onClick.Invoke();
        Check("LANGUAGE_EN",menu.LanguageIndex==1&&TextOf(root,"OptionsTitle")=="OPTIONS");
        var sliders=root.GetComponentsInChildren<Slider>(true).OrderBy(s=>s.name).ToArray();
        if(sliders.Length==3)
        {
            for(int i=0;i<3;i++)
            {
                int value=72-i*19;
                sliders[i].value=value;
                Check("VOLUME_"+i,menu.GetVolume(i)==value&&TextOf(root,"VolumeValue_"+i)==value+"%");
            }
        }
        Check("QA_PREFS",ScratchGameFeelPrefs.GetInt("STR_Options_Volume0",-1)==72&&
            ScratchGameFeelPrefs.GetInt("STR_Options_Language",-1)==1);
        Canvas.ForceUpdateCanvases();
        var visibleTexts=root.GetComponentsInChildren<TMP_Text>(false);
        foreach(var t in visibleTexts)t.ForceMeshUpdate();
        var overflow=visibleTexts.Where(t=>t.isTextOverflowing ||
            t.preferredWidth>t.rectTransform.rect.width+2f).Select(t=>t.name+":"+t.text).ToArray();
        Check("V2_EN_TEXT_FIT",overflow.Length==0,string.Join("|",overflow));
        CheckSectionCentering(root,"V4_CENTER_EN");
        yield return Capture("selection_options_en");
        yield return Close(menu,root,"selection_en");
        Check("L10N_SELECTION_EN",ScratchLocalization.English&&HasVisibleText(menu.transform,"CHOOSE YOUR TICKET")&&
            HasVisibleText(menu.transform,"Free"));
        CheckEnglishFit(menu.transform,"selection");
        yield return Capture("selection_en");
        header.onClick.Invoke(); yield return Settle();
        Check("L10N_SELECTION_REOPEN",ScratchOptionsMenu.IsOpen&&menu.LanguageIndex==1);
        ButtonNamed(root,"Exit")?.onClick.Invoke();
        var confirmation=root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="ExitConfirmation");
        Check("EXIT_CONFIRMATION",confirmation!=null&&confirmation.gameObject.activeInHierarchy);
        yield return Capture("exit_confirmation");
        ButtonNamed(root,"Cancel")?.onClick.Invoke();
        Check("EXIT_CANCEL",confirmation!=null&&!confirmation.gameObject.activeSelf);
        ButtonNamed(root,"MainMenu")?.onClick.Invoke();
        yield return WaitFor(()=>menu.ShowingTitle&&!menu.IsChangingChannel);
        Check("MAIN_MENU_PREVIEW",menu.ShowingTitle);
        yield return Capture("main_menu_preview");
        ButtonNamed(root,"TitleOptions")?.onClick.Invoke();
        yield return WaitFor(()=>page!=null&&page.gameObject.activeInHierarchy&&!menu.IsChangingChannel);
        Check("TITLE_OPTIONS_HIDE_CLOSE_BUTTON",page!=null&&page.gameObject.activeInHierarchy&&
            closeMenu!=null&&!closeMenu.gameObject.activeInHierarchy);
        nextLang?.onClick.Invoke(); Check("LANGUAGE_IT",menu.LanguageIndex==0&&TextOf(root,"OptionsTitle")=="OPZIONI");
        ButtonNamed(root,"MainMenu")?.onClick.Invoke();
        yield return WaitFor(()=>menu.ShowingTitle&&!menu.IsChangingChannel&&page!=null&&!page.gameObject.activeInHierarchy);
        Check("MAIN_MENU_BACK_FROM_TITLE_OPTIONS",menu.ShowingTitle &&
            ButtonNamed(root,"ContinueGame")!=null && ButtonNamed(root,"ContinueGame").gameObject.activeInHierarchy);
        ButtonNamed(root,"ContinueGame")?.onClick.Invoke();
        yield return Settle();
        Check("selection_CLOSE",!ScratchOptionsMenu.IsOpen&&!root.gameObject.activeSelf&&Mathf.Approximately(Time.timeScale,1f));
        Check("L10N_SELECTION_RESTORE_IT",!ScratchLocalization.English&&HasVisibleText(menu.transform,"SCEGLI IL TUO BIGLIETTO")&&HasVisibleText(menu.transform,"Gratis"));
        flow.OpenShop(); yield return WaitFor(()=>flow.ShopVisible);
        Check("SHOP_READY",flow.ShopVisible);
        if(flow.ShopVisible && shop!=null)
        {
            var skillUi=menu.GetComponentInChildren<ScratchSkillTreeUI>(true);
            if(skillUi!=null)skillUi.RevealSkill("G01");
            yield return Settle(.2f);
            Check("L10N_SKILL_IT",skillUi!=null&&HasVisibleText(menu.transform,"Rimuovi più patina a ogni passata."));
            yield return Capture("skill_tree_it");
            yield return OpenFrom(shop,menu,root,"skill_tree_options");
            nextLang?.onClick.Invoke();
            yield return Close(menu,root,"skill_tree");
            Check("L10N_SHOP_EN",ScratchLocalization.English&&HasVisibleText(menu.transform,"UPGRADES"));
            if(skillUi!=null)
            {
                yield return CheckAllSkillDetails(skillUi);
                skillUi.RevealSkill("G01");
                yield return Settle(.3f);
                Check("L10N_SKILL_EN",HasVisibleText(menu.transform,"Remove more coating with every scratch."));
                Check("L10N_AUTOMATION_VISIBLE_EN",HasVisibleText(menu.transform,"Progressive automation")&&
                    HasVisibleText(menu.transform,"Unlock new automation")&&HasVisibleText(menu.transform,"Keep manual control"));
                CheckEnglishFit(menu.transform,"skill_tree");
                yield return Capture("skill_tree_en");
                foreach(string id in new[]{"C03","E05","F04","A08"})
                {
                    skillUi.RevealSkill(id);
                    yield return Settle(.3f);
                    CheckEnglishFit(menu.transform,"detail_"+id);
                    yield return Capture("skill_"+id+"_en");
                }
            }
            else Check("L10N_SKILL_VIEW",false,"Missing skill UI");
            shop.onClick.Invoke(); yield return Settle();
            nextLang?.onClick.Invoke(); yield return Close(menu,root,"skill_tree_it_restored");
            if(skillUi!=null){skillUi.RevealSkill("G01");yield return Settle(.2f);}
            Check("L10N_SKILL_RESTORE_IT",!ScratchLocalization.English&&HasVisibleText(menu.transform,"Rimuovi più patina a ogni passata."));
            flow.ContinueAfterUpgrades(); yield return WaitFor(()=>flow.CanShowTicketChoices);
        }
        bool chosen=game.ChooseNextTicket(ScratchGameManager.TicketKind.Standard);
        yield return WaitFor(()=>flow.CanScratch);
        Check("GAMEPLAY_READY",chosen&&flow.CanScratch);
        if(flow.CanScratch)
        {
            var wallet=game.GetComponent<ScratchEconomyManager>();
            var skills=game.GetComponent<ScratchSkillTree>();
            var cells=game.GetComponent<ScratchCellManager>();
            // Explicit QA-only fixture: show all three real active ability slots.
            // No purchases, no free charges, and no persistent player save changes.
            var fixture=EnableAbilityNamesFixture(skills);
            yield return Settle(.2f);
            CheckAbilityNames(menu.transform,"IT");
            int balance=wallet.Coins, ticket=game.TicketNumber, picks=game.MaxScratches;
            string owned=string.Join("|",ScratchSkillCatalogV2.All.Select(e=>e.id+":"+skills.GetLevel(e.id)));
            Check("CLEANUP_FRESH_TICKET",ScratchVintageHudAudit.ValidateFreshTicket(game,out string fresh),fresh);
            Check("L10N_GAMEPLAY_IT",HasVisibleText(menu.transform,"VINCITE POSSIBILI")&&HasVisibleText(menu.transform,"Gratta la prima casella"));
            yield return Capture("gameplay_it");
            yield return OpenFrom(header,menu,root,"gameplay_options");
            nextLang?.onClick.Invoke();
            yield return Close(menu,root,"gameplay");
            Check("GAMEPLAY_RESUME",flow.CanScratch);
            Check("L10N_GAMEPLAY_EN",ScratchLocalization.English&&HasVisibleText(menu.transform,"POSSIBLE WINS")&&HasVisibleText(menu.transform,"Scratch the first cell"));
            Check("L10N_NO_STATE_CHANGE",wallet.Coins==balance&&game.TicketNumber==ticket&&game.MaxScratches==picks&&
                owned==string.Join("|",ScratchSkillCatalogV2.All.Select(e=>e.id+":"+skills.GetLevel(e.id))));
            CheckEnglishFit(menu.transform,"gameplay");
            CheckAbilityNames(menu.transform,"EN");
            yield return Capture("gameplay_en");
            RestoreAbilityNamesFixture(skills,fixture);
            if(cells!=null&&cells.ActiveCells!=null)
            {
                // Real pointer handlers, no fake completion or forced result.
                foreach(var cell in cells.ActiveCells.Where(c=>c!=null&&c.gameObject.activeInHierarchy).Take(picks))
                    yield return ScratchOne(cell);
                yield return WaitFor(()=>flow.ResultPopupVisible);
                Check("CLEANUP_REAL_TICKET",!game.TicketActive&&game.RevealedCount==picks&&flow.ResultPopupVisible);
                Check("CLEANUP_REAL_PAYOUT",wallet.Coins-balance==game.TicketPayout&&game.TicketNumber==ticket);
                Check("CLEANUP_MATCH_HUD",ScratchVintageHudAudit.ValidateMatchProgress(game,out string match),match);
                if(flow.ResultPopupVisible)
                {
                    Check("L10N_RESULT_EN",HasVisibleText(menu.transform,"CHANGE TICKET")&&HasVisibleText(menu.transform,"COINS"));
                    CheckEnglishFit(menu.transform,"result");
                    yield return Capture("result_en");
                    // During the modal the header can be covered; exercise the same
                    // options controller directly, without simulating an inaccessible click.
                    menu.Open();yield return Settle();
                    nextLang?.onClick.Invoke();yield return Close(menu,root,"result");
                    Check("L10N_RESULT_IT",!ScratchLocalization.English&&HasVisibleText(menu.transform,"CAMBIA BIGLIETTO")&&HasVisibleText(menu.transform,"MONETE"));
                    Check("L10N_RESULT_NO_DOUBLE_PAY",wallet.Coins-balance==game.TicketPayout&&game.TicketNumber==ticket);
                    yield return Capture("result_it");
                }
            }
            else Check("CLEANUP_REAL_TICKET",false,"Missing active cells");
        }
        Finish("");
    }
    private static void CheckSectionCentering(Transform root,string check)
    {
        Canvas.ForceUpdateCanvases();
        var groups=root.GetComponentsInChildren<RectTransform>(true).Where(t=>t.name=="SectionLockup").ToArray();
        bool centered=groups.Length==3&&groups.All(g=>{
            var title=g.Find("SectionTitle")?.GetComponent<TMP_Text>();
            var icon=g.Find("SectionIcon") as RectTransform;
            var panel=g.parent as RectTransform;
            if(title==null||icon==null||panel==null)return false;
            float textWidth=title.GetPreferredValues(title.text).x;
            float left=g.anchoredPosition.x+icon.anchoredPosition.x;
            float right=g.anchoredPosition.x+title.rectTransform.anchoredPosition.x+textWidth;
            return Mathf.Abs((left+right)*.5f-panel.rect.width*.5f)<=2f &&
                title.rectTransform.rect.width>=textWidth;
        });
        Check(check,centered);
    }

    private static void Finish(string reason,bool exit=true)
    {
        if(!running)return; running=false;
        Application.runInBackground=previousBackground;
        if(!string.IsNullOrEmpty(reason))Check("RUN",false,reason);
        Rows.Add("FINAL;"+(failed==0?"PASS":"FAIL")+";passed="+passed+"|failed="+failed);
        File.WriteAllLines(Path.Combine(folder,"combined_checks.csv"),Rows);
        if(failed==0)Debug.Log("COMBINED QA PASS: "+passed+" checks | "+folder);
        else Debug.LogError("COMBINED QA FAIL: "+failed+" failures | "+folder);
        if(exit)EditorApplication.ExitPlaymode();
    }
}
#endif
