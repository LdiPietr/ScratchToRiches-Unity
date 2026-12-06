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
    private static Sprite logo, panelFrame, sectionPlate, chevron, primaryAction, secondaryAction, resultFrame;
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
        resultFrame=AssetDatabase.LoadAssetAtPath<Sprite>(Classic+"Panels/ResultPopupFrame.png");
        if(resultFrame==null)missing.Add("ResultPopupFrame sprite");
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
            var brand=Box("OptionsV4_Logo",page,52,10,620,96,Color.white,logo);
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
            Selector(screen,2,531,4,"SCHERMO INTERO","SÌ");
            Volume(audio,0,137,6,"VOLUME GENERALE");
            Volume(audio,1,334,7,"VOLUME MUSICA");
            Volume(audio,2,531,8,"VOLUME SFX");
            Selector(general,3,137,10,"LINGUA","ITALIANO");
            var main=ActionButton("MainMenu",general,42,365,488,88,"MENU PRINCIPALE",32,primaryAction,out labels[11]);
            labels[11].color=Ink;
            var exit=ActionButton("Exit",general,42,562,488,88,"ESCI",32,secondaryAction,out labels[12]);

            var cursorImporter=AssetImporter.GetAtPath("Assets/Resources/ScratchCoinCursor.png") as TextureImporter;
            if(cursorImporter==null) throw new InvalidOperationException("Missing Classico scratch cursor");
            if(cursorImporter.textureType!=TextureImporterType.Cursor || !cursorImporter.isReadable ||
                cursorImporter.mipmapEnabled || cursorImporter.textureCompression!=TextureImporterCompression.Uncompressed)
            {
                cursorImporter.textureType=TextureImporterType.Cursor;
                cursorImporter.isReadable=true;
                cursorImporter.mipmapEnabled=false;
                cursorImporter.alphaIsTransparency=true;
                cursorImporter.textureCompression=TextureImporterCompression.Uncompressed;
                cursorImporter.SaveAndReimport();
            }
            // The Classico is a physical card on the same mat as the ticket pane.
            var title=Stretch("MainMenu",curtain);
            var mat=AssetDatabase.LoadAssetAtPath<Sprite>(Classic+"Background/Gameplay_Background_Matte.png");
            var print=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"MainMenu_Classico_Print.png");
            if(mat==null||print==null) throw new InvalidOperationException("Missing Classico print or gameplay mat");
            AddImage(Stretch("Original gameplay mat",title),Color.white,mat);
            var ticket=Rect("Printed ticket",title,564,90,792,900);
            ticket.anchorMin=ticket.anchorMax=new Vector2(.5f,.5f);
            ticket.pivot=new Vector2(.5f,.5f);
            ticket.anchoredPosition=Vector2.zero;
            ticket.localEulerAngles=new Vector3(0,0,2.2f);
            var shadow=AssetDatabase.LoadAssetAtPath<Sprite>(Classic+"Ticket/Ticket_Shadow.png");
            Box("Contact shadow",ticket,-16,-7,834,945,new Color(0f,.033f,.021f,.43f),shadow);
            var sheet=Stretch("Classico artwork",ticket).gameObject.AddComponent<RawImage>();
            sheet.texture=print;
            sheet.raycastTarget=false;

            // Inset the grid inside the measured cream well (x: 49–742, y: 296–819).
            // Equal 22px gutters and approximately 26px of paper on every outside edge.
            const float left=75f, right=407f, top=322f, bottom=568f;
            var newGame=TitleRow("NewGame",ticket,left,top,"NUOVA PARTITA",out var newGameLabel,true);
            var foil=MakeMenuFoil((RectTransform)newGame.transform);
            newGameLabel.transform.SetAsLastSibling();
            var resume=TitleRow("ContinueGame",ticket,right,top,"CONTINUA",out labels[13],locked:true);
            var titleOptions=TitleRow("TitleOptions",ticket,left,bottom,"OPZIONI",out labels[14]);
            var titleExit=TitleRow("TitleExit",ticket,right,bottom,"ESCI",out labels[15]);
            var resumeFoil=MakeMenuFoil((RectTransform)resume.transform);
            var optionsFoil=MakeMenuFoil((RectTransform)titleOptions.transform);
            var exitFoil=MakeMenuFoil((RectTransform)titleExit.transform);
            labels[13].transform.SetAsLastSibling();
            labels[14].transform.SetAsLastSibling();
            labels[15].transform.SetAsLastSibling();
            LinkTitleButtons(newGame,resume,titleOptions,titleExit);
            title.gameObject.SetActive(false);

            var confirm=Stretch("ExitConfirmation",curtain);
            AddImage(confirm,new Color(0,0,0,.82f),null,true);
            var dialog=Box("ConfirmPanel",confirm,540,350,840,380,Color.white,resultFrame,
                resultFrame.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple);
            Box("ConfirmDivider",dialog,80,183,680,3,Gold);
            labels[16]=Label("Question",dialog,60,48,720,112,"USCIRE DAL GIOCO?",44,Gold);
            var cancel=ActionButton("Cancel",dialog,60,225,330,92,"ANNULLA",32,secondaryAction,out labels[17]);
            var yes=ActionButton("ConfirmExit",dialog,450,225,330,92,"ESCI",32,primaryAction,out labels[18]);
            labels[18].color=Ink;
            confirm.gameObject.SetActive(false);
            var arrival=Stretch("Channel arrival veil",curtain);
            var signal=AddImage(arrival,Color.white,null,true);
            arrival.gameObject.SetActive(false);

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
            Set(so,"newGameButton",newGame); Set(so,"newGameLabel",newGameLabel);
            Set(so,"titleFoil",foil); Set(so,"titleResumeFoil",resumeFoil); Set(so,"titleOptionsFoil",optionsFoil); Set(so,"titleExitFoil",exitFoil); Set(so,"startupSignalVeil",signal); Set(so,"printedTicket",ticket);
            Set(so,"resumeButton",resume); Set(so,"titleOptionsButton",titleOptions);
            Set(so,"titleExitButton",titleExit); Set(so,"cancelExitButton",cancel); Set(so,"confirmExitButton",yes);
            SetArray(so,"labels",labels); SetArray(so,"values",values);
            SetArray(so,"volumeValues",volumeValues); SetArray(so,"volumeSliders",volumes); Set(so,"crt",crt);
            so.ApplyModifiedPropertiesWithoutUndo();
            root.SetAsLastSibling(); root.gameObject.SetActive(false);
            ScratchSlotMenuBaker.Bake(controller);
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
            "cancelExitButton","confirmExitButton","newGameButton","newGameLabel","titleFoil","titleResumeFoil","titleOptionsFoil","titleExitFoil","startupSignalVeil","printedTicket","crt"})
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
        if(page.transform.Find("OptionsV4_Logo")==null)
        {error="Options V4 visual revision not baked";return false;}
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
    private static Button TitleRow(string name,Transform parent,float x,float y,string text,
        out TMP_Text label,bool primary=false,bool locked=false)
    {
        const float width=310,height=224;
        var frame=AssetDatabase.LoadAssetAtPath<Sprite>(Classic+"Ticket/Cell_Frame.png");
        if(frame==null) throw new InvalidOperationException("Missing Classico cell frame");
        var row=Rect(name,parent,x,y,width,height);
        var hit=AddImage(row,new Color(.63f,.44f,.30f),frame,true);
        row.gameObject.AddComponent<CanvasGroup>();
        var b=row.gameObject.AddComponent<Button>(); ConfigureButton(b,hit);
        var states=b.colors;
        states.normalColor=primary?new Color(.98f,.95f,.81f):new Color(.84f,.85f,.73f);
        states.highlightedColor=new Color(1.0f,.97f,.76f);
        states.selectedColor=new Color(1.0f,.97f,.76f);
        states.pressedColor=new Color(.85f,.75f,.48f);
        states.disabledColor=locked?new Color(.56f,.59f,.51f):states.normalColor;
        states.colorMultiplier=1.15f;
        b.colors=states;
        label=Label("Label",row,23,0,width-46,height,text,27,
            locked?new Color(.40f,.35f,.27f):new Color(.092f,.16f,.12f));
        label.characterSpacing=1.1f;
        return b;
    }

    private static RawImage FoilTexture(RectTransform rect)
    {
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Classic+"Ticket/ScratchCover_Classic.png");
        if(texture==null) throw new InvalidOperationException("Missing Classico silver foil");
        var foil=rect.gameObject.AddComponent<RawImage>();
        foil.texture=texture; foil.raycastTarget=false;
        return foil;
    }

    private static RawImage MakeMenuFoil(RectTransform row)
    {
        const string materialPath=Art+"MainMenu_TitleFoil.mat";
        var shader=Shader.Find("Scratchaholic/UI/Title Foil");
        if(shader==null) throw new InvalidOperationException("Missing Classico foil shader");
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null)
        {
            material=new Material(shader);
            AssetDatabase.CreateAsset(material,materialPath);
        }
        var foil=FoilTexture(Rect("Classico silver foil",row,9,9,row.sizeDelta.x-18,row.sizeDelta.y-18));
        foil.material=material;
        return foil;
    }

    private static void LinkTitleButtons(params Button[] buttons)
    {
        for (int i=0;i<buttons.Length;i++)
        {
            var nav=buttons[i].navigation;
            nav.mode=Navigation.Mode.Explicit;
            nav.selectOnLeft=buttons[(i+buttons.Length-1)%buttons.Length];
            nav.selectOnRight=buttons[(i+1)%buttons.Length];
            nav.selectOnUp=buttons[(i+2)%buttons.Length];
            nav.selectOnDown=nav.selectOnUp;
            buttons[i].navigation=nav;
        }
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
        // Keep the original frame and add a restrained inset brass keyline.
        var edge=new Color(.64f,.52f,.31f);
        Box("V4_ColumnEdgeTop",r,24,5,524,2,edge);
        Box("V4_ColumnEdgeBottom",r,24,733,524,2,edge);
        Box("V4_ColumnEdgeLeft",r,5,24,2,692,edge);
        Box("V4_ColumnEdgeRight",r,565,24,2,692,edge);
        Box("SectionHeader",r,9,9,554,102,plate,sectionPlate,Image.Type.Sliced);
        // Author the badge and label once; fit their combined bounds to the
        // panel centre using the actual glyph width, not an arbitrary text cell.
        var lockup=Rect("SectionLockup",r,112,19,348,80);
        DrawSectionIcon(lockup,index,accent);
        labels[index]=Label("SectionTitle",lockup,84,0,264,80,title,36,accent);
        labels[index].alignment=TextAlignmentOptions.MidlineLeft;
        ScratchOptionsMenu.CenterSectionTitle(labels[index]);
        Box("AccentRule",r,30,110,512,3,accent);
        Box("Divider1",r,34,310,504,2,Bronze);
        Box("Divider2",r,34,507,504,2,Bronze);
        return r;
    }
    private static void DrawSectionIcon(Transform p,int index,Color accent)
    {
        // Scene-authored enamel badges: dark inset, brass edge, engraved two-tone marks.
        var icon=Rect("SectionIcon",p,4,6,68,68);
        Box("Badge",icon,0,0,68,68,Color.white,wallet,Image.Type.Sliced);
        Box("BadgeInset",icon,7,7,54,54,Ink);
        var glint=Color.Lerp(accent,Cream,.45f);
        if(index==1)
        {
            Box("Cabinet",icon,12,16,44,35,accent);
            Box("Glass",icon,16,20,28,25,Ink);
            Box("GlassGlint",icon,19,23,22,2,glint);
            for(int i=0;i<3;i++)Box("Scan"+i,icon,19,29+5*i,22,1,accent);
            Box("Dial1",icon,48,22,5,5,Gold);
            Box("Dial2",icon,48,32,5,5,Gold);
            Box("FeetL",icon,16,51,8,4,Gold);
            Box("FeetR",icon,44,51,8,4,Gold);
        }
        else if(index==5)
        {
            Box("RadioCase",icon,12,17,44,35,accent);
            Box("Grille",icon,16,21,24,27,Ink);
            for(int i=0;i<5;i++)Box("Grille"+i,icon,19,24+i*4,18,2,glint);
            Box("Dial",icon,44,23,8,8,Gold);
            Box("DialInset",icon,46,25,4,4,Ink);
            Box("Tuning",icon,44,38,8,5,Gold);
            Box("Antenna",icon,19,12,29,3,Gold).localEulerAngles=new Vector3(0,0,12);
        }
        else
        {
            for(int i=0;i<3;i++)
            {
                float y=19+i*15;
                Box("Rail"+i,icon,13,y,42,4,accent);
                float x=17+(i%2)*22;
                Box("Knob"+i,icon,x,y-4,9,12,Gold);
                Box("KnobGlint"+i,icon,x+1,y-3,2,10,glint);
            }
        }
    }
    private static Button ArrowButton(string name,Transform p,float x,float y,bool left)
    {
        var r=Rect(name,p,x,y,76,58);
        // Inset the interactive background inside the shared frame's gold border.
        var im=AddImage(r,new Color(.16f,.24f,.20f,1f),null,true);
        var button=r.gameObject.AddComponent<Button>(); ConfigureButton(button,im);
        var arrow=Box("Chevron",r,18,9,40,40,Cream,chevron);
        arrow.GetComponent<Image>().preserveAspect=true;
        arrow.pivot=new Vector2(.5f,.5f); arrow.anchoredPosition=new Vector2(38,-29);
        arrow.localEulerAngles=new Vector3(0,0,left?-90:90);
        return button;
    }
    private static void Selector(Transform p,int row,float y,int labelIndex,string title,string value)
    {
        labels[labelIndex]=Label("Label_"+row,p,40,y,492,48,title,30);
        var frame=Box("SelectorFrame_"+row,p,42,y+59,488,74,Color.white,wallet,Image.Type.Sliced);
        Box("SelectorInset",frame,8,8,472,58,Ink);
        previous[row]=ArrowButton("Previous_"+row,frame,8,8,true);
        next[row]=ArrowButton("Next_"+row,frame,404,8,false);
        Box("LeftDivider",frame,84,10,2,54,Gold);
        Box("RightDivider",frame,402,10,2,54,Gold);
        values[row]=Label("Value_"+row,frame,86,0,316,74,value,32);
        // Reuse the exact original sprite for a topmost uninterrupted border.
        // A sliced image without its centre does not hide any control or value.
        var rim=Box("V4_ContinuousRim",frame,0,0,488,74,Color.white,wallet,Image.Type.Sliced);
        var rimImage=rim.GetComponent<Image>();
        rimImage.fillCenter=false;
        rimImage.raycastTarget=false;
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
        for(int i=0;i<=10;i++)Box("Tick_"+i,r,17+i*44.4f,54,i%5==0?4:3,i%5==0?12:7,i%5==0?Gold:new Color(.65f,.56f,.38f));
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
