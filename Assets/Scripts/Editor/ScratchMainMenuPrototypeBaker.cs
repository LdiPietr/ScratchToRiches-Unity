#if UNITY_EDITOR
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class ScratchMainMenuPrototypeBaker
{
    private const string Root = "Assets/MainMenuPrototype";
    private const string Generated = Root + "/Generated";
    private const string ScenePath = Root + "/MainMenuPrototype.unity";
    private const string QaKey = "Scratchaholic.MainMenuPrototype.QA";

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/1 - Bake scene")]
    private static void BakeMenu() { Bake(); }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/2 - Play manual")]
    private static void PlayManual() { Play(false); }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/3 - Run visual QA")]
    private static void RunQA() { Play(true); }

    private static void Play(bool qa)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(ScenePath))
        {
            if (!Bake()) return;
        }
        else if (SceneManager.GetActiveScene().path != ScenePath || SceneManager.sceneCount != 1)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        if (SceneManager.GetActiveScene().isDirty)
        {
            Debug.LogError("Save the prototype scene before testing.");
            return;
        }
        EditorPrefs.SetBool(QaKey, qa);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.isPlaying = true;
    }

    private static bool Bake()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        Directory.CreateDirectory(Generated);
        AssetDatabase.Refresh();
        var font = TMP_Settings.defaultFontAsset;
        if (font == null)
            font = AssetDatabase.FindAssets("t:TMP_FontAsset")
                .Select(guid => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault(f => f != null && f.material != null);
        if (font == null)
        {
            Debug.LogError("Prototype requires an existing TextMeshPro font asset.");
            return false;
        }
        if (Shader.Find("Standard") == null || Shader.Find("Unlit/Texture") == null ||
            Shader.Find("Unlit/Color") == null || Shader.Find("Unlit/Transparent") == null)
        {
            Debug.LogError("Prototype requires the Built-in renderer shaders.");
            return false;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.075f, .073f, .066f);
        RenderSettings.fog = false;

        var stage = new GameObject("Main Menu Prototype").transform;
        var tv = Child(stage, "CRT cabinet", Vector3.zero);
        var room = Child(stage, "Dark room", Vector3.zero);
        var fx = Child(stage, "Atmosphere", Vector3.zero);

        Material wall = Mat("Wall", "Standard", new Color(.045f, .047f, .042f), null, .07f);
        Material wood = Mat("Table", "Standard", new Color(.115f, .076f, .041f), null, .16f);
        Material body = Mat("Cabinet", "Standard", new Color(.26f, .24f, .205f), null, .28f);
        Material bezel = Mat("Bezel", "Standard", new Color(.105f, .11f, .103f), null, .23f);
        Material rubber = Mat("Rubber", "Standard", new Color(.035f, .039f, .038f), null, .1f);
        Material button = Mat("Button", "Standard", new Color(.29f, .28f, .24f), null, .35f);
        Material glass = Mat("ScreenOff", "Unlit/Texture", Color.white, Texture("Off", 512, 384, (u,v) =>
        {
            float reflection = Mathf.Exp(-Mathf.Pow((u-.26f)*3.3f,2)-Mathf.Pow((v-.78f)*5f,2)) * .10f;
            float vignette = Mathf.Clamp01(1f - .8f * ((u-.5f)*(u-.5f)+(v-.5f)*(v-.5f)));
            return new Color(.023f+reflection, .035f+reflection, .034f+reflection*.9f)*vignette + new Color(0,0,0,1);
        }));
        Material on = Mat("ScreenOn", "Unlit/Texture", Color.white, Texture("On", 512, 384, (u,v) =>
        {
            float falloff = Mathf.Clamp01(1f - 1.65f*((u-.5f)*(u-.5f)+(v-.5f)*(v-.5f)));
            float grain = Mathf.PerlinNoise(u*118f,v*113f)*.018f;
            return new Color(.035f+grain, .135f*falloff+grain, .09f*falloff+grain, 1);
        }));
        Material glowOff = Mat("PowerOff", "Unlit/Color", new Color(.17f,.12f,.045f));
        Material glowOn = Mat("PowerOn", "Unlit/Color", new Color(1f,.77f,.31f));
        Material boot = Mat("Boot", "Unlit/Color", new Color(.67f,.98f,.77f));
        Material stripes = Mat("Scanlines", "Unlit/Transparent", Color.white, Texture("Scanlines", 64, 384,
            (u,v) => new Color(0,0,0, Mathf.FloorToInt(v*384f)%3 == 0 ? .19f : 0f)));
        Material smoke = Mat("Smoke", "Unlit/Transparent", Color.white, Texture("Smoke", 256, 256, (u,v) =>
        {
            float x=(u-.5f)*2f, y=(v-.5f)*2f;
            float edge=Mathf.Pow(Mathf.Clamp01(1-x*x-y*y), 2f);
            float n=Mathf.PerlinNoise(u*4f+5f,v*5f+7f)*.65f+
                Mathf.PerlinNoise(u*10f+19f,v*9f+3f)*.35f;
            return new Color(.75f,.75f,.68f, edge*Mathf.Pow(n,1.6f)*.30f);
        }));
        Material beam = Mat("Light shaft", "Unlit/Transparent", Color.white, Texture("Beam", 128, 256, (u,v) =>
        {
            float width=Mathf.Lerp(.48f,.05f,v);
            float inside=Mathf.Clamp01(1-Mathf.Abs(u-.5f)/width);
            float alpha=inside*inside*Mathf.Sin(v*Mathf.PI)*.18f;
            return new Color(.89f,.78f,.52f,alpha);
        }));

        Box(room, "Rear wall", new Vector3(0,3.8f,3.5f), new Vector3(18,8,.35f), wall);
        Box(room, "Floor", new Vector3(0,-.08f,0), new Vector3(18,.15f,18), wall);
        Box(room, "Tabletop", new Vector3(0,.40f,.25f), new Vector3(5.4f,.20f,2.4f), wood);
        Box(room, "Left support", new Vector3(-2.2f,.15f,.25f), new Vector3(.3f,.30f,1.8f), wood);
        Box(room, "Right support", new Vector3(2.2f,.15f,.25f), new Vector3(.3f,.30f,1.8f), wood);

        Box(tv, "Back shell", new Vector3(0,1.94f,.22f), new Vector3(3.77f,2.69f,1.55f), body);
        Box(tv, "Front casing", new Vector3(0,1.94f,-.70f), new Vector3(4.10f,2.88f,.30f), body);
        Box(tv, "Lower lip", new Vector3(0,.60f,-.79f), new Vector3(3.97f,.20f,.24f), bezel);
        Box(tv, "Left foot", new Vector3(-1.45f,.51f,.20f), new Vector3(.48f,.12f,.9f), rubber);
        Box(tv, "Right foot", new Vector3(1.45f,.51f,.20f), new Vector3(.48f,.12f,.9f), rubber);
        Box(tv, "Recessed bezel", new Vector3(-.37f,2.03f,-.875f), new Vector3(3.22f,2.43f,.12f), bezel);
        Box(tv, "Glass surround", new Vector3(-.37f,2.03f,-.946f), new Vector3(3.05f,2.27f,.045f), rubber);

        Transform centre = Child(stage, "Camera framing anchor", new Vector3(0,1.94f,-.94f));
        Transform display = Child(tv, "Glass screen anchor", new Vector3(-.37f,2.03f,-.975f));
        Renderer screen = Quad(tv, "4:3 CRT glass", display.localPosition, new Vector2(2.94f,2.16f), glass).GetComponent<Renderer>();
        var overlay = Quad(tv, "CRT scanlines", display.localPosition+Vector3.back*.035f, new Vector2(2.94f,2.16f), stripes);
        var bootRoot = Child(tv, "CRT boot extent", display.localPosition+Vector3.back*.035f);
        bootRoot.localScale = new Vector3(2.94f,2.16f,1);
        var bootLine = Quad(bootRoot, "CRT ignition", Vector3.zero, Vector2.one, boot);

        Box(tv, "Controls inset", new Vector3(1.50f,1.94f,-.88f), new Vector3(.67f,2.35f,.13f), bezel);
        for (int i=0;i<11;i++)
            Box(tv, "Speaker vent "+i, new Vector3(1.50f,2.90f-i*.104f,-.958f),
                new Vector3(.49f,.043f,.025f), rubber);
        var power = Box(tv, "Clickable power button", new Vector3(1.50f,1.02f,-1.00f),
            new Vector3(.37f,.30f,.14f), button, true);
        var led = Box(tv, "Power LED", new Vector3(1.50f,1.25f,-1.015f),
            new Vector3(.20f,.048f,.07f), glowOff).GetComponent<Renderer>();

        var cameraObject = new GameObject("Intro camera");
        cameraObject.tag = "MainCamera";
        var view = cameraObject.AddComponent<Camera>();
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(.012f,.014f,.012f);
        view.fieldOfView = 40f;
        view.nearClipPlane = .03f;
        view.farClipPlane = 80f;
        view.transform.position = centre.position+new Vector3(-.85f,.35f,-8.6f);
        view.transform.LookAt(centre.position);

        var canvas = WorldCanvas(tv, "Screen content", display.localPosition+Vector3.back*.020f,
            new Vector2(800,588), 2.94f/800f, view);
        var title = Group(canvas.transform, "Title group");
        Label(title.transform, "Temporary game logo", "SCRATCHAHOLIC", new Vector2(0,28),
            new Vector2(750,145), font, 72f, new Color(.98f,.79f,.38f), FontStyles.Bold);
        var prompt = Label(title.transform, "Start prompt", "PREMI UN TASTO PER INIZIARE", new Vector2(0,-100),
            new Vector2(740,60), font, 29f, new Color(.83f,.89f,.78f), FontStyles.Normal);
        var menu = Group(canvas.transform, "Menu placeholder");
        Label(menu.transform, "Placeholder title", "SCRATCHAHOLIC", new Vector2(0,83),
            new Vector2(750,92), font, 59f, new Color(.98f,.79f,.38f), FontStyles.Bold);
        Label(menu.transform, "Placeholder only", "MAIN MENU", new Vector2(0,-30),
            new Vector2(690,75), font, 38f, new Color(.83f,.89f,.78f), FontStyles.Normal);
        var controls = WorldCanvas(tv, "Physical controls", new Vector3(1.50f,1.02f,-1.09f),
            new Vector2(200,150), .0032f, view);
        Label(controls.transform, "Power symbol", "I / O", Vector2.zero, new Vector2(100,50), font, 28f,
            new Color(.87f,.82f,.65f), FontStyles.Bold);
        var hint = Label(controls.transform, "Power hint", "ACCENDI", new Vector2(0,-65), new Vector2(210,38),
            font, 22f, new Color(1f,.79f,.35f), FontStyles.Bold);

        var lightObject = Child(stage, "Single overhead spotlight", new Vector3(-2.3f,5.9f,-2.5f));
        lightObject.LookAt(new Vector3(0,1.75f,-.32f));
        var spot = lightObject.gameObject.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1f,.85f,.65f);
        spot.intensity = 3.0f;
        spot.range = 12f;
        spot.spotAngle = 53f;
        spot.shadows = LightShadows.Soft;

        var shaft = Quad(fx, "Visible light shaft", new Vector3(-1.22f,3.70f,.85f),
            new Vector2(4.8f,5.0f), beam);
        shaft.transform.localRotation = Quaternion.Euler(0,0,28f);
        var smokePositions = new[]
        {
            new Vector3(-2.2f,2.8f,-1.30f), new Vector3(2.4f,1.05f,-1.45f),
            new Vector3(-1.3f,3.5f,-1.40f), new Vector3(.35f,.85f,-1.55f),
            new Vector3(2.3f,3.2f,-1.0f), new Vector3(-.4f,2.0f,.9f)
        };
        var clouds = smokePositions.Select((pos,i) =>
            Quad(fx, "Drifting smoke "+i, pos, new Vector2(3.2f+i*.12f,1.25f+i*.08f), smoke).transform).ToArray();

        var controller = stage.gameObject.AddComponent<ScratchMainMenuPrototype>();
        controller.view=view;
        controller.tvCentre=centre;
        controller.screenCentre=display;
        controller.screen=screen;
        controller.powerGlow=led;
        controller.powerButton=power.GetComponent<Collider>();
        controller.screenOff=glass;
        controller.screenOn=on;
        controller.glowOff=glowOff;
        controller.glowOn=glowOn;
        controller.titleGroup=title;
        controller.menuGroup=menu;
        controller.bootLine=bootLine;
        controller.scanlines=overlay;
        controller.prompt=prompt;
        controller.powerHint=hint;
        controller.smoke=clouds;
        title.SetActive(false);
        menu.SetActive(false);
        bootLine.SetActive(false);
        overlay.SetActive(false);
        hint.gameObject.SetActive(false);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("Could not save main menu prototype scene.");
            return false;
        }
        Selection.activeGameObject=stage.gameObject;
        Debug.Log("Main menu prototype baked: "+ScenePath+" | Gameplay scene untouched.");
        return true;
    }

    private static Transform Child(Transform parent, string name, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=pos;
        return t;
    }

    private static Material Mat(string name, string shader, Color color, Texture texture=null, float gloss=0f)
    {
        string path=Generated+"/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat==null)
        {
            mat=new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(mat,path);
        }
        mat.shader=Shader.Find(shader);
        if (mat.HasProperty("_Color")) mat.color=color;
        if (mat.HasProperty("_MainTex")) mat.mainTexture=texture;
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",gloss);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D Texture(string name, int w, int h, System.Func<float,float,Color> pixel)
    {
        string path=Generated+"/"+name+".asset";
        var generated=new Texture2D(w,h,TextureFormat.RGBA32,false);
        generated.name=name;
        generated.wrapMode=TextureWrapMode.Clamp;
        generated.filterMode=name=="Scanlines"?FilterMode.Point:FilterMode.Bilinear;
        var colors=new Color[w*h];
        for (int y=0;y<h;y++)
            for (int x=0;x<w;x++)
                colors[y*w+x]=pixel((x+.5f)/w,(y+.5f)/h);
        generated.SetPixels(colors);
        generated.Apply(false,false);
        var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing==null)
        {
            AssetDatabase.CreateAsset(generated,path);
            return generated;
        }
        EditorUtility.CopySerialized(generated,existing);
        Object.DestroyImmediate(generated);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale,
        Material mat, bool collider=false)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;
        go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static GameObject Quad(Transform parent, string name, Vector3 pos, Vector2 size, Material mat)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name=name;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;
        go.transform.localScale=new Vector3(size.x,size.y,1f);
        var renderer=go.GetComponent<Renderer>();
        renderer.sharedMaterial=mat;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static Canvas WorldCanvas(Transform parent,string name,Vector3 position,Vector2 size,float scale,Camera view)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas));
        var rect=(RectTransform)go.transform;
        rect.SetParent(parent,false);
        rect.localPosition=position;
        rect.localScale=Vector3.one*scale;
        rect.sizeDelta=size;
        var canvas=go.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.WorldSpace;
        canvas.worldCamera=view;
        return canvas;
    }

    private static GameObject Group(Transform parent,string name)
    {
        var go=new GameObject(name,typeof(RectTransform));
        var rect=(RectTransform)go.transform;
        rect.SetParent(parent,false);
        rect.anchorMin=Vector2.zero;
        rect.anchorMax=Vector2.one;
        rect.offsetMin=Vector2.zero;
        rect.offsetMax=Vector2.zero;
        return go;
    }

    private static TMP_Text Label(Transform parent,string name,string text,Vector2 pos,Vector2 size,
        TMP_FontAsset font,float fontSize,Color color,FontStyles style)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
        var rect=(RectTransform)go.transform;
        rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.pivot=new Vector2(.5f,.5f);
        rect.anchoredPosition=pos;
        rect.sizeDelta=size;
        var label=go.GetComponent<TextMeshProUGUI>();
        label.font=font;
        label.text=text;
        label.alignment=TextAlignmentOptions.Center;
        label.fontStyle=style;
        label.color=color;
        label.enableAutoSizing=true;
        label.fontSizeMin=fontSize*.60f;
        label.fontSizeMax=fontSize;
        label.fontSize=fontSize;
        label.raycastTarget=false;
        return label;
    }
}
#endif
