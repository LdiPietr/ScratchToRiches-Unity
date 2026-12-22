
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Scratchaholic.Saves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class ScratchSlotIntegrationQA
{
    private const string ScenePath="Assets/Scenes/ScratchToRiches.unity";
    private const string Key="Scratchaholic.SlotIntegration.TestPath";
    private const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    private static ScratchSaveStore store;
    private static ScratchOptionsMenu menu;
    private static ScratchGameManager game;
    private static ScratchSkillTree skills;
    private static ScratchEconomyManager economy;
    private static int stage,balance,finished;
    private static long revision;
    private static string receipt,runId,folder;
    private static double start,step;
    private static bool slotReady,quitReached;
    private static int deleteStage;
    private static float lastHoldTime;
    private static readonly System.Collections.Generic.HashSet<string> scratchFrames=new();
    private static ScratchAutoplayMovieRecorder auditMovie;

    static ScratchSlotIntegrationQA()=>EditorApplication.playModeStateChanged+=PlayChanged;

    [MenuItem("Tools/Scratch to Riches/QA save slots (isolated)")]
    private static void Start()=>StartWithLanguage(0);

    [MenuItem("Tools/Scratch to Riches/QA save slots (isolated EN)")]
    private static void StartEnglish()=>StartWithLanguage(1);

    private static void StartWithLanguage(int language)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty ||
            ScratchGameFeelPrefs.Active || ScratchGameFeelPrefs.IsolatedPreview) return;
        folder=Path.Combine(Path.GetTempPath(),"ScratchSlotIntegration-"+Guid.NewGuid().ToString("N"));
        var tempStore=new ScratchSaveStore(folder);
        var one=Seed(tempStore,1,500);
        one.Data.powers.skills.Add(new SavedSkill{id="C03",level=1});
        tempStore.Commit(one,one.Data,SaveCheckpoint.SkillPurchase);

        var three=Seed(tempStore,3,200);
        three.Data.powers.skills.Add(new SavedSkill{id="F04",level=1});
        three.Data.powers.jollyActivations=1;
        three.Data.finale.phase=SavedFinalePhase.InProgress;
        three.Data.finale.goldCompleted=7;
        three.Data.finale.goldPayout=15000;
        var ready=tempStore.Commit(three,three.Data,SaveCheckpoint.SkillPurchase);
        ready.Data.economy.balance-=25;
        ready.Data.pendingTicket=ScratchSaveStore.NewTicket(SavedTicketKind.Dorato,25,true);
        tempStore.Commit(ready,ready.Data,SaveCheckpoint.TicketPurchase);

        ScratchGameFeelPrefs.BeginPreview();
        ScratchGameFeelPrefs.SetInt("STR_Options_Language",language);
        SessionState.SetString(Key,folder);
        SessionState.SetInt(Key+".Language",language);
        try
        {
            if (SceneManager.GetActiveScene().path!=ScenePath) EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }
        catch
        {
            ScratchGameFeelPrefs.EndPreview();
            SessionState.EraseString(Key);
            throw;
        }
    }

    private static ScratchSaveSlot Seed(ScratchSaveStore target,int n,int money)
    {
        var fresh=target.CreateNew(n,money);
        var id=fresh.Data.pendingTicket.id;
        fresh.Data.pendingTicket=null;
        fresh.Data.economy.classicoCompleted=4;
        return target.Commit(fresh,fresh.Data,SaveCheckpoint.TicketSettlement,id);
    }

    private static void PlayChanged(PlayModeStateChange state)
    {
        var path=SessionState.GetString(Key,"");
        if (string.IsNullOrEmpty(path)) return;
        if (state==PlayModeStateChange.EnteredPlayMode)
        {
            folder=path;
            store=new ScratchSaveStore(path);
            menu=UnityEngine.Object.FindAnyObjectByType<ScratchOptionsMenu>();
            game=menu?.GetComponent<ScratchGameManager>();
            skills=menu?.GetComponent<ScratchSkillTree>();
            economy=menu?.GetComponent<ScratchEconomyManager>();
            start=step=EditorApplication.timeSinceStartup;
            stage=0;
            scratchFrames.Clear();
            slotReady=quitReached=false; deleteStage=0; lastHoldTime=0;
            EditorApplication.update+=Tick;
        }
        if (state==PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update-=Tick;
            auditMovie?.Stop(); auditMovie=null;
            ScratchGameFeelPrefs.EndPreview();
            SessionState.EraseString(Key);
        }
    }

    private static void Tick()
    {
        try
        {
            double elapsed=EditorApplication.timeSinceStartup-step;
            if (EditorApplication.timeSinceStartup-start>100) throw new Exception("Timeout at stage "+stage);
            if(stage==1) CaptureScratch("ContinueGame","main_continue");
            if(stage==2) CaptureScratch("ChooseSlot1","slot_continue");
            if(stage==13) CaptureScratch("NewGame","main_new");
            if(stage==14) CaptureScratch("ChooseSlot2","slot_new");
            switch(stage)
            {
                case 0:
                    if (menu==null || !menu.AcceptingStartupInput) return;
                    bool english=SessionState.GetInt(Key+".Language",0)==1;
                    if(ScratchOptionsMenu.EnglishSelected!=english) menu.Cycle(3,1);
                    Assert(ScratchOptionsMenu.EnglishSelected==english,"requested QA language applied");
                    CheckTypeFits("MainMenu");
                    CheckMainGeometry();
                    if(scratchFrames.Add("main_idle")) { Snap("main_menu"); return; }
                    Click("ContinueGame"); Next(); break;
                case 1:
                    if (!Panel("SaveSlotPage") || menu.IsChangingChannel) return;
                    Assert(ButtonNamed("ChooseSlot1").interactable && !ButtonNamed("ChooseSlot2").interactable &&
                        ButtonNamed("ChooseSlot3").interactable,"Continue shows only occupied slots");
                    CheckTypeFits("SaveSlotPage"); Snap("continue_slots");
                    Click("ChooseSlot1"); Next(); break;
                case 2:
                    if (ScratchOptionsMenu.IsOpen || menu.IsChangingChannel) return;
                    Assert(game.WaitingForTicketChoice && economy.Coins==500 && skills.GetLevel("C03")==1,
                        "slot 1 restores wallet and skill");
                    var candidate=ScratchSkillCatalogV2.All.FirstOrDefault(e=>skills.CanPurchase(e.id));
                    Assert(candidate!=null,"an affordable skill for integration QA");
                    Assert(skills.TryPurchase(candidate.id),"real ability purchase");
                    Assert(store.Load(1).Data.powers.skills.Any(s=>s.id==candidate.id && s.level==skills.GetLevel(candidate.id)) &&
                        store.Load(1).Data.economy.balance==economy.Coins,"skill and wallet saved together");
                    balance=economy.Coins-10;
                    Assert(game.ChooseNextTicket(ScratchGameManager.TicketKind.Fortunato),"purchase real Fortunato");
                    var paid=store.Load(1);
                    receipt=paid.Data.pendingTicket.id;
                    revision=paid.Revision;
                    Assert(paid.Data.economy.balance==balance,"purchase saved immediately");
                    Next(); break;
                case 3:
                    if (elapsed < .7 || !game.GetComponent<ScratchFlowPresentation>().CanScratch) return;
                    FinishCells(1);
                    Assert(store.Load(1).Revision==revision && game.TicketActive,"no write for individual scratch");
                    menu.Open(); Next(); break;
                case 4:
                    if (elapsed < .5) return;
                    FieldButton("closeButton").onClick.Invoke();
                    Assert(store.Load(1).Revision==revision+1,"options return checkpoints current slot");
                    Next(); break;
                case 5:
                    if (ScratchOptionsMenu.IsOpen) return;
                    menu.Open(); Next(); break;
                case 6:
                    if (elapsed < .5) return;
                    FieldButton("mainMenuButton").onClick.Invoke(); Next(); break;
                case 7:
                    if (elapsed < .7 || menu.IsChangingChannel) return;
                    Click("ContinueGame"); Next(); break;
                case 8:
                    if (!Panel("SaveSlotPage") || menu.IsChangingChannel) return;
                    Click("ChooseSlot1"); Next(); break;
                case 9:
                    if (ScratchOptionsMenu.IsOpen || menu.IsChangingChannel || elapsed < .8) return;
                    Assert(game.TicketActive && game.CurrentTicketKind==ScratchGameManager.TicketKind.Fortunato &&
                        economy.Coins==balance && game.RevealedCount==0 && store.Load(1).Data.pendingTicket.id==receipt,
                        "paid ticket reopens fully covered with no second debit");
                    if (!game.GetComponent<ScratchFlowPresentation>().CanScratch) return;
                    finished=store.Load(1).Data.economy.fortunatoCompleted;
                    FinishCells(game.MaxScratches);
                    Assert(store.Load(1).Data.pendingTicket==null && store.Load(1).Data.economy.fortunatoCompleted==finished+1 &&
                        store.Load(1).Data.economy.balance==economy.Coins,"settlement saved exactly once");
                    Next(); break;
                case 10:
                    if (elapsed < .8) return;
                    menu.Open(); Next(); break;
                case 11:
                    if (elapsed < .5) return;
                    FieldButton("mainMenuButton").onClick.Invoke(); Next(); break;
                case 12:
                    if (elapsed < .7 || menu.IsChangingChannel) return;
                    Click("NewGame"); Next(); break;
                case 13:
                    if (!Panel("SaveSlotPage") || menu.IsChangingChannel) return;
                    Assert(ButtonNamed("ChooseSlot2").interactable && !ButtonNamed("ChooseSlot1").interactable,
                        "new game cannot overwrite an occupied slot");
                    CheckTypeFits("SaveSlotPage"); Snap("new_game_slots");
                    Click("ChooseSlot2"); Next(); break;
                case 14:
                    if (ScratchOptionsMenu.IsOpen || menu.IsChangingChannel || elapsed < .7) return;
                    var two=store.Load(2);
                    Assert(two.Data.pendingTicket.kind==SavedTicketKind.Classico && game.TicketActive && economy.Coins==0 &&
                        store.Load(1).Data.economy.fortunatoCompleted==finished+1,"free Classico; differences between slots");
                    runId=two.RunId;
                    menu.Open(); Next(); break;
                case 15:
                    if (elapsed < .5) return;
                    FieldButton("mainMenuButton").onClick.Invoke(); Next(); break;
                case 16:
                    if (elapsed < .7 || menu.IsChangingChannel) return;
                    Click("NewGame"); Next(); break;
                case 17:
                    if (!Panel("SaveSlotPage") || menu.IsChangingChannel) return;
                    var deleteView=menu.GetComponent<ScratchSlotMenuView>();
                    var deleteButton=ButtonNamed("DeleteSlot2");
                    var input=new PointerEventData(EventSystem.current) { button=PointerEventData.InputButton.Left };
                    var tick=deleteView.GetType().GetMethod("AdvanceDeleteHold",Hidden);
                    var fills=(RectTransform[])deleteView.GetType().GetField("deleteFills",Hidden).GetValue(deleteView);
                    if (deleteStage==0)
                    {
                        Assert(fills[1].parent==deleteButton.transform,
                            "red fill is confined to the Delete button");
                        if(auditMovie==null && !ScratchOptionsMenu.EnglishSelected)
                        {
                            auditMovie=new ScratchAutoplayMovieRecorder();
                            if(!auditMovie.Start(folder,720,30,false,"Scratchaholic_Solo_pulsante_Elimina",2.4f,false))
                                Debug.LogWarning(auditMovie.LastError);
                        }
                        Assert(!ButtonNamed("ChooseSlot2").interactable && !Panel("DeleteSlotConfirmation"),
                            "all slots full; deletion does not open a confirmation screen");
                        Click("DeleteSlot2");
                        Assert(store.Load(2).RunId==runId,"a single click cannot delete");
                        CheckTypeFits("SaveSlotPage");
                        if(elapsed<3.35) return;
                        // Use the real click handlers, pacing the demo on isolated saves only.
                        deleteView.enabled=false;
                        ExecuteEvents.Execute(deleteButton.gameObject,input,ExecuteEvents.pointerDownHandler);
                        deleteStage=1; lastHoldTime=0; step=EditorApplication.timeSinceStartup;
                        break;
                    }
                    if (deleteStage==1)
                    {
                        float t=(float)Math.Min(elapsed,.55);
                        tick.Invoke(deleteView,new object[]{Math.Max(0,t-lastHoldTime)});
                        lastHoldTime=t;
                        if(elapsed<.55) return;
                        Assert(fills[1].anchorMax.x>.35f && fills[1].anchorMax.x<.5f &&
                            fills[0].anchorMax.x==0 && fills[2].anchorMax.x==0 && store.Load(2).RunId==runId,
                            "red fill stays within the chosen button and does not delete early");
                        if(scratchFrames.Add("inline_partial")) Snap("inline_delete_partial");
                        if(elapsed<.7) return;
                        ExecuteEvents.Execute(deleteButton.gameObject,input,ExecuteEvents.pointerUpHandler);
                        Assert(fills[1].anchorMax.x==0 && store.Load(2).RunId==runId,"release clears button progress");
                        deleteStage=2; step=EditorApplication.timeSinceStartup;
                        break;
                    }
                    if (deleteStage==2)
                    {
                        if(elapsed<.75) return;
                        ExecuteEvents.Execute(deleteButton.gameObject,input,ExecuteEvents.pointerDownHandler);
                        deleteStage=3; lastHoldTime=0; step=EditorApplication.timeSinceStartup;
                        break;
                    }
                    if (deleteStage==3)
                    {
                        float t=(float)elapsed;
                        tick.Invoke(deleteView,new object[]{Math.Max(0,t-lastHoldTime)});
                        lastHoldTime=t;
                        if(fills[1].anchorMax.x>.99f && scratchFrames.Add("inline_full")) Snap("inline_delete_full");
                        if(store.Load(2).State!=SaveSlotState.Empty) return;
                        deleteView.enabled=true;
                        Assert(Panel("SaveSlotPage") && ButtonNamed("ChooseSlot2").interactable &&
                            store.Load(1).CanContinue && store.Load(3).CanContinue,
                            "full hold frees only the selected slot without leaving the ticket");
                        Snap("inline_delete_freed_slot");
                        deleteStage=4; step=EditorApplication.timeSinceStartup;
                        break;
                    }
                    if(elapsed<1.1) return;
                    auditMovie?.Stop(); auditMovie=null;
                    Click("BackSlots"); Next(); break;
                case 18:
                    if (elapsed < .6 || menu.IsChangingChannel) return;
                    Click("ContinueGame"); Next(); break;
                case 19:
                    if (!Panel("SaveSlotPage") || menu.IsChangingChannel) return;
                    Click("ChooseSlot3"); Next(); break;
                case 20:
                    if (ScratchOptionsMenu.IsOpen || menu.IsChangingChannel || elapsed < .8) return;
                    Assert(game.TicketActive && game.CurrentTicketKind==ScratchGameManager.TicketKind.Gold &&
                        game.GetComponent<ScratchSymbolManager>().GuaranteedJollyThisTicket,"saved guarantee survives regeneration");
                    if (!game.GetComponent<ScratchFlowPresentation>().CanScratch) return;
                    FinishCells(game.MaxScratches);
                    Assert(store.Load(3).Data.finale.phase==SavedFinalePhase.Completed &&
                        store.Load(3).Data.pendingTicket==null,"finale saved with the last Dorato before the overlay");
                    Next(); break;
                case 21:
                    var flow=game.GetComponent<ScratchFlowPresentation>();
                    if (!flow.CanAcknowledgeResult) return;
                    flow.ContinueAfterResult();
                    Next(); break;
                case 22:
                    if (elapsed < .4) return;
                    Assert(Panel("DemoEndOverlay") && ButtonNamed("ContinueAfterFinale").interactable &&
                        ButtonNamed("MainMenuAfterFinale").interactable && ButtonNamed("QuitAfterFinale").interactable,
                        "finale offers all three destinations");
                    CheckTypeFits("SaveFinaleActions"); Snap("finale_actions");
                    Next(); break;
                case 23:
                    if (elapsed < .4) return;
                    Click("ContinueAfterFinale"); Next(); break;
                case 24:
                    if (elapsed < .4) return;
                    Assert(!Panel("DemoEndOverlay") && game.WaitingForTicketChoice &&
                        store.Load(3).Data.finale.phase==SavedFinalePhase.Completed,"keep scratching without resetting finale");
                    revision=store.Load(3).Revision;
                    menu.Open(); Next(); break;
                case 25:
                    if (elapsed < .5) return;
                    FieldButton("exitButton").onClick.Invoke();
                    typeof(ScratchOptionsMenu).GetField("quitForChannelQA",Hidden).SetValue(menu,
                        (Action)(()=>quitReached=true));
                    FieldButton("confirmExitButton").onClick.Invoke();
                    Assert(store.Load(3).Revision==revision+1,"options desktop exit checkpoints before power-off");
                    Next(); break;
                case 26:
                    if (!quitReached) return;
                    Assert(store.Load(3).Data.finale.phase==SavedFinalePhase.Completed &&
                        store.Load(2).State==SaveSlotState.Empty,"quit leaves slots intact");
                    foreach (var name in new[]{"main_continue","slot_continue","main_new","slot_new"})
                        Assert(scratchFrames.Contains(name+"_during") && scratchFrames.Contains(name+"_hold"),
                            "scratch and hold captured for "+name);
                    slotReady=true;
                    Finish((ScratchOptionsMenu.EnglishSelected ? "EN " : "IT ")+"PASS: slot selection, purchases, all options exits, pending ticket, settlement, deletion and finale.");
                    break;
            }
        }
        catch(Exception ex) { Finish("FAIL stage "+stage+": "+ex); }
    }

    private static void Next() { stage++; step=EditorApplication.timeSinceStartup; }
    private static Button ButtonNamed(string name) =>
        menu.GetComponentsInChildren<Button>(true).Single(b=>b.name==name);
    private static Button FieldButton(string name)=>(Button)typeof(ScratchOptionsMenu).GetField(name,Hidden).GetValue(menu);
    private static void Click(string name)=>ButtonNamed(name).onClick.Invoke();
    private static bool Panel(string name)=>menu.GetComponentsInChildren<Transform>(true)
        .Any(t=>t.name==name && t.gameObject.activeInHierarchy);
    private static void Snap(string name)=>ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));
    private static void Assert(bool ok,string detail){if(!ok) throw new Exception(detail);}

    private static void CaptureScratch(string button,string name)
    {
        if (!menu.IsScratchingTitle || menu.IsChangingChannel) return;
        var foil=ButtonNamed(button).GetComponentInChildren<RawImage>();
        if (foil==null || !foil.material.HasProperty("_ScratchProgress")) return;
        float t=foil.material.GetFloat("_ScratchProgress");
        if(t>.33f && t<.69f && scratchFrames.Add(name+"_during")) Snap(name+"_during");
        if(t>=.999f && scratchFrames.Add(name+"_hold")) Snap(name+"_hold");
    }

    private static void CheckMainGeometry()
    {
        var cells=new[]{"NewGame","ContinueGame","TitleOptions","TitleExit"}
            .Select(name=>(RectTransform)ButtonNamed(name).transform).ToArray();
        var size=cells[0].rect.size;
        Assert(cells.All(c=>Vector2.Distance(c.rect.size,size)<.1f),"main menu cells not the same size");
        Assert(Mathf.Abs(cells[0].anchoredPosition.y-cells[1].anchoredPosition.y)<.1f &&
            Mathf.Abs(cells[2].anchoredPosition.y-cells[3].anchoredPosition.y)<.1f &&
            Mathf.Abs(cells[0].anchoredPosition.x-cells[2].anchoredPosition.x)<.1f &&
            Mathf.Abs(cells[1].anchoredPosition.x-cells[3].anchoredPosition.x)<.1f,"main menu grid not aligned");
    }

    private static void CheckTypeFits(string name)
    {
        Canvas.ForceUpdateCanvases();
        var panel=name=="MainMenu" ? menu.transform.Find("OptionsOverlay/OptionsCurtain/MainMenu") : menu.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
        foreach (var label in panel.GetComponentsInChildren<TMPro.TMP_Text>())
        {
            if (string.IsNullOrWhiteSpace(label.text)) continue;
            label.ForceMeshUpdate();
            var size=label.textBounds.size;
            var frame=label.rectTransform.rect;
            Assert(!label.isTextOverflowing && size.x<=frame.width+1f && size.y<=frame.height+1f,
                "Text outside frame: "+name+"/"+label.name+" ("+label.text+"): "+size+" vs "+frame.size+", overflow="+label.isTextOverflowing);
        }
    }

    private static void FinishCells(int count)
    {
        var complete=typeof(ScratchCell).GetMethod("Complete",Hidden);
        var cells=game.GetComponent<ScratchCellManager>().ActiveCells;
        foreach (var cell in cells.Where(c=>!c.IsComplete).Take(count).ToArray())
        {
            Assert(game.TrySelectCell(cell),"cell selectable");
            complete.Invoke(cell,null);
        }
    }

    private static void Finish(string result)
    {
        EditorApplication.update-=Tick;
        auditMovie?.Stop(); auditMovie=null;
        File.WriteAllText(Path.Combine(folder,"report.txt"),result);
        if(slotReady) Debug.Log("SAVE SLOT INTEGRATION QA "+result+" "+folder);
        else Debug.LogError("SAVE SLOT INTEGRATION QA "+result+" "+folder);
        EditorApplication.isPlaying=false;
    }
}
#endif