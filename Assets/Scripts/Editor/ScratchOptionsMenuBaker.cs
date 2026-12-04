#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class ScratchOptionsMenuBaker
{
    private const string ScenePath = "Assets/Scenes/ScratchToRiches.unity";
    private const string Art = "Assets/Art/UI/VintageDesignSystem/";
    private static readonly Color Ink = new Color(.075f,.16f,.15f);
    private static readonly Color Cream = new Color(.97f,.94f,.85f);
    private static readonly Color Gold = new Color(.78f,.62f,.34f);
    private static readonly Color Bronze = new Color(.45f,.39f,.24f);
    private static TMP_FontAsset font;
    private static Material fontMaterial;
    private static Sprite backdrop, header, buttonFrame, wallet, track, thumb;
    private static Sprite logo, panelFrame, sectionPlate, chevron, primaryAction, secondaryAction;
    private const string Classic="Assets/Art/UI/S02_Classic/";
    private static TMP_Text[] labels, values, volumeValues;
    private static Button[] previous, next;
    private static Slider[] volumes;

    internal static string LastError { get; private set; }

    [MenuItem("Tools/Scratch to Riches/Bake Options Menu")]
    internal static void Bake() => TryBake();

    internal static ScratchOptionsMenu FindAuthoredController(Scene scene)
    {
        if(!scene.IsValid() || !scene.isLoaded) return null;
        return scene.GetRootGameObjects()
            .SelectMany(r=>r.GetComponentsInChildren<ScratchOptionsMenu>(true))
            .FirstOrDefault(c=>c.GetComponent<ScratchGameManager>()!=null);
    }

    private static bool Fail(string reason)
    {
        LastError=reason;
        Debug.LogError("OPTIONS BAKE FAIL: "+reason);
        return false;
    }

    internal static bool TryBake()
    {
        LastError=null;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return Fail("Stop Play Mode first.");
        }
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || scene.isDirty)
        {
            return Fail("Expected saved scene "+ScenePath+"; actual="+scene.path+"; dirty="+scene.isDirty);
        }
        var canvas = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Canvas>(true))
            .FirstOrDefault(c=>c.name=="Canvas" && c.GetComponent<ScratchGameManager>()!=null);
        if (canvas==null) return Fail("Game Canvas with ScratchGameManager not found in "+scene.path);
        var all = canvas.GetComponentsInChildren<Transform>(true);
        // The two authored frames are shared by gameplay/selection and skill tree.
        var frames=all.Where(t=>t.name=="MenuFrame").ToArray();
        var menuIcon=frames.FirstOrDefault()?.parent.Find("MenuIcon")?.GetComponent<Image>();
        var fontSource=all.FirstOrDefault(t=>t.name=="CurtainHeader")?.GetComponent<TMP_Text>();
        var backgroundSource=all.FirstOrDefault(t=>t.name=="VintageBackground")?.GetComponent<Image>();
        var headerSource=all.FirstOrDefault(t=>t.name=="SkillShopHeaderStrip")?.GetComponent<Image>();
        var logoSource=all.FirstOrDefault(t=>t.name=="SkillShopLogo")?.GetComponent<Image>();
        var sectionSource=all.FirstOrDefault(t=>t.name=="BranchHeaderPlate_0")?.GetComponent<Image>();
        var crt=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ScratchCRTController>(true)).FirstOrDefault();
        var missing=new System.Collections.Generic.List<string>();
        if(frames.Length!=2) missing.Add("MenuFrame count="+frames.Length+" (expected 2)");
        if(frames.Any(f=>f.GetComponent<Image>()==null)) missing.Add("MenuFrame Image");
        if(menuIcon==null || menuIcon.sprite==null) missing.Add("MenuIcon Image/sprite");
        if(fontSource==null) missing.Add("CurtainHeader TMP_Text");
        if(backgroundSource==null) missing.Add("VintageBackground Image");
        if(headerSource==null) missing.Add("SkillShopHeaderStrip Image");
        if(crt==null) missing.Add("ScratchCRTController");
        if(missing.Count>0) return Fail("Missing scene references: "+string.Join(", ",missing));
        font=fontSource.font; fontMaterial=fontSource.fontSharedMaterial;
        backdrop=backgroundSource.sprite; header=headerSource.sprite;
        buttonFrame=frames[0].GetComponent<Image>().sprite;
        wallet=LoadSprite("Wallet_Frame_9Slice.png");
        track=LoadSprite("Slider_Track_9Slice.png");
        thumb=LoadSprite("Slider_Thumb.png");
        logo=logoSource!=null?logoSource.sprite:null;
        sectionPlate=sectionSource!=null?sectionSource.sprite:null;
        panelFrame=AssetDatabase.LoadAssetAtPath<Sprite>(Classic+"Panels/SkillDetailsNeutralFrame.png");
        primaryAction=AssetDatabase.LoadAssetAtPath<Sprite>(Classic+"Panels/Reward_Primary_Normal.png");
        secondaryAction=AssetDatabase.LoadAssetAtPath<Sprite>(Classic+"Panels/Reward_Secondary_Normal.png");
        chevron=LoadSprite("Dropdown_Chevron.png");
        if(logo==null)missing.Add("SkillShopLogo sprite");
        if(sectionPlate==null)missing.Add("BranchHeaderPlate_0 sprite");
        if(panelFrame==null)missing.Add("SkillDetailsNeutralFrame sprite");
        if(primaryAction==null)missing.Add("Reward_Primary_Normal sprite");
        if(secondaryAction==null)missing.Add("Reward_Secondary_Normal sprite");
        if(chevron==null)missing.Add("Dropdown_Chevron sprite");
        if(font==null) missing.Add("CurtainHeader font asset");
        if(backdrop==null) missing.Add("VintageBackground sprite");
        if(header==null) missing.Add("SkillShopHeaderStrip sprite");
        if(buttonFrame==null) missing.Add("MenuFrame sprite");
        if(wallet==null) missing.Add(Art+"Wallet_Frame_9Slice.png");
        if(track==null) missing.Add(Art+"Slider_Track_9Slice.png");
        if(thumb==null) missing.Add(Art+"Slider_Thumb.png");
        if(missing.Count>0) return Fail("Missing art: "+string.Join(", ",missing));

        Undo.IncrementCurrentGroup();
        int undo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Bake Scratchaholic Options");
        string stage="create overlay";
        try
        {
            var old=canvas.transform.Find("OptionsOverlay");
            if(old!=null) Undo.DestroyObjectImmediate(old.gameObject);
            var controller=canvas.GetComponent<ScratchOptionsMenu>();
            if(controller==null) controller=Undo.AddComponent<ScratchOptionsMenu>(canvas.gameObject);
            Undo.RecordObject(controller,"Bind options scene references");
            labels=new TMP_Text[19]; values=new TMP_Text[4]; volumeValues=new TMP_Text[3];
            previous=new Button[4]; next=new Button[4]; volumes=new Slider[3];

            var root=Stretch("OptionsOverlay",canvas.transform);
            AddImage(root,new Color(0,0,0,0),null,true);
            var curtain=Stretch("OptionsCurtain",root);
            AddImage(curtain,Color.white,backdrop,true);
            var group=curtain.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts=true; group.interactable=true;
            var page=Stretch("OptionsPage",curtain);
            Box("Header",page,0,0,1920,128,Color.white,header,Image.Type.Tiled);
            var brand=Box("OptionsV2_Logo",page,52,10,620,96,Color.white,logo);
            brand.GetComponent<Image>().preserveAspect=true;
            labels[0]=Label("OptionsTitle",page,420,133,1080,78,"OPZIONI",42);
            Box("TitleRuleLeft",page,450,172,270,2,Bronze);
            Box("TitleRuleRight",page,1200,172,270,2,Bronze);
            // Same authored sprites, dimensions and top-right placement as the gameplay HUD.
            var sourceFrame=frames[0].GetComponent<Image>();
            var closeRect=Rect("CloseOptions",page,1766,24,96,78);
            var closeFrame=AddImage(closeRect,sourceFrame.color,sourceFrame.sprite,true,sourceFrame.type);
            closeFrame.pixelsPerUnitMultiplier=sourceFrame.pixelsPerUnitMultiplier;
            closeFrame.preserveAspect=sourceFrame.preserveAspect;
            var close=closeRect.gameObject.AddComponent<Button>();
            ConfigureButton(close,closeFrame);
            var closeIconRect=Rect("MenuIcon",closeRect,16,8,64,64);
            var closeIcon=AddImage(closeIconRect,menuIcon.color,menuIcon.sprite,false,menuIcon.type);
            closeIcon.preserveAspect=menuIcon.preserveAspect;

            var screen=Panel("DisplaySection",page,54,"SCHERMO",1);
            var audio=Panel("AudioSection",page,674,"AUDIO",5);
            var general=Panel("GeneralSection",page,1294,"GENERALE",9);
            Selector(screen,0,137,2,"RISOLUZIONE","1920 x 1080");
            Selector(screen,1,334,3,"CRT","RETRO");
            Selector(screen,2,531,4,"SCHERMO INTERO","SI");
            Volume(audio,0,137,6,"VOLUME GENERALE");
            Volume(audio,1,334,7,"VOLUME MUSICA");
            Volume(audio,2,531,8,"VOLUME SFX");
            Selector(general,3,137,10,"LINGUA","ITALIANO");
            var main=ActionButton("MainMenu",general,42,365,488,88,"MENU PRINCIPALE",32,primaryAction,out labels[11]);
            var exit=ActionButton("Exit",general,42,562,488,88,"ESCI",32,secondaryAction,out labels[12]);

            // A reversible interim title page; the production main menu is a separate task.
            var title=Stretch("MainMenuPreview",curtain);
            Box("Header",title,0,0,1920,128,Color.white,header,Image.Type.Tiled);
            var titleBrand=Box("Brand",title,500,165,920,180,Color.white,logo);
            titleBrand.GetComponent<Image>().preserveAspect=true;
            var resume=MakeButton("ContinueGame",title,650,420,620,104,"CONTINUA",38,out labels[13]);
            var titleOptions=MakeButton("TitleOptions",title,650,555,620,104,"OPZIONI",38,out labels[14]);
            var titleExit=MakeButton("TitleExit",title,650,690,620,104,"ESCI",38,out labels[15]);
            title.gameObject.SetActive(false);

            var confirm=Stretch("ExitConfirmation",curtain);
            AddImage(confirm,new Color(0,0,0,.82f),null,true);
            var dialog=Box("ConfirmPanel",confirm,540,350,840,380,Gold);
            Box("Inset",dialog,4,4,832,372,Ink);
            labels[16]=Label("Question",dialog,40,44,760,116,"USCIRE DAL GIOCO?",44,Gold);
            var cancel=MakeButton("Cancel",dialog,55,225,340,100,"ANNULLA",34,out labels[17]);
            var yes=MakeButton("ConfirmExit",dialog,445,225,340,100,"ESCI",34,out labels[18]);
            confirm.gameObject.SetActive(false);

            var open=frames.Select(t=>{
                var im=t.GetComponent<Image>(); Undo.RecordObject(im,"Enable options button raycast");
                im.raycastTarget=true;
                var b=t.GetComponent<Button>();
                if(b==null) b=Undo.AddComponent<Button>(t.gameObject);
                Undo.RecordObject(b,"Options button styling");
                ConfigureButton(b,im);
                return b;
            }).ToArray();

            stage="bind serialized references";
            var so=new SerializedObject(controller);
            Set(so,"overlay",root.gameObject); Set(so,"optionsPage",page.gameObject);
            Set(so,"titlePage",title.gameObject); Set(so,"exitConfirm",confirm.gameObject);
            Set(so,"curtain",curtain); Set(so,"curtainGroup",group);
            SetArray(so,"openButtons",open); SetArray(so,"previousButtons",previous); SetArray(so,"nextButtons",next);
            Set(so,"closeButton",close); Set(so,"mainMenuButton",main); Set(so,"exitButton",exit);
            Set(so,"resumeButton",resume); Set(so,"titleOptionsButton",titleOptions);
            Set(so,"titleExitButton",titleExit); Set(so,"cancelExitButton",cancel); Set(so,"confirmExitButton",yes);
            SetArray(so,"labels",labels); SetArray(so,"values",values);
            SetArray(so,"volumeValues",volumeValues); SetArray(so,"volumeSliders",volumes); Set(so,"crt",crt);
            so.ApplyModifiedPropertiesWithoutUndo();
            root.SetAsLastSibling(); root.gameObject.SetActive(false);
            stage="validate authored references";
            if(!ValidateAuthored(controller,out string validationError))
                throw new InvalidOperationException(validationError);
            stage="save scene";
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed: "+scene.path);
            Undo.CollapseUndoOperations(undo);
            Debug.Log("OPTIONS BAKE PASS: authored overlay saved to ScratchToRiches.unity; two menu buttons, 4 selectors, 3 native sliders, 19 bilingual labels, matching hamburger close button.");
            return true;
        }
        catch(Exception ex)
        {
            Undo.RevertAllDownToGroup(undo);
            Debug.LogException(ex);
            return Fail(stage+": "+ex.GetType().Name+": "+ex.Message);
        }
    }

    private static Sprite LoadSprite(string name)
    {
        string path=Art+name;
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if(sprite!=null)return sprite;
        if(!System.IO.File.Exists(path))return null;
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path) ??
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }

    internal static bool ValidateAuthored(ScratchOptionsMenu controller,out string error)
    {
        if(controller==null){error="Missing ScratchOptionsMenu on game Canvas";return false;}
        var so=new SerializedObject(controller);
        foreach(string field in new[]{"overlay","optionsPage","titlePage","exitConfirm","curtain","curtainGroup",
            "closeButton","mainMenuButton","exitButton","resumeButton","titleOptionsButton","titleExitButton",
            "cancelExitButton","confirmExitButton","crt"})
        {
            var p=so.FindProperty(field);
            if(p==null||p.objectReferenceValue==null){error="Missing reference: "+field;return false;}
        }
        var counts=new System.Collections.Generic.Dictionary<string,int>{
            {"openButtons",2},{"previousButtons",4},{"nextButtons",4},{"labels",19},
            {"values",4},{"volumeValues",3},{"volumeSliders",3}
        };
        foreach(var entry in counts)
        {
            var p=so.FindProperty(entry.Key);
            if(p==null||p.arraySize!=entry.Value){error="Invalid count: "+entry.Key;return false;}
            for(int i=0;i<p.arraySize;i++)
                if(p.GetArrayElementAtIndex(i).objectReferenceValue==null)
                {error="Missing reference: "+entry.Key+"["+i+"]";return false;}
        }
        var root=(GameObject)so.FindProperty("overlay").objectReferenceValue;
        var close=(Button)so.FindProperty("closeButton").objectReferenceValue;
        var page=(GameObject)so.FindProperty("optionsPage").objectReferenceValue;
        if(page.transform.Find("OptionsV2_Logo")==null)
        {error="Options V2 visual revision not baked";return false;}
        if(root.transform.parent!=controller.transform || root.activeSelf ||
            close.transform.Find("MenuIcon")==null)
        {error="Invalid overlay hierarchy, active state or hamburger";return false;}
        error=null;return true;
    }

    private static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var g=new GameObject(name,typeof(RectTransform)); g.layer=parent.gameObject.layer;
        g.transform.SetParent(parent,false);
        Undo.RegisterCreatedObjectUndo(g,"Create "+name);
        var r=(RectTransform)g.transform;
        r.anchorMin=r.anchorMax=new Vector2(0,1); r.pivot=new Vector2(0,1);
        r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(w,h); return r;
    }
    private static RectTransform Stretch(string name,Transform parent)
    {
        var r=Rect(name,parent,0,0,0,0);
        r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.pivot=new Vector2(.5f,.5f);
        r.offsetMin=r.offsetMax=Vector2.zero; return r;
    }
    private static Image AddImage(RectTransform r,Color color,Sprite sprite=null,bool ray=false,Image.Type type=Image.Type.Simple)
    {
        var im=r.gameObject.AddComponent<Image>(); im.sprite=sprite; im.color=color;
        im.raycastTarget=ray; im.type=type; return im;
    }
    private static RectTransform Box(string name,Transform p,float x,float y,float w,float h,Color color,Sprite sprite=null,Image.Type type=Image.Type.Simple)
    {
        var r=Rect(name,p,x,y,w,h); AddImage(r,color,sprite,false,type); return r;
    }
    private static TMP_Text Label(string name,Transform p,float x,float y,float w,float h,string s,float size,Color? color=null)
    {
        var r=Rect(name,p,x,y,w,h); var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font; t.fontSharedMaterial=fontMaterial; t.text=s; t.fontSize=size;
        t.fontStyle=FontStyles.Bold; t.color=color??Cream; t.alignment=TextAlignmentOptions.Center;
        t.enableAutoSizing=false; t.textWrappingMode=TextWrappingModes.NoWrap;
        t.raycastTarget=false; return t;
    }
    private static void ConfigureButton(Button b,Image im)
    {
        b.targetGraphic=im; b.transition=Selectable.Transition.ColorTint;
        var colors=b.colors; colors.normalColor=Color.white; colors.highlightedColor=new Color(1f,.94f,.80f);
        colors.pressedColor=new Color(.76f,.72f,.60f); colors.selectedColor=colors.highlightedColor;
        b.colors=colors; var nav=b.navigation; nav.mode=Navigation.Mode.None; b.navigation=nav;
    }
    private static Button MakeButton(string name,Transform p,float x,float y,float w,float h,string s,float size,out TMP_Text label)
    {
        var r=Rect(name,p,x,y,w,h); var im=AddImage(r,Color.white,buttonFrame,true,Image.Type.Sliced);
        var b=r.gameObject.AddComponent<Button>(); ConfigureButton(b,im);
        label=Label("Label",r,5,0,w-10,h,s,size); return b;
    }
    private static Button ActionButton(string name,Transform p,float x,float y,float w,float h,string title,float size,Sprite sprite,out TMP_Text label)
    {
        var r=Rect(name,p,x,y,w,h);
        var im=AddImage(r,Color.white,sprite,true,Image.Type.Simple);
        var b=r.gameObject.AddComponent<Button>(); ConfigureButton(b,im);
        label=Label("Label",r,12,0,w-24,h,title,size); return b;
    }
    private static Color SectionAccent(int index)
    {
        if(index==1)return new Color(.56f,.78f,.84f);
        if(index==5)return new Color(.66f,.84f,.65f);
        return new Color(.94f,.77f,.40f);
    }
    private static RectTransform Panel(string name,Transform p,float x,string title,int index)
    {
        var accent=SectionAccent(index);
        var plate=index==1?new Color(.15f,.28f,.31f):index==5?
            new Color(.17f,.30f,.22f):new Color(.31f,.26f,.16f);
        var r=Box(name,p,x,238,572,740,Color.white,panelFrame,Image.Type.Sliced);
        Box("SectionHeader",r,9,9,554,102,plate,sectionPlate,Image.Type.Sliced);
        // Flat cream pictograms deliberately follow the HUD hamburger, not the illustrated perk art.
        DrawSectionIcon(r,index,accent);
        labels[index]=Label("SectionTitle",r,100,19,450,80,title,36,accent);
        Box("AccentRule",r,30,110,512,3,accent);
        Box("Divider1",r,34,310,504,2,Bronze);
        Box("Divider2",r,34,507,504,2,Bronze);
        return r;
    }
    private static void DrawSectionIcon(Transform p,int index,Color accent)
    {
        var icon=Rect("SectionIcon",p,42,29,60,54);
        if(index==1)
        {
            Box("MonitorFrame",icon,2,2,56,39,accent);
            Box("Screen",icon,7,7,46,29,Ink);
            Box("Stand",icon,27,41,6,9,accent);
            Box("Base",icon,16,50,28,4,accent);
        }
        else if(index==5)
        {
            float[] heights={18,32,49,32,18};
            for(int i=0;i<5;i++)Box("Wave"+i,icon,3+i*11,(54-heights[i])/2,7,heights[i],accent);
        }
        else
        {
            for(int i=0;i<3;i++)
            {
                float y=9+i*18;
                Box("Rail"+i,icon,3,y,54,4,accent);
                Box("Knob"+i,icon,12+(i%2)*26,y-5,10,14,accent);
            }
        }
    }
    private static Button ArrowButton(string name,Transform p,float x,float y,bool left)
    {
        var r=Rect(name,p,x,y,66,74);
        var im=AddImage(r,Color.white,buttonFrame,true,Image.Type.Sliced);
        var button=r.gameObject.AddComponent<Button>(); ConfigureButton(button,im);
        var arrow=Box("Chevron",r,17,21,32,32,Cream,chevron);
        arrow.GetComponent<Image>().preserveAspect=true;
        // The source is a down-chevron. Rotate about its centre.
        arrow.pivot=new Vector2(.5f,.5f); arrow.anchoredPosition=new Vector2(33,-37);
        arrow.localEulerAngles=new Vector3(0,0,left?-90:90);
        return button;
    }
    private static void Selector(Transform p,int row,float y,int labelIndex,string title,string value)
    {
        labels[labelIndex]=Label("Label_"+row,p,40,y,492,48,title,30);
        previous[row]=ArrowButton("Previous_"+row,p,42,y+59,true);
        next[row]=ArrowButton("Next_"+row,p,464,y+59,false);
        Box("ValueFrame_"+row,p,118,y+59,336,74,Color.white,wallet,Image.Type.Sliced);
        values[row]=Label("Value_"+row,p,122,y+59,328,74,value,32);
    }
    private static void Volume(Transform p,int row,float y,int labelIndex,string title)
    {
        labels[labelIndex]=Label("VolumeLabel_"+row,p,40,y,492,48,title,30);
        // Label and number share the row's horizontal centre; the recessed rail is slimmer.
        volumeValues[row]=Label("VolumeValue_"+row,p,40,y+50,492,38,"100%",28,Gold);
        var r=Rect("VolumeSlider_"+row,p,46,y+99,480,48);
        AddImage(r,new Color(0,0,0,0),null,true);
        Box("Recess",r,0,10,480,28,Color.white,track,Image.Type.Sliced);
        Box("InnerRail",r,18,18,444,12,new Color(.12f,.18f,.15f));
        var area=Rect("FillArea",r,18,18,444,12);
        var fill=Stretch("Fill",area); AddImage(fill,Gold);
        Box("FillHighlight",fill,0,0,0,3,new Color(.95f,.79f,.43f)).anchorMax=new Vector2(1,1);
        // Stretch the highlight to the current native fill width, not the entire track.
        var highlight=(RectTransform)fill.Find("FillHighlight");
        highlight.anchorMin=new Vector2(0,1); highlight.anchorMax=Vector2.one;
        highlight.offsetMin=new Vector2(0,-3); highlight.offsetMax=Vector2.zero;
        var handleArea=Rect("HandleArea",r,18,0,444,48);
        var handle=Rect("Handle",handleArea,0,0,46,46);
        handle.anchorMin=new Vector2(1,0); handle.anchorMax=new Vector2(1,1);
        handle.pivot=new Vector2(.5f,.5f); handle.anchoredPosition=Vector2.zero;
        handle.sizeDelta=new Vector2(46,-2);
        var handleImage=AddImage(handle,Color.white,thumb,true);
        handleImage.preserveAspect=true;
        var slider=r.gameObject.AddComponent<Slider>(); slider.targetGraphic=handleImage;
        slider.fillRect=fill; slider.handleRect=handle; slider.direction=Slider.Direction.LeftToRight;
        slider.minValue=0; slider.maxValue=100; slider.wholeNumbers=true; slider.value=100;
        var nav=slider.navigation; nav.mode=Navigation.Mode.None; slider.navigation=nav;
        volumes[row]=slider;
        // Static tick marks below the track make the 0-100 range visually readable.
        for(int i=0;i<=10;i++)Box("Tick_"+i,r,17+i*44.4f,43,2,i%5==0?7:4,Bronze);
    }
    private static void Set(SerializedObject so,string field,UnityEngine.Object value)
    {
        var p=so.FindProperty(field); if(p==null||value==null)throw new InvalidOperationException("Missing reference: "+field);
        p.objectReferenceValue=value;
    }
    private static void SetArray<T>(SerializedObject so,string field,T[] array) where T:UnityEngine.Object
    {
        var p=so.FindProperty(field); if(p==null)throw new InvalidOperationException("Missing array: "+field);
        p.arraySize=array.Length;
        for(int i=0;i<array.Length;i++)
        {
            if(array[i]==null)throw new InvalidOperationException("Missing reference: "+field+"["+i+"]");
            p.GetArrayElementAtIndex(i).objectReferenceValue=array[i];
        }
    }
}
#endif
