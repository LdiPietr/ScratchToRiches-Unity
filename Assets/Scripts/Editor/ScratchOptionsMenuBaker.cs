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
            labels[0]=Label("OptionsTitle",page,420,15,1080,100,"OPZIONI",56);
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
            Selector(screen,0,135,2,"RISOLUZIONE","1920 x 1080");
            Selector(screen,1,361,3,"CRT","RETRO");
            Selector(screen,2,587,4,"SCHERMO INTERO","SI");
            Volume(audio,0,135,6,"VOLUME GENERALE");
            Volume(audio,1,361,7,"VOLUME MUSICA");
            Volume(audio,2,587,8,"VOLUME SFX");
            Selector(general,3,135,10,"LINGUA","ITALIANO");
            var main=MakeButton("MainMenu",general,42,394,488,100,"MENU PRINCIPALE",32,out labels[11]);
            var exit=MakeButton("Exit",general,42,620,488,100,"ESCI",32,out labels[12]);

            // A reversible interim title page; the production main menu is a separate task.
            var title=Stretch("MainMenuPreview",curtain);
            Box("Header",title,0,0,1920,128,Color.white,header,Image.Type.Tiled);
            Label("Brand",title,360,182,1200,155,"SCRATCHAHOLIC!",80,Gold);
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
    private static RectTransform Panel(string name,Transform p,float x,string title,int index)
    {
        var r=Box(name,p,x,176,572,804,Gold);
        Box("Body",r,3,3,566,798,Ink);
        Box("SectionHeader",r,12,12,548,86,Color.white,header,Image.Type.Tiled);
        labels[index]=Label("SectionTitle",r,26,17,520,72,title,40,Gold);
        Box("Divider1",r,34,326,504,2,Bronze); Box("Divider2",r,34,552,504,2,Bronze);
        return r;
    }
    private static void Selector(Transform p,int row,float y,int labelIndex,string title,string value)
    {
        labels[labelIndex]=Label("Label_"+row,p,40,y,492,50,title,30);
        previous[row]=MakeButton("Previous_"+row,p,42,y+63,66,74,"<",42,out _);
        next[row]=MakeButton("Next_"+row,p,464,y+63,66,74,">",42,out _);
        Box("ValueFrame_"+row,p,118,y+63,336,74,Color.white,wallet,Image.Type.Sliced);
        values[row]=Label("Value_"+row,p,122,y+63,328,74,value,32);
    }
    private static void Volume(Transform p,int row,float y,int labelIndex,string title)
    {
        labels[labelIndex]=Label("VolumeLabel_"+row,p,40,y,492,50,title,30);
        volumeValues[row]=Label("VolumeValue_"+row,p,40,y+54,492,44,"100%",30,Gold);
        var r=Rect("VolumeSlider_"+row,p,46,y+111,480,42);
        AddImage(r,Color.white,track,true,Image.Type.Sliced);
        var area=Rect("FillArea",r,18,8,444,26);
        var fill=Stretch("Fill",area); AddImage(fill,Gold);
        var handleArea=Rect("HandleArea",r,18,0,444,42);
        var handle=Rect("Handle",handleArea,0,0,42,42);
        handle.anchorMin=new Vector2(1,0); handle.anchorMax=new Vector2(1,1);
        handle.pivot=new Vector2(.5f,.5f); handle.anchoredPosition=Vector2.zero;
        handle.sizeDelta=new Vector2(42,0);
        var handleImage=AddImage(handle,Color.white,thumb,true);
        var slider=r.gameObject.AddComponent<Slider>(); slider.targetGraphic=handleImage;
        slider.fillRect=fill; slider.handleRect=handle; slider.direction=Slider.Direction.LeftToRight;
        slider.minValue=0; slider.maxValue=100; slider.wholeNumbers=true; slider.value=100;
        var nav=slider.navigation; nav.mode=Navigation.Mode.None; slider.navigation=nav;
        volumes[row]=slider;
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
