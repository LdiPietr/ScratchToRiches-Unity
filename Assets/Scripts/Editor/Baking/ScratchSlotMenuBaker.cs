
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
    private static readonly Color Gold=new Color32(185,146,78,255);
    private static readonly Color Paper=new Color32(225,206,167,255);
    private static readonly Color Red=new Color32(135,56,36,255);
    private static readonly Color Edge=new Color32(190,166,121,255);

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
        var titleTemplate=curtain.Find("MainMenu")?.GetComponentInChildren<TMP_Text>(true);
        var font=titleTemplate != null ? titleTemplate.font : TMP_Settings.defaultFontAsset;
        if (!font) throw new InvalidOperationException("Missing game font.");
        Clear(curtain,"SaveSlotPage");
        Clear(finale,"SaveFinaleActions");
        Clear(owner.transform,"SaveWarning");

        var page=Stretch("SaveSlotPage",curtain);
        var panel=Box("Printed save register",page,0,0,1192,626,Ink);
        Image(Rect("Paper",panel,0,0,1180,614),Cream,false);
        Image(Rect("Top rule",panel,0,208,1092,3),Gold,false);
        var title=Label("SlotHeading",panel,0,248,1120,66,50,"CONTINUA",font,Ink);
        var subheading=Label("SlotPrompt",panel,0,176,1120,45,24,"Scegli la partita da riprendere.",font,Ink);
        var slotNames=new TMP_Text[3];
        var details=new TMP_Text[3];
        var actions=new TMP_Text[3];
        var deleteLabels=new TMP_Text[3];
        var slots=new Button[3];
        var deletes=new Button[3];
        for (int i=0;i<3;i++)
        {
            var card=Box("Slot"+(i+1),panel,(i-1)*365,0,342,274,Paper);
            Image(Rect("Card rule",card,0,79,294,2),Gold,false);
            slotNames[i]=Label("Number",card,0,104,300,42,30,"PARTITA 0"+(i+1),font,Ink);
            details[i]=Label("Details",card,0,23,294,100,23,"Slot libero",font,Ink);
            slots[i]=Action("ChooseSlot"+(i+1),card,0,-57,294,52,"INIZIA",font,Ink,Cream,out actions[i]);
            deletes[i]=Action("DeleteSlot"+(i+1),card,0,-109,180,30,"ELIMINA",font,Paper,Red,out deleteLabels[i],18);
        }
        var back=Action("BackSlots",panel,0,-225,244,56,"INDIETRO",font,Ink,Cream,out var backLabel);
        var delete=Stretch("DeleteSlotConfirmation",page);
        Image(delete,new Color32(12,21,17,220),true);
        var deleteBox=Box("Delete card",delete,0,0,654,270,Cream);
        var deletePrompt=Label("Prompt",deleteBox,0,53,600,94,34,"ELIMINARE LA PARTITA?",font,Ink);
        var cancel=Action("CancelDelete",deleteBox,-138,-60,220,68,"ANNULLA",font,Ink,Cream,out var cancelLabel);
        var confirm=Action("ConfirmDelete",deleteBox,138,-60,220,68,"ELIMINA",font,Red,Cream,out var confirmLabel);

        var finaleActions=Rect("SaveFinaleActions",finale,0,-91,980,60);
        var finaleSubtitle=Label("FinaleSubtitle",finaleActions,0,105,914,46,26,
            "Il vero potere ti aspetta nel gioco completo.",font,Ink);
        var keep=Action("ContinueAfterFinale",finaleActions,-310,0,290,60,"CONTINUA A GRATTARE",font,Ink,Cream,out var keepLabel,21);
        var main=Action("MainMenuAfterFinale",finaleActions,0,0,290,60,"MENU PRINCIPALE",font,Ink,Cream,out var mainLabel,21);
        var quit=Action("QuitAfterFinale",finaleActions,310,0,290,60,"ESCI DAL GIOCO",font,Red,Cream,out var quitLabel,21);
        var oldFinaleButton=finale.GetComponent<Button>();
        if (oldFinaleButton != null)
        {
            Undo.RecordObject(oldFinaleButton,"Keep finale actions explicit");
            oldFinaleButton.interactable=false;
            oldFinaleButton.transition=Selectable.Transition.None;
        }
        var finaleCopy=finale.GetComponentInChildren<TMP_Text>(true);
        if (finaleCopy != null && !finaleCopy.transform.IsChildOf(finaleActions))
        {
            Undo.RecordObject(finaleCopy.rectTransform,"Make room for finale actions");
            Undo.RecordObject(finaleCopy,"Set finale headline");
            finaleCopy.rectTransform.anchoredPosition=new Vector2(0,77);
            finaleCopy.rectTransform.sizeDelta=new Vector2(914,68);
            finaleCopy.text="DEMO COMPLETATA!";
            finaleCopy.fontSize=44f;
            finaleCopy.alignment=TextAlignmentOptions.Center;
        }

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
        Set("backButton",back); Set("cancelDelete",cancel); Set("confirmDelete",confirm);
        Set("finalePlay",keep); Set("finaleMenu",main); Set("finaleQuit",quit);
        Set("finalePlayLabel",keepLabel); Set("finaleMenuLabel",mainLabel); Set("finaleQuitLabel",quitLabel);
        Set("finaleTitle",finaleCopy); Set("finaleSubtitle",finaleSubtitle);
        SetList("slotLabels",slotNames); SetList("slotDetails",details); SetList("actionLabels",actions);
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

    private static Button Action(string name,Transform parent,float x,float y,float w,float h,string text,
        TMP_FontAsset font,Color panel,Color ink,out TMP_Text label,int size=23)
    {
        var r=Rect(name,parent,x,y,w,h);
        var img=Image(r,panel,true);
        var button=Undo.AddComponent<Button>(r.gameObject);
        button.targetGraphic=img;
        var colors=button.colors;
        colors.highlightedColor=new Color(1f,1f,.88f);
        colors.pressedColor=new Color(.8f,.75f,.63f);
        colors.selectedColor=new Color(1f,.89f,.7f);
        button.colors=colors;
        var outline=Undo.AddComponent<Outline>(r.gameObject);
        outline.effectColor=Edge;
        outline.effectDistance=new Vector2(2,-2);
        label=Label("Label",r,0,0,w-16,h-4,size,text,font,ink);
        return button;
    }
}
#endif