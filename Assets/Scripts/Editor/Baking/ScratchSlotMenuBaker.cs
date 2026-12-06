
#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class ScratchSlotMenuBaker
{
    private const string ScenePath="Assets/Scenes/ScratchToRiches.unity";
    private static readonly Color Ink=new Color32(35,47,39,255);
    private static readonly Color Cream=new Color32(247,234,203,255);
    private static readonly Color Red=new Color32(135,56,36,255);

    [MenuItem("Tools/Scratch to Riches/Bake Save Slots and Finale")]
    private static void BakeScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene=SceneManager.GetActiveScene();
        if (scene.path != ScenePath || scene.isDirty)
        {
            Debug.LogError("Open the saved ScratchToRiches scene before baking the save selector.");
            return;
        }
        var owner=UnityEngine.Object.FindAnyObjectByType<ScratchOptionsMenu>(FindObjectsInactive.Include);
        if (!owner) throw new InvalidOperationException("Missing the authored main menu.");
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Bake save slots and finale");
        try
        {
            Bake(owner);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Failed to save authored slot menu.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("SAVE SLOT BAKE PASS: three slots, deletion confirmation and three finale actions.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    internal static void Bake(ScratchOptionsMenu owner)
    {
        var curtain=owner.transform.Find("OptionsOverlay/OptionsCurtain");
        var finale=FindNamed(owner.transform,"DemoEndOverlay");
        if (!curtain || !finale) throw new InvalidOperationException("Missing options curtain or finale canvas.");
        var source=curtain.Find("MainMenu");
        var sourceTicket=source?.Find("Printed ticket") as RectTransform;
        if (!sourceTicket) throw new InvalidOperationException("The authored Classico ticket was not found.");
        ScratchClassicoPrintBaker.Apply(sourceTicket);
        var sourcePrint=sourceTicket?.Find("Classico artwork")?.GetComponent<RawImage>();
        var sourceShadow=sourceTicket?.Find("Contact shadow")?.GetComponent<Image>();
        var sourceMat=source?.Find("Original gameplay mat")?.GetComponent<Image>();
        var sourceCell=sourceTicket?.Find("NewGame")?.GetComponent<Button>();
        var sourceFoil=sourceCell?.transform.Find("Classico silver foil")?.GetComponent<RawImage>();
        var type=sourceCell?.GetComponentInChildren<TMP_Text>(true);
        if (!sourcePrint || !sourceShadow || !sourceMat || !sourceCell || !sourceFoil || !type)
            throw new InvalidOperationException("The authored Classico ticket is needed for the two screens.");
        var font=type.font;
        var frame=((Image)sourceCell.targetGraphic).sprite;
        Clear(curtain,"SaveSlotPage");
        Clear(finale,"SaveFinaleActions");
        Clear(owner.transform,"SaveWarning");

        var page=Stretch("SaveSlotPage",curtain);
        var sheet=PlaceClassico(page,sourceTicket,sourceMat,sourcePrint,sourceShadow);
        var title=Print("SlotHeading",sheet,0,116,640,48,38,"NUOVA PARTITA",font);
        var subheading=Print("SlotPrompt",sheet,0,73,640,30,20,"Scegli una partita.",font,false);
        Image(Rect("Ink rule",sheet,0,49,608,2),new Color32(162,122,66,235),false);
        var slotNames=new TMP_Text[3];
        var details=new TMP_Text[3];
        var dates=new TMP_Text[3];
        var actions=new TMP_Text[3];
        var deleteLabels=new TMP_Text[3];
        var foils=new RawImage[3];
        var slots=new Button[3];
        var deletes=new Button[3];
        for (int i=0;i<3;i++)
        {
            float y=-3-i*98;
            var row=Rect("ChooseSlot"+(i+1),sheet,0,y,608,82);
            var paper=Image(row,new Color32(239,222,181,255),true);
            var line=Image(Stretch("Printed rule",row),new Color32(155,113,56,255),false);
            line.rectTransform.offsetMin=new Vector2(0,0);
            line.rectTransform.offsetMax=new Vector2(0,-80);
            var choose=Undo.AddComponent<Button>(row.gameObject);
            choose.targetGraphic=paper;
            var colors=choose.colors;
            colors.highlightedColor=new Color(1f,1f,.88f);
            colors.selectedColor=new Color(1f,.94f,.76f);
            colors.pressedColor=new Color(.91f,.86f,.73f);
            colors.disabledColor=new Color(.94f,.94f,.94f);
            choose.colors=colors;
            slots[i]=choose;
            var serial=Rect("Serial column",row,-246,0,102,58);
            Image(Rect("Serial rule",row,-187,0,2,52),new Color32(177,134,74,210),false);
            slotNames[i]=Print("Number",serial,0,0,94,58,33,(i+1).ToString("00"),font);
            slotNames[i].color=Red;
            details[i]=Print("Details",row,-12,14,310,38,23,"Slot libero",font);
            details[i].alignment=TextAlignmentOptions.MidlineLeft;
            details[i].enableAutoSizing=true;
            details[i].fontSizeMin=17;
            details[i].fontSizeMax=23;
            dates[i]=Print("Date",row,-12,-17,310,27,15,"",font,false);
            dates[i].alignment=TextAlignmentOptions.MidlineLeft;
            dates[i].enableAutoSizing=true;
            dates[i].fontSizeMin=12;
            dates[i].fontSizeMax=15;
            var actionInlay=Rect("Action foil",row,216,0,132,51);
            Image(actionInlay,new Color32(246,227,184,255),false);
            foils[i]=MakeFoil(actionInlay,sourceFoil,3);
            actions[i]=Print("Label",row,216,0,138,46,16,"INIZIA",font);
            var deleteTab=Rect("DeleteSlot"+(i+1),sheet,216,y,132,51);
            var deleteHit=Image(deleteTab,new Color32(246,227,184,255),true);
            Image(Rect("Ink rule",deleteTab,0,-15,105,1),new Color32(160,84,54,170),false);
            var deleteButton=Undo.AddComponent<Button>(deleteTab.gameObject);
            deleteButton.targetGraphic=deleteHit;
            deletes[i]=deleteButton;
            deleteLabels[i]=Print("Label",deleteTab,0,0,126,42,16,"ELIMINA",font);
            deleteLabels[i].color=Red;
        }
        var backRect=Rect("BackSlots",sheet,0,-300,176,49);
        var backInk=Image(backRect,new Color32(232,210,158,255),true);
        var back=Undo.AddComponent<Button>(backRect.gameObject); back.targetGraphic=backInk;
        var backLabel=Print("Label",back.transform,0,0,160,40,19,"INDIETRO",font);

        var delete=Stretch("DeleteSlotConfirmation",page);
        Image(delete,new Color32(12,21,17,220),true);
        var confirmSheet=PlaceClassico(delete,sourceTicket,sourceMat,sourcePrint,sourceShadow,false);
        var deletePrompt=Print("Prompt",confirmSheet,0,96,630,62,31,"ELIMINARE LA PARTITA?",font);
        var deleteHint=Print("HoldInstruction",confirmSheet,0,45,620,40,22,"Tieni premuto per eliminare la partita.",font,false);
        var cancel=FoilCell("CancelDelete",confirmSheet,-151,-109,286,148,frame,sourceFoil);
        var confirm=FoilCell("ConfirmDelete",confirmSheet,151,-109,286,148,frame,sourceFoil);
        var cancelLabel=Print("Label",cancel.transform,0,0,268,132,27,"ANNULLA",font);
        var fillFrame=Stretch("Red fill inset",confirm.transform);
        fillFrame.offsetMin=new Vector2(8,8);
        fillFrame.offsetMax=new Vector2(-8,-8);
        var deleteFill=Stretch("Red hold progress",fillFrame);
        deleteFill.anchorMax=new Vector2(0,1);
        Image(deleteFill,new Color32(205,105,83,255),false);
        var confirmLabel=Print("Label",confirm.transform,0,0,268,132,27,"ELIMINA",font);
        confirmLabel.color=new Color32(43,27,22,255);

        var oldFinaleButton=finale.GetComponent<Button>();
        if (oldFinaleButton != null)
        {
            Undo.RecordObject(oldFinaleButton,"Keep finale actions explicit");
            oldFinaleButton.interactable=false;
            oldFinaleButton.transition=Selectable.Transition.None;
        }
        var oldFinaleImage=finale.GetComponent<Image>();
        if (oldFinaleImage != null)
        {
            Undo.RecordObject(oldFinaleImage,"Replace legacy finale frame");
            oldFinaleImage.enabled=false;
        }
        foreach (var oldLabel in finale.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(oldLabel.gameObject,"Hide legacy finale copy");
            oldLabel.gameObject.SetActive(false);
        }
        var finaleRect=(RectTransform)finale;
        Undo.RecordObject(finaleRect,"Match the main menu framing");
        finaleRect.anchorMin=Vector2.zero; finaleRect.anchorMax=Vector2.one;
        finaleRect.offsetMin=finaleRect.offsetMax=Vector2.zero;
        var finaleActions=Stretch("SaveFinaleActions",finale);
        var finaleSheet=PlaceClassico(finaleActions,sourceTicket,sourceMat,sourcePrint,sourceShadow);
        var finaleCardGroup=Undo.AddComponent<CanvasGroup>(finaleSheet.gameObject);
        var finaleCopy=Print("FinaleHeadline",finaleSheet,0,109,636,56,43,"DEMO COMPLETATA!",font);
        finaleCopy.color=Red;
        var finaleSubtitle=Print("FinaleSubtitle",finaleSheet,0,64,625,34,21,
            "Grazie per aver giocato.",font,false);
        Image(Rect("Ink rule",finaleSheet,0,40,604,2),new Color32(162,122,66,235),false);
        var recap=Print("FinaleRecap",finaleSheet,0,10,604,30,17,"",font);
        var keep=FoilCell("ContinueAfterFinale",finaleSheet,0,-80,620,114,frame,sourceFoil);
        var main=FoilCell("MainMenuAfterFinale",finaleSheet,-159,-215,302,111,frame,sourceFoil);
        var quit=FoilCell("QuitAfterFinale",finaleSheet,159,-215,302,111,frame,sourceFoil);
        var keepLabel=Print("Label",keep.transform,0,0,583,85,31,"CONTINUA A GRATTARE",font);
        var mainLabel=Print("Label",main.transform,0,0,272,75,24,"MENU PRINCIPALE",font);
        var quitLabel=Print("Label",quit.transform,0,0,272,75,24,"ESCI DAL GIOCO",font);
        quitLabel.color=Red;

        var warn=Box("SaveWarning",owner.transform,0,459,750,54,Red);
        var warningLabel=Label("Warning",warn,0,0,710,50,24,"Salvataggio non riuscito. Riprova.",font,Cream);
        var view=owner.GetComponent<ScratchSlotMenuView>() ?? Undo.AddComponent<ScratchSlotMenuView>(owner.gameObject);
        Undo.RecordObject(view,"Wire save and finale actions");
        var refs=new SerializedObject(view);
        void Set(string key,UnityEngine.Object value) => refs.FindProperty(key).objectReferenceValue=value;
        void SetList<T>(string key,T[] entries) where T:UnityEngine.Object
        {
            var list=refs.FindProperty(key);
            list.arraySize=entries.Length;
            for (int i=0;i<entries.Length;i++) list.GetArrayElementAtIndex(i).objectReferenceValue=entries[i];
        }
        Set("slotPanel",page.gameObject); Set("deletePanel",delete.gameObject); Set("saveWarning",warn.gameObject);
        Set("title",title); Set("subheading",subheading); Set("backLabel",backLabel); Set("deletePrompt",deletePrompt);
        Set("cancelLabel",cancelLabel); Set("confirmLabel",confirmLabel); Set("warningLabel",warningLabel);
        Set("deleteHint",deleteHint); Set("deleteFill",deleteFill);
        Set("backButton",back); Set("cancelDelete",cancel); Set("confirmDelete",confirm);
        Set("finalePlay",keep); Set("finaleMenu",main); Set("finaleQuit",quit);
        Set("finalePlayLabel",keepLabel); Set("finaleMenuLabel",mainLabel); Set("finaleQuitLabel",quitLabel);
        Set("finaleTitle",finaleCopy); Set("finaleSubtitle",finaleSubtitle); Set("finaleRecap",recap);
        Set("finaleCard",finaleCardGroup);
        SetList("slotLabels",slotNames); SetList("slotDetails",details); SetList("slotDates",dates);
        SetList("actionLabels",actions); SetList("slotActionFoils",foils);
        SetList("deleteLabels",deleteLabels); SetList("slotButtons",slots); SetList("deleteButtons",deletes);
        refs.ApplyModifiedProperties();
        delete.gameObject.SetActive(false);
        page.gameObject.SetActive(false);
        warn.gameObject.SetActive(false);
    }

    private static void Clear(Transform parent,string name)
    {
        var old=parent.Find(name);
        if (old) Undo.DestroyObjectImmediate(old.gameObject);
    }

    private static Transform FindNamed(Transform parent,string name)
    {
        foreach (var t in parent.GetComponentsInChildren<Transform>(true)) if (t.name==name) return t;
        return null;
    }

    private static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var go=new GameObject(name,typeof(RectTransform)) { layer=parent.gameObject.layer };
        Undo.RegisterCreatedObjectUndo(go,"Create save menu object");
        var r=(RectTransform)go.transform;
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(w,h);
        return r;
    }

    private static RectTransform Stretch(string name,Transform parent)
    {
        var r=Rect(name,parent,0,0,0,0);
        r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one;
        r.offsetMin=r.offsetMax=Vector2.zero;
        return r;
    }

    private static RectTransform Box(string name,Transform parent,float x,float y,float w,float h,Color tint)
    {
        var r=Rect(name,parent,x,y,w,h);
        Image(r,tint,false);
        return r;
    }

    private static Image Image(RectTransform r,Color color,bool raycast)
    {
        var g=Undo.AddComponent<Image>(r.gameObject);
        g.color=color;
        g.raycastTarget=raycast;
        return g;
    }

    private static TMP_Text Label(string name,Transform parent,float x,float y,float w,float h,float size,
        string text,TMP_FontAsset font,Color tint)
    {
        var r=Rect(name,parent,x,y,w,h);
        var tmp=Undo.AddComponent<TextMeshProUGUI>(r.gameObject);
        tmp.font=font; tmp.fontSize=size; tmp.text=text; tmp.color=tint;
        tmp.alignment=TextAlignmentOptions.Center; tmp.raycastTarget=false;
        return tmp;
    }

    private static RectTransform PlaceClassico(Transform parent,Transform reference,Image oldMat,
        RawImage oldPrint,Image oldShadow,bool drawMat=true)
    {
        if (drawMat)
        {
            var mat=Image(Stretch("Original gameplay mat",parent),Color.white,true);
            mat.sprite=oldMat.sprite;
            mat.type=oldMat.type;
        }
        var rect=(RectTransform)reference;
        var ticket=Rect("Printed Classico",parent,0,0,rect.sizeDelta.x,rect.sizeDelta.y);
        ticket.localRotation=reference.localRotation;
        var shadowRef=oldShadow.rectTransform;
        var shadow=Image(Rect("Contact shadow",ticket,-2,-15,shadowRef.rect.width,shadowRef.rect.height),
            oldShadow.color,false);
        shadow.sprite=oldShadow.sprite;
        var print=Undo.AddComponent<RawImage>(Stretch("Classico artwork",ticket).gameObject);
        print.texture=oldPrint.texture; print.material=oldPrint.material;
        print.uvRect=oldPrint.uvRect;
        print.raycastTarget=false;
        ScratchClassicoPrintBaker.CopyStamps(rect,ticket);
        return ticket;
    }

    private static TMP_Text Print(string name,Transform parent,float x,float y,float w,float h,float size,
        string content,TMP_FontAsset font,bool strong=true)
    {
        var label=Label(name,parent,x,y,w,h,size,content,font,Ink);
        label.fontStyle=strong?FontStyles.Bold:FontStyles.Normal;
        label.characterSpacing=strong?1.1f:0f;
        return label;
    }

    private static RawImage MakeFoil(RectTransform parent,RawImage sharedFoil,float inset)
    {
        var center=Stretch("Classico silver foil",parent);
        center.offsetMin=new Vector2(inset,inset);
        center.offsetMax=new Vector2(-inset,-inset);
        var foil=Undo.AddComponent<RawImage>(center.gameObject);
        foil.texture=sharedFoil.texture;
        foil.material=sharedFoil.material;
        foil.raycastTarget=false;
        return foil;
    }

    private static Button FoilCell(string name,Transform parent,float x,float y,float w,float h,
        Sprite frame,RawImage sharedFoil)
    {
        var r=Rect(name,parent,x,y,w,h);
        var img=Image(r,new Color(.63f,.44f,.30f),true);
        img.sprite=frame;
        var frameType=frame!=null && frame.border.sqrMagnitude>0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        img.type=frameType;
        var foil=MakeFoil(r,sharedFoil,8);
        var button=Undo.AddComponent<Button>(r.gameObject);
        button.targetGraphic=foil;
        var colors=button.colors;
        colors.highlightedColor=new Color(1f,1f,.88f);
        colors.pressedColor=new Color(.83f,.77f,.64f);
        colors.selectedColor=new Color(1f,.94f,.79f);
        colors.disabledColor=new Color(.84f,.78f,.69f,1f);
        button.colors=colors;
        return button;
    }
}
#endif
