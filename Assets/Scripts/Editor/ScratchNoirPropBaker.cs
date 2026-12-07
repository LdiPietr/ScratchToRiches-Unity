#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Authors the hero props in the saved scene. No runtime mesh or material generation.</summary>
internal static class ScratchNoirPropBaker
{
    private const string Root = "Assets/MainMenuPrototype/HeroProps";
    private const string ScenePath = "Assets/MainMenuPrototype/MainMenuPrototype.unity";
    private const int Corners = 16;
    private const int Ring = Corners * 4;
    private const float TableWidthScale = 1.18f;
    private const float TableFootX = 2.35f;
    private static readonly Vector3 AshtrayBesideTV = new Vector3(-2.60f,.5f,-1.02f);

    private readonly struct Slice
    {
        public readonly float Depth, Width, Height, Radius;
        public Slice(float depth, float width, float height, float radius)
        { Depth = depth; Width = width; Height = height; Radius = radius; }
    }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/7 - Bake back room set")]
    private static void BakeBackRoom()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var intro = Array.Find(scene.GetRootGameObjects(), go => go.name == "Main Menu Prototype");
        var room = intro != null ? intro.transform.Find("Dark room") : null;
        var shader = Shader.Find("Scratchaholic/Prototype CRT Surface");
        if (room == null || shader == null) throw new InvalidOperationException("Missing authored room or shader.");

        BakeBackRoomSet(room, shader);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/8 - Bake Persian carpet")]
    private static void BakePersianCarpet()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var intro = Array.Find(scene.GetRootGameObjects(), go => go.name == "Main Menu Prototype");
        var room = intro != null ? intro.transform.Find("Dark room") : null;
        var shader = Shader.Find("Scratchaholic/Prototype CRT Surface");
        if (room == null || shader == null) throw new InvalidOperationException("Missing authored room or shader.");
        BakeCarpet(room, shader);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/10 - Bake ashtray and parquet")]
    private static void BakeForeground()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var intro = Array.Find(scene.GetRootGameObjects(), go => go.name == "Main Menu Prototype");
        var room = intro != null ? intro.transform.Find("Dark room") : null;
        var shader = Shader.Find("Scratchaholic/Prototype CRT Surface");
        if (room == null || shader == null) throw new InvalidOperationException("Missing authored room or shader.");
        BakeSmokingSet(room, shader);
        BakeParquet(room, shader);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static void BakeParquet(Transform room, Shader shader)
    {
        var floor = room.Find("Floor");
        if (floor == null) throw new InvalidOperationException("Missing floor.");
        var walnut = MaterialAsset("Floor with baked prop contact",shader,24,new Color(.105f,.068f,.043f));
        walnut.SetVector("_PropContact",new Vector4(TableFootX*TableWidthScale,.25f,.91f,.86f));
        EditorUtility.SetDirty(walnut);
        floor.GetComponent<MeshRenderer>().sharedMaterial = walnut;
    }

    private static void BakeSmokingSet(Transform room, Shader shader)
    {
        var set = room.Find("Ashtray and cigar");
        if (set == null) throw new InvalidOperationException("Missing foreground smoking set.");
        var glaze=MaterialAsset("Glazed tobacco-brown ceramic",shader,30,new Color(.225f,.151f,.09f));
        var wrapper=MaterialAsset("Cigar rolled tobacco leaf",shader,38,new Color(.245f,.102f,.042f));
        var label=MaterialAsset("Cigar embossed paper and foil",shader,39,new Color(.67f,.381f,.104f));
        var ash=MaterialAsset("Cigar compact ash",shader,40,new Color(.194f,.177f,.146f));
        var coal=MaterialAsset("Cigar recessed live coal",shader,41,new Color(.93f,.25f,.035f));
        set.localRotation = Quaternion.Euler(0,-141f,0);
        var axis = new Vector3(.97815f,.20791f,0f); // 12 degrees down into the bowl toward the ember.
        var rotation = Quaternion.LookRotation(axis,Vector3.up);
        // The mouth end rests in the outer notch. Ash and coal hang over the centre of the well.
        var cigarPivot = new Vector3(.275f,.159f,0f);
        void Replace(string name, Mesh mesh, Material material, Quaternion orientation, float? cigarOffset = null)
        {
            var item=set.Find(name);
            if (item == null) throw new InvalidOperationException("Missing " + name);
            item.localScale=Vector3.one;
            item.localRotation=orientation;
            if (cigarOffset.HasValue) item.localPosition = cigarPivot + axis*cigarOffset.Value;
            Assign(item,MeshAsset("Foreground "+name,mesh),material);
        }
        // Bowl profile: underside foot, rolled rim, deep glazed well. Two cigar saddles
        // are cut into the same continuous mesh instead of being stuck onto its edge.
        Replace("Ceramic ashtray", Revolved(
            new[]{new Vector3(.001f,.014f,0),new Vector3(.138f,.014f,0),new Vector3(.169f,.016f,0),
            new Vector3(.194f,.025f,0),new Vector3(.254f,.041f,0),new Vector3(.283f,.072f,0),
            new Vector3(.302f,.115f,0),new Vector3(.299f,.158f,1),new Vector3(.275f,.171f,1),
            new Vector3(.252f,.162f,1),new Vector3(.241f,.125f,.49f),new Vector3(.202f,.071f,0),
            new Vector3(.134f,.046f,0),new Vector3(.001f,.045f,0)}, true, 0),glaze,Quaternion.identity);
        Replace("Cigar body",Revolved(new[]{new Vector3(.026f,-.235f,0),new Vector3(.037f,-.224f,0),
            new Vector3(.039f,-.131f,0),new Vector3(.040f,-.011f,0),new Vector3(.038f,.099f,0),
            new Vector3(.036f,.194f,0),new Vector3(.033f,.221f,0),new Vector3(.020f,.234f,0),
            new Vector3(.001f,.236f,0)},false,.026f),wrapper,rotation,0f);
        Replace("Cigar band",Revolved(new[]{new Vector3(.0392f,-.026f,0),new Vector3(.0398f,-.021f,0),
            new Vector3(.0395f,.020f,0),new Vector3(.0388f,.026f,0)},false,.006f),label,rotation,.105f);
        Replace("Ash tip",Revolved(new[]{new Vector3(.027f,-.027f,0),new Vector3(.033f,-.021f,0),
            new Vector3(.036f,-.006f,0),new Vector3(.038f,.014f,0),new Vector3(.037f,.022f,0)},false,.118f),
            ash,rotation,-.251f);
        Replace("Smouldering ember",Revolved(new[]{new Vector3(.001f,-.010f,0),new Vector3(.019f,-.010f,0),
            new Vector3(.029f,-.006f,0),new Vector3(.031f,.001f,0),new Vector3(.026f,.017f,0)},false,.086f),
            coal,rotation,-.276f);
        var emb = set.Find("Smouldering ember").localPosition;
        var source = set.Find("SmokeSource");
        if (source == null) throw new InvalidOperationException("Missing smoke source.");
        source.localPosition = emb + new Vector3(-.004f,.020f,0f);
    }

    private static Mesh Revolved(Vector3[] profile, bool bowl, float irregularity)
    {
        const int steps=96;
        var vertices=new List<Vector3>(profile.Length*(steps+1));
        var uv=new List<Vector2>(vertices.Capacity);
        var indices=new List<int>((profile.Length-1)*steps*6);
        for(int ring=0;ring<profile.Length;ring++)
        {
            var section=profile[ring];
            float along=(float)ring/(profile.Length-1);
            for(int j=0;j<=steps;j++)
            {
                float a=j*(Mathf.PI*2f/steps), c=Mathf.Cos(a), s=Mathf.Sin(a);
                float ripple=1+irregularity*(.57f*Mathf.Sin(7*a+ring*.8f)+.43f*Mathf.Cos(13*a-ring*.61f));
                float r=section.x*ripple, depth=section.y;
                if(bowl) depth-=section.z*.067f*Mathf.Pow(Mathf.Abs(c),34);
                else depth+=irregularity*.047f*Mathf.Sin(5*a+ring*.6f);
                vertices.Add(bowl?new Vector3(r*c,depth,r*s*.86f):new Vector3(r*c,r*s,depth));
                uv.Add(new Vector2((float)j/steps,along));
                if(ring==0 || j==0) continue;
                int d=ring*(steps+1)+j, c0=d-1, b=d-(steps+1), a0=b-1;
                if(!bowl) {indices.Add(a0);indices.Add(b);indices.Add(d);indices.Add(a0);indices.Add(d);indices.Add(c0);}
                else {indices.Add(a0);indices.Add(d);indices.Add(b);indices.Add(a0);indices.Add(c0);indices.Add(d);}
            }
        }
        var mesh=new Mesh();
        mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
        var normals=mesh.normals;
        for(int k=0;k<profile.Length;k++)
        {
            int edge=k*(steps+1);
            normals[edge]=normals[edge+steps]=(normals[edge]+normals[edge+steps]).normalized;
        }
        mesh.normals=normals; mesh.RecalculateBounds();
        return mesh;
    }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/11 - Bake shared CRT branding")]
    private static void BakeSharedBranding()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        ScratchMainMenuPrototype intro = null;
        foreach (var root in scene.GetRootGameObjects())
            if ((intro = root.GetComponentInChildren<ScratchMainMenuPrototype>(true)) != null) break;
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/S02_Classic/Branding/Logo_HUD.png");
        if (intro == null || sprite == null) throw new InvalidOperationException("Missing intro or original menu logo.");
        var brand = intro.titleGroup.transform.Find("Shared game logo");
        var image = brand != null ? brand.GetComponent<UnityEngine.UI.Image>() : null;
        if (image == null)
        {
            var item = new GameObject("Shared game logo",typeof(RectTransform),typeof(UnityEngine.UI.Image));
            item.transform.SetParent(intro.titleGroup.transform,false);
            image = item.GetComponent<UnityEngine.UI.Image>();
        }
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = new Vector2(.5f,.5f);
        image.rectTransform.anchoredPosition = Vector2.zero;
        image.rectTransform.sizeDelta = new Vector2(740f,145f);
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        // Retire the earlier CRT title art so only one shared logo is ever drawn.
        foreach (var old in intro.titleGroup.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            if (old != image && old.sprite == sprite) old.gameObject.SetActive(false);
        intro.crtBrand = image;
        image.enabled = false;
        if (intro.screenOn == null) throw new InvalidOperationException("Missing CRT glass material.");
        var sourceTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(sprite));
        if (sourceTexture == null) throw new InvalidOperationException("Missing original CRT logo texture.");
        intro.screenOn.SetTexture("_CRTBrandTex",sourceTexture);
        EditorUtility.SetDirty(intro.screenOn);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void BakeCarpet(Transform room, Shader shader)
    {
        const float width=7.20f,length=5.1f,runnerZ=-.45f;
        var carpet = ReplaceGeneratedGroup(room,"Persian carpet - baked");
        var wool = MaterialAsset("Persian carpet madder wool",shader,35,new Color(.36f,.063f,.051f));
        wool.SetVector("_PropContact",new Vector4(TableFootX*TableWidthScale,.25f,.91f,.74f));
        EditorUtility.SetDirty(wool);
        var face = MeshAsset("Persian carpet tufted pile",SoftBlock(width,.017f,length,.0065f));
        Make("Madder-red pile and woven borders",carpet,new Vector3(0,-1.249f,runnerZ),Quaternion.identity,face,wool);
        var fringe = MaterialAsset("Persian carpet cotton warp",shader,36,new Color(.29f,.22f,.13f));
        var end = MeshAsset("Persian carpet fringe strip",SoftBlock(width-.045f,.004f,.245f,.0015f));
        foreach(float dir in new[]{-1f,1f})
            Make(dir<0?"Near cotton warp fringe":"Far cotton warp fringe",carpet,
                new Vector3(0,-1.256f,runnerZ+dir*(length*.5f+.107f)),Quaternion.identity,end,fringe);
    }
    private static void BakeBackRoomSet(Transform room, Shader shader)
    {
        var set = ReplaceGeneratedGroup(room, "Service room set - baked");
        var plaster = MaterialAsset("Service room wall plaster", shader, 33, new Color(.22f,.196f,.17f));
        var timber = MaterialAsset("Service room stained oak", shader, 33, new Color(.23f,.16f,.097f));
        var dark = MaterialAsset("Service room deep recesses", shader, 33, new Color(.048f,.047f,.039f));
        var iron = MaterialAsset("Service room worn nickel", shader, 33, new Color(.43f,.40f,.31f));
        var glass = MaterialAsset("Service room occluded wired glass", shader, 34, new Color(.095f,.131f,.123f));
        var backing = room.Find("Room architecture - baked");
        if (backing != null)
            foreach (Transform child in backing)
                if (child.name.StartsWith("Closed wall panel", StringComparison.Ordinal) ||
                    child.name.StartsWith("Door recessed joint", StringComparison.Ordinal) ||
                    child.name == "Muted door handle")
                    child.gameObject.SetActive(false);

        void Block(string name, Vector3 position, Vector3 size, Material material, float bevel = .015f)
        {
            Make(name, set, position, Quaternion.identity,
                MeshAsset("Set " + name, SoftBlock(size.x,size.y,size.z,bevel)), material);
        }
        foreach (float x in new[]{-8.05f,8.05f})
        {
            string side = x < 0 ? "west" : "east";
            Block(side+" return plaster",new Vector3(x,3.23f,-10.65f),new Vector3(.26f,8.95f,28.15f),plaster,.065f);
            float trimX=x-Mathf.Sign(x)*.15f;
            Block(side+" dado",new Vector3(trimX,-.48f,-10.65f),new Vector3(.13f,1.52f,28.3f),timber,.03f);
            Block(side+" baseboard",new Vector3(trimX,-1.15f,-10.65f),new Vector3(.17f,.20f,28.3f),timber,.027f);
            Block(side+" chair rail",new Vector3(trimX,.31f,-10.65f),new Vector3(.16f,.10f,28.3f),timber,.021f);
            Block(side+" upper coving",new Vector3(trimX,7.36f,-10.65f),new Vector3(.23f,.23f,28.3f),timber,.035f);
        }
        Block("low ceiling",new Vector3(0,7.62f,-10.65f),new Vector3(16.2f,.29f,28.3f),plaster,.07f);
        Block("rear cornice",new Vector3(0,7.32f,3.30f),new Vector3(16.0f,.26f,.26f),timber,.041f);

        // Tabletop to floor is 1.75 scene units (~47 cm). Use that scale for both openings.
        const float floorY=-1.25f, doorX=-4.92f, doorZ=3.14f;
        const float doorWidth=2.83f, doorHeight=7.52f, doorJamb=.17f;
        const float doorHead=floorY+doorHeight;
        float doorMiddle=floorY+doorHeight*.5f;
        Block("deep service door surround",new Vector3(doorX,doorMiddle+.09f,doorZ),
            new Vector3(doorWidth+doorJamb*2f,doorHeight+.18f,.14f),dark,.038f);
        Block("solid service door",new Vector3(doorX,doorMiddle,doorZ-.075f),
            new Vector3(doorWidth,doorHeight,.11f),timber,.037f);
        foreach (float dir in new[]{-1f,1f})
        {
            string side=dir<0?"left":"right";
            Block("door "+side+" jamb",new Vector3(doorX+dir*(doorWidth+doorJamb)*.5f,doorMiddle,doorZ-.095f),
                new Vector3(doorJamb,doorHeight,.18f),timber,.027f);
            Block("door "+side+" vertical lip",new Vector3(doorX+dir*(doorWidth*.5f-.19f),doorMiddle,doorZ-.148f),
                new Vector3(.041f,doorHeight-.55f,.05f),iron,.009f);
        }
        Block("door lintel",new Vector3(doorX,doorHead+.09f,doorZ-.095f),
            new Vector3(doorWidth+doorJamb*2f,.18f,.18f),timber,.028f);
        Block("door kick plate",new Vector3(doorX,floorY+.38f,doorZ-.144f),new Vector3(2.40f,.43f,.038f),iron,.020f);
        const float handleY=floorY+3.68f;
        Block("rectangular door push plate",new Vector3(doorX+1.11f,handleY,doorZ-.166f),new Vector3(.16f,.53f,.036f),iron,.011f);
        Block("handle and latch",new Vector3(doorX+.99f,handleY,doorZ-.222f),new Vector3(.32f,.067f,.11f),iron,.022f);

        const float windowX=5.28f, sillY=floorY+3.53f, windowWidth=3.08f, windowHeight=3.77f;
        const float windowY=sillY+windowHeight*.5f, windowFrame=.16f;
        Block("frosted window deep casing",new Vector3(windowX,windowY,3.23f),
            new Vector3(windowWidth+2f*windowFrame,windowHeight+2f*windowFrame,.22f),dark,.057f);
        Block("frosted window recessed panes",new Vector3(windowX,windowY,3.102f),
            new Vector3(windowWidth,windowHeight,.050f),glass,.024f);
        foreach(float dir in new[]{-1f,1f})
        {
            Block("window "+(dir<0?"lower":"upper")+" trim",
                new Vector3(windowX,windowY+dir*(windowHeight+windowFrame)*.5f,3.035f),
                new Vector3(windowWidth+2f*windowFrame,windowFrame,.22f),timber,.023f);
            Block("window "+(dir<0?"lower":"upper")+" post",
                new Vector3(windowX+dir*(windowWidth+windowFrame)*.5f,windowY,3.035f),
                new Vector3(windowFrame,windowHeight,.22f),timber,.022f);
        }
        Block("window centre muntin",new Vector3(windowX,windowY,3.025f),new Vector3(.095f,windowHeight,.17f),timber);
        Block("window horizontal muntin",new Vector3(windowX,windowY-.11f,3.023f),new Vector3(windowWidth,.093f,.17f),timber);
        Block("worn timber window sill",new Vector3(windowX,sillY-windowFrame-.065f,2.97f),
            new Vector3(windowWidth+.50f,.13f,.46f),timber,.028f);
        // A small framed print sits above the cabinet shoulder, clear of the lamp's axis.
        var picturePaper = MaterialAsset("Framed river etching paper and ink",shader,37,new Color(.43f,.36f,.26f));
        const float pictureX=1.79f, pictureY=5.03f, pictureZ=3.12f;
        Block("picture rear shadow",new Vector3(pictureX,pictureY,pictureZ+.04f),
            new Vector3(2.42f,1.52f,.14f),dark,.045f);
        Block("picture carved walnut frame",new Vector3(pictureX,pictureY,pictureZ-.095f),
            new Vector3(2.35f,1.46f,.15f),timber,.065f);
        Block("picture recessed dark bevel",new Vector3(pictureX,pictureY,pictureZ-.176f),
            new Vector3(2.17f,1.28f,.050f),dark,.033f);
        Block("picture river etching",new Vector3(pictureX,pictureY,pictureZ-.206f),
            new Vector3(2.08f,1.19f,.018f),picturePaper,.012f);

        Block("low register dark well",new Vector3(5.58f,-.5f,3.12f),new Vector3(1.83f,.82f,.16f),dark,.035f);
        for(int i=0;i<6;i++)
            Block("vent slat "+i,new Vector3(5.58f,-.782f+i*.108f,3.002f),new Vector3(1.66f,.034f,.07f),iron,.007f);
    }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/5 - Bake TV and coffee table")]
    private static void Bake()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var intro = Array.Find(scene.GetRootGameObjects(), go => go.name == "Main Menu Prototype");
        if (intro == null) throw new InvalidOperationException("Missing authored intro root.");
        var room = intro.transform.Find("Dark room");
        var tv = intro.transform.Find("CRT cabinet");
        if (room == null || tv == null) throw new InvalidOperationException("Missing authored prop references.");
        if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets/MainMenuPrototype", "HeroProps");
        var shader = Shader.Find("Scratchaholic/Prototype CRT Surface");
        if (shader == null) throw new InvalidOperationException("Missing intro material shader.");

        var walnut = MaterialAsset("Walnut - along grain", shader, 21, new Color(.26f,.148f,.072f));
        var legWood = MaterialAsset("Walnut - vertical grain", shader, 22, new Color(.23f,.128f,.059f));
        var plastic = MaterialAsset("Moulded graphite", shader, 25, new Color(.235f,.216f,.183f));
        var back = MaterialAsset("Rear Bakelite", shader, 0, new Color(.13f,.119f,.104f));
        var metal = MaterialAsset("Brushed aluminium", shader, 28, new Color(.36f,.333f,.257f));
        var black = MaterialAsset("Rubber and shadow channels", shader, 0, new Color(.059f,.054f,.044f));
        var grille = MaterialAsset("Perforated speaker mesh", shader, 25, new Color(.171f,.158f,.131f));
        var cabinetWood = MaterialAsset("Dark walnut CRT veneer",shader,21,new Color(.214f,.137f,.079f));
        var faceplate = MaterialAsset("Smoked brushed CRT fascia",shader,25,new Color(.239f,.221f,.182f));
        var trimMetal=MaterialAsset("CRT muted nickel trim",shader,28,new Color(.36f,.345f,.313f));
        var knurled=MaterialAsset("Fluted charcoal knobs",shader,29,new Color(.25f,.230f,.195f));


        var ink = MaterialAsset("Warm grey control markings",shader,0,new Color(.43f,.39f,.31f));
        const float footZ=.91f,tableZ=.25f;



        var plaster = MaterialAsset("Noir plaster with soft falloff",shader,26,new Color(.185f,.145f,.128f));
        var wallWood = MaterialAsset("Noir lower wall and trim",shader,27,new Color(.174f,.123f,.083f));
        var architecture=ReplaceGeneratedGroup(room,"Room architecture - baked");
        var rearWall=room.Find("Rear wall");
        if(rearWall==null) throw new InvalidOperationException("Missing authored rear wall.");
        var wall=MeshAsset("Noir room wall block",SoftBlock(23f,9.20f,.30f,.065f));
        Assign(rearWall,wall,plaster);
        rearWall.localPosition=new Vector3(0,3.34f,3.52f);
        rearWall.localScale=Vector3.one;
        Make("Dark timber wainscot",architecture,new Vector3(0,-.478f,3.31f),Quaternion.identity,
            MeshAsset("Noir timber lower wall",SoftBlock(22.7f,1.56f,.12f,.033f)),wallWood);
        var wallTrim=MeshAsset("Noir wall rails",SoftBlock(22.72f,.107f,.14f,.023f));
        Make("Chair rail",architecture,new Vector3(0,.35f,3.265f),Quaternion.identity,wallTrim,wallWood);
        Make("Skirting rail",architecture,new Vector3(0,-1.185f,3.25f),Quaternion.identity,wallTrim,wallWood);
        var stile=MeshAsset("Noir raised wall panel seam",SoftBlock(.055f,1.39f,.075f,.013f));
        foreach(float x in new[]{-7.9f,-5.7f,-3.5f,-1.3f,.9f,3.1f,5.3f,7.5f})
            Make("Wainscot stile",architecture,new Vector3(x,-.45f,3.225f),Quaternion.identity,stile,wallWood);
        var frame=MeshAsset("Noir off-axis wall frame",SoftBlock(1.62f,4.14f,.105f,.034f));
        var blank=MeshAsset("Noir off-axis wall inset",SoftBlock(1.46f,3.97f,.06f,.018f));
        Make("Closed wall panel frame",architecture,new Vector3(-4.84f,1.66f,3.29f),Quaternion.identity,frame,wallWood);
        Make("Closed wall panel inset",architecture,new Vector3(-4.84f,1.66f,3.227f),Quaternion.identity,blank,plaster);
        var insetTrim=MeshAsset("Noir door inset edging",SoftBlock(1.16f,.064f,.05f,.015f));
        Make("Door recessed joint upper",architecture,new Vector3(-4.84f,2.57f,3.189f),Quaternion.identity,insetTrim,wallWood);
        Make("Door recessed joint lower",architecture,new Vector3(-4.84f,.67f,3.189f),Quaternion.identity,insetTrim,wallWood);
        Make("Muted door handle",architecture,new Vector3(-4.30f,1.06f,3.169f),Quaternion.identity,
            MeshAsset("Noir door handle bar",SoftBlock(.175f,.044f,.058f,.016f)),metal);

        BakeBackRoomSet(room, shader);
        var table = ReplaceGeneratedGroup(room, "Walnut coffee table - baked");
        var details = ReplaceGeneratedGroup(tv, "CRT hardware - baked");
        var tabletop = room.Find("Tabletop");
        var shell = tv.Find("Back shell");
        var face = tv.Find("Front casing");
        if (tabletop == null || shell == null || face == null)
            throw new InvalidOperationException("Missing original tabletop or TV cabinet.");
        var horizontal = Quaternion.Euler(-90,0,0);
        Assign(tabletop, MeshAsset("Shaped tabletop", Profile(
            new Slice(-.11f,5.21f,2.24f,.20f), new Slice(-.075f,5.37f,2.39f,.21f),
            new Slice(.035f,5.40f,2.42f,.22f), new Slice(.074f,5.37f,2.39f,.22f),
            new Slice(.10f,5.31f,2.34f,.21f))), walnut);
        tabletop.localScale = new Vector3(1f,1.27f,1f);
        tabletop.localRotation = horizontal;
        tabletop.localPosition = new Vector3(0,.40f,.015f); // top remains at y=.50 for existing props

        foreach (var support in new[]{"Left support","Right support"})
            if (room.Find(support) is Transform old) old.gameObject.SetActive(false);

        var floor = room.Find("Floor");
        if (floor != null)
        {
            floor.localPosition = new Vector3(0,-1.34f,-12.3f);
            floor.localScale = new Vector3(24f,.15f,32f);

        }

        BakeParquet(room, shader);

        var longRail = MeshAsset("Long apron", SoftBlock(4.41f,.235f,.14f,.035f));
        var sideRail = MeshAsset("Side apron", SoftBlock(.14f,.235f,1.50f,.035f));
        foreach (float z in new[]{-.54f,1.04f}) Make("Apron", table, new Vector3(0,.23f,z), Quaternion.identity, longRail, walnut);
        foreach (float x in new[]{-2.16f,2.16f}) Make("Apron return", table, new Vector3(x,.23f,.25f), Quaternion.identity, sideRail, walnut);
        var pad = MeshAsset("Table felt foot",SoftBlock(.191f,.18f,.017f,.04f));
        foreach (float x in new[]{-1f,1f})
        foreach (float z in new[]{-1f,1f})
        {
            Vector3 foot = new Vector3(x*TableFootX,-1.253f,tableZ+z*footZ);
            Make("Felt floor pad",table,new Vector3(foot.x,-1.257f,foot.z),horizontal,pad,black);
            Vector3 top = new Vector3(x*2.11f,.29f,.25f+z*.69f);
            float length = Vector3.Distance(top,foot);
            Quaternion angle = Quaternion.FromToRotation(Vector3.forward,(top-foot).normalized);
            var leg = MeshAsset("Tapered table leg", Profile(new Slice(0,.168f,.168f,.052f),
                new Slice(.045f,.177f,.177f,.054f), new Slice(length-.22f,.290f,.290f,.063f),
                new Slice(length,.323f,.323f,.062f)));
            Make("Splayed tapered leg", table, foot, angle, leg, legWood);
        }

        // Leave the screen unobstructed; only the rising smoke should cross the glass.
        var ashtray = room.Find("Ashtray and cigar");
        ScratchMainMenuPrototype director = null;
        foreach (var root in scene.GetRootGameObjects())
            if ((director = root.GetComponentInChildren<ScratchMainMenuPrototype>(true)) != null) break;
        if (ashtray == null || director == null)
            throw new InvalidOperationException("Missing authored cigar or intro controller.");
        ashtray.localPosition = AshtrayBesideTV;
        BakeSmokingSet(room, shader);

        Vector3 glassCentre = director.screenCentre.position;
        director.lampPosition = new Vector3(glassCentre.x,5.65f,-2.05f);
        director.lampTarget = glassCentre;
        director.lampInstability=.30f;
        // The beam begins at a tangible overhead fixture, not at a free-floating apex.
        var fixture=ReplaceGeneratedGroup(room,"Overhead practical - baked");
        Vector3 lightMouth=room.InverseTransformPoint(director.lampPosition);
        fixture.localPosition=lightMouth;
        director.practicalFixture=fixture;
        director.lampSweepAmplitudeX=.18f;
        director.lampSweepAmplitudeY=.026f;
        director.lampPhysicalSwing=.035f;
        director.lampSweepFrequency=.61f;
        director.lampSweepDamping=1.19f;
        Quaternion down=Quaternion.FromToRotation(Vector3.forward,(director.lampTarget-director.lampPosition).normalized);
        var enamel=MaterialAsset("Aged dark enamel lamp shade",shader,31,new Color(.205f,.159f,.117f));
        var opal=MaterialAsset("Warm dim lamp diffuser",shader,32,new Color(.79f,.54f,.30f));
        Make("Spun pendant shade",fixture,Vector3.zero,down,
            MeshAsset("Noir pendant open shade",Annulus(
                new Slice(-.314f,.22f,.22f,.11f),new Slice(-.278f,.30f,.30f,.15f),
                new Slice(-.176f,.47f,.47f,.235f),new Slice(-.040f,.65f,.65f,.325f),
                new Slice(0,.68f,.68f,.34f),new Slice(.007f,.63f,.63f,.315f),
                new Slice(-.015f,.58f,.58f,.29f),new Slice(-.100f,.44f,.44f,.22f))),enamel);
        var warmLip=MaterialAsset("Warm inner pendant rim",shader,32,new Color(.50f,.32f,.16f));
        Make("Warm inner edge of the shade",fixture,Vector3.zero,down,
            MeshAsset("Noir pendant warm inner rim",Annulus(
                new Slice(.011f,.627f,.627f,.3135f),new Slice(.013f,.616f,.616f,.308f),
                new Slice(-.002f,.598f,.598f,.299f))),warmLip);
        Make("Recessed lamp diffuser",fixture,Vector3.zero,down,
            MeshAsset("Noir pendant diffuser",Profile(new Slice(-.095f,.436f,.436f,.218f),
                new Slice(-.070f,.442f,.442f,.221f),new Slice(-.064f,.43f,.43f,.215f))),opal);
        Make("Pendant cable",fixture,new Vector3(0,1.03f,-.12f),Quaternion.identity,
            MeshAsset("Noir pendant cable",SoftBlock(.035f,1.55f,.035f,.012f)),enamel);
        director.lampAngle = 47f;
        director.beamIntensity = .55f;
        director.smokeSourceStrength = .98f;
        director.blackSeconds=.65f;
        director.lightFadeSeconds=2.80f;
        director.lampIgnitionSeconds=2.20f;
        director.lampSwingSeconds=2.60f;
        director.revealHoldSeconds=.52f;
        director.approachStartDelay=.18f;
        director.approachDistance=20.25f;
        director.approachSeconds=6.05f;
        director.approachCurve=new AnimationCurve(
            new Keyframe(0f,0f,0f,0f),new Keyframe(.10f,.025f,.65f,.65f),
            new Keyframe(.20f,.165f,2f,2f),new Keyframe(.35f,.545f,2.4f,2.4f),
            new Keyframe(.50f,.825f,1.07f,1.07f),new Keyframe(.70f,.958f,.28f,.28f),
            new Keyframe(.88f,.991f,.10f,.10f),new Keyframe(1f,1f,0f,0f));
        director.zoomSeconds=2.10f;
        var wordmark=director.titleGroup.transform.Find("Scratchaholic title").GetComponent<TMPro.TMP_Text>();
        wordmark.text="Scratchaholic!";
        wordmark.fontSize=67f;
        wordmark.fontStyle=TMPro.FontStyles.Bold;
        wordmark.characterSpacing=3.5f;
        wordmark.rectTransform.anchoredPosition=new Vector2(0,26f);
        wordmark.rectTransform.sizeDelta=new Vector2(800f,142f);
        director.prompt.fontSize=25f;
        director.prompt.characterSpacing=4f;
        director.prompt.rectTransform.anchoredPosition=new Vector2(0,-83f);
        var formerRule=director.titleGroup.transform.Find("CRT typographic rule");
        if(formerRule!=null) UnityEngine.Object.DestroyImmediate(formerRule.gameObject);
        var titleRule=new GameObject("CRT typographic rule",typeof(RectTransform),typeof(CanvasGroup));
        var rule=(RectTransform)titleRule.transform;
        rule.SetParent(director.titleGroup.transform,false);
        rule.anchorMin=rule.anchorMax=rule.pivot=new Vector2(.5f,.5f);
        rule.anchoredPosition=new Vector2(0,-39f);
        rule.sizeDelta=new Vector2(260f,22f);
        var ruleColor=new Color(.73f,.57f,.30f,.93f);
        AddTitleOrnament(rule,"Left line",new Vector2(-60f,0),new Vector2(89f,1.35f),0f,ruleColor);
        AddTitleOrnament(rule,"Right line",new Vector2(60f,0),new Vector2(89f,1.35f),0f,ruleColor);
        AddTitleOrnament(rule,"Diamond",Vector2.zero,new Vector2(6f,6f),45f,ruleColor);
        // Same logo artwork as the in-game menu; do not redraw it as another title.
        var brand=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/S02_Classic/Branding/Logo_HUD.png");
        if(brand==null) throw new InvalidOperationException("Missing the approved Scratchaholic logo sprite.");
        var brandItem=new GameObject("Approved game wordmark",typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.Image));
        var brandRect=(RectTransform)brandItem.transform;
        brandRect.SetParent(rule,false);
        brandRect.anchorMin=brandRect.anchorMax=brandRect.pivot=new Vector2(.5f,.5f);
        brandRect.anchoredPosition=new Vector2(0,68f);
        brandRect.sizeDelta=new Vector2(626f,123f);
        var brandImage=brandItem.GetComponent<UnityEngine.UI.Image>();
        brandImage.sprite=brand;
        brandImage.preserveAspect=true;
        brandImage.color=new Color(.97f,.92f,.78f,1f);
        brandImage.raycastTarget=false;
        wordmark.enabled=false;
        // Keep the existing screen, its anchors and the physical power control. Replace the old
        // low-resolution rounded cubes around it with matching radiused mouldings.
        var bezel = tv.Find("Recessed bezel");
        var seal = tv.Find("Glass surround");
        if (bezel == null || seal == null)
            throw new InvalidOperationException("Missing authored CRT surround.");
        Assign(bezel, MeshAsset("Radiused CRT screen bezel", Profile(
            new Slice(-.055f,3.10f,2.32f,.29f),new Slice(-.051f,3.15f,2.37f,.30f),
            new Slice(-.039f,3.195f,2.414f,.32f),new Slice(-.011f,3.22f,2.43f,.33f),
            new Slice(.055f,3.22f,2.43f,.33f))), bezel.GetComponent<MeshRenderer>().sharedMaterial);
        bezel.localScale = Vector3.one;
        // A thin formed nickel lip around the gasket; the mesh is open, so the glass and
        // CRT UI never share a depth plane with it even during the push-in.
        Make("Formed nickel screen trim",details,new Vector3(-.37f,2.03f,-.946f),Quaternion.identity,
            MeshAsset("Open CRT nickel screen trim",Annulus(
                new Slice(.006f,3.226f,2.438f,.33f),new Slice(-.004f,3.210f,2.423f,.325f),
                new Slice(-.008f,3.189f,2.401f,.317f),new Slice(-.000f,3.174f,2.387f,.312f))),trimMetal);
        Assign(seal, MeshAsset("Radiused CRT glass gasket", Profile(
            new Slice(-.020f,2.986f,2.201f,.265f),new Slice(-.017f,3.017f,2.233f,.28f),
            new Slice(-.008f,3.046f,2.263f,.293f),new Slice(.020f,3.052f,2.273f,.300f))),
            seal.GetComponent<MeshRenderer>().sharedMaterial);
        seal.localScale = Vector3.one;
        Assign(shell, MeshAsset("Tapered CRT rear moulding", Profile(
            new Slice(-.60f,4.30f,2.88f,.13f),new Slice(-.49f,4.33f,2.90f,.14f),
            new Slice(.10f,4.28f,2.88f,.15f),new Slice(.72f,4.27f,2.86f,.16f),
            new Slice(1.12f,4.10f,2.69f,.22f),new Slice(1.36f,3.32f,2.17f,.36f))), cabinetWood);
        shell.localPosition = new Vector3(0,1.94f,0);
        shell.localScale = Vector3.one;
        const float controlX=1.605f;
        const float controlMid=1.94f;
        const float slotY=2.657f;
        Assign(face, MeshAsset("Radiused CRT front moulding", CabinetFascia(controlX,controlMid-face.localPosition.y,
            new Slice(-.221f,4.17f,2.76f,.112f), new Slice(-.194f,4.23f,2.82f,.12f),
            new Slice(-.145f,4.27f,2.86f,.13f), new Slice(.08f,4.27f,2.88f,.14f),
            new Slice(.15f,4.23f,2.84f,.14f))), faceplate);
        face.localScale = Vector3.one;

        var lip = tv.Find("Lower lip");
        if (lip != null)
        {
            lip.localPosition = new Vector3(0,.539f,-.70f);
            lip.localScale = new Vector3(4.08f,.080f,.20f);
        }
        foreach (var vent in tv.GetComponentsInChildren<Transform>(true))
            if (vent.parent == tv && vent.name.StartsWith("Speaker vent ",StringComparison.Ordinal))
                vent.gameObject.SetActive(false);
        // Single inset control bay with deliberate separation from the glass and outer trim.
        var legacyInset = tv.Find("Controls inset");
        if (legacyInset != null) legacyInset.gameObject.SetActive(false);

        Make("Recess floor behind the controls",details,new Vector3(controlX,controlMid,-.853f),Quaternion.identity,
            MeshAsset("CRT inset control faceplate",SoftBlock(.542f,2.248f,.031f,.050f)),black);
        // Real slit geometry recessed into the panel, not a flat printed grille.
        Make("Speaker slot shadow bed",details,new Vector3(controlX,slotY,-.877f),Quaternion.identity,
            MeshAsset("CRT grille frame",SoftBlock(.454f,.625f,.029f,.034f)),black);
        var louvre=MeshAsset("CRT horizontal moulded louvre",SoftBlock(.414f,.022f,.027f,.009f));
        for(int i=0;i<12;i++)
            Make("Horizontal speaker louvre",details,new Vector3(controlX,slotY-.257f+i*.0467f,-.899f),
                Quaternion.identity,louvre,grille);
        var speakerSide=MeshAsset("CRT speaker end rails",SoftBlock(.020f,.572f,.027f,.008f));
        foreach(float side in new[]{-1f,1f})
            Make("Speaker louvre rail",details,new Vector3(controlX+side*.211f,slotY,-.899f),
                Quaternion.identity,speakerSide,grille);
        var dial=MeshAsset("Detented CRT dial",Profile(new Slice(-.082f,.197f,.197f,.0985f),
            new Slice(-.067f,.218f,.218f,.109f),new Slice(-.022f,.231f,.231f,.1155f),
            new Slice(.032f,.246f,.246f,.123f)));
        var dialMark=MeshAsset("Inset dial index",SoftBlock(.017f,.037f,.010f,.006f));
        var dialTick=MeshAsset("CRT tuning scale tick",SoftBlock(.006f,.014f,.004f,.002f));
        for(int i=0;i<2;++i)
        {
            float y=i==0?1.98f:1.53f;
            float radius=i==0?.163f:.126f;
            float size=i==0?1f:.74f;
            var knob=Make("Tuning dial",details,new Vector3(controlX,y,-.919f),Quaternion.identity,dial,knurled);
            knob.localScale=new Vector3(size,size,size);
            Make("Tuning index",details,new Vector3(controlX+.010f*size,y+.041f*size,-.922f-.082f*size),
                Quaternion.Euler(0,0,-13),dialMark,metal);
            for(int j=0;j<7;++j)
            {
                float angle=(-63+21*j)*Mathf.Deg2Rad;
                Make("Scale graduation",details,new Vector3(controlX+Mathf.Sin(angle)*radius,y+Mathf.Cos(angle)*radius,-.895f),
                    Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg),dialTick,ink);
            }
            string legend=i==0?"CH":"VOL";
            Make(legend+" legend",details,new Vector3(controlX,y-radius-.025f,-.895f),Quaternion.identity,
                MeshAsset("CRT legend "+legend,Legend(legend)),ink);
        }
        Make("Satin lower trim",details,new Vector3(-.37f,.710f,-.921f),Quaternion.identity,
            MeshAsset("Satin CRT badge",SoftBlock(.372f,.047f,.012f,.014f)),metal);
        Make("Solid state badge lettering",details,new Vector3(-.37f,.709f,-.931f),Quaternion.identity,
            MeshAsset("CRT solid state stamp",Legend("LUDIPI",.0056f)),black);
        var sideSlot=MeshAsset("CRT rear side cooling slit",SoftBlock(.018f,.033f,.345f,.008f));
        foreach(float side in new[]{-1f,1f})
            for(int i=0;i<8;i++)
                Make("Rear side cooling slit",details,new Vector3(side*2.114f,1.88f+i*.102f,.488f),
                    Quaternion.identity,sideSlot,black);
        Make("Back cover",details,new Vector3(0,1.94f,1.342f),Quaternion.identity,
            MeshAsset("CRT rear insert",SoftBlock(3.22f,2.10f,.12f,.25f)),back);
        var ventMesh=MeshAsset("Rear moulding vent",SoftBlock(1.32f,.026f,.024f,.012f));
        for(int i=0;i<5;i++)
            Make("Rear air slot",details,new Vector3(0,2.09f+.099f*i,1.404f),Quaternion.identity,ventMesh,black);
        StageTableAndPower(room,tv,director,shader);
        // Serialized scene and mesh assets are the runtime source of truth.
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Scratchaholic hero props baked: vintage CRT fascia, walnut coffee table and foreground cigar staging.");
    }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/12 - Bake side table staging and power switch")]
    private static void BakeTableAndSwitch()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var intro = Array.Find(scene.GetRootGameObjects(), go => go.name == "Main Menu Prototype");
        var room = intro != null ? intro.transform.Find("Dark room") : null;
        var tv = intro != null ? intro.transform.Find("CRT cabinet") : null;
        var director = intro != null ? intro.GetComponentInChildren<ScratchMainMenuPrototype>(true) : null;
        var shader = Shader.Find("Scratchaholic/Prototype CRT Surface");
        if (room == null || tv == null || director == null || shader == null)
            throw new InvalidOperationException("Missing the authored CRT, set or intro director.");

        StageTableAndPower(room,tv,director,shader);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static void StageTableAndPower(Transform room, Transform tv, ScratchMainMenuPrototype director, Shader shader)
    {
        var top=room.Find("Tabletop");
        var table=room.Find("Walnut coffee table - baked");
        var tray=room.Find("Ashtray and cigar");
        var power=tv.Find("Clickable power button");
        var led=tv.Find("Power LED");
        if (top == null || table == null || tray == null || power == null || led == null)
            throw new InvalidOperationException("Missing the authored table, smoking set or power assembly.");

        top.localScale=new Vector3(TableWidthScale,1.27f,1f);
        table.localScale=new Vector3(TableWidthScale,1f,1f);
        tray.localPosition=AshtrayBesideTV;
        director.airCurrent=new Vector2(.32f,-.096f);

        // Update the contact shadows without rebaking/replacing the rest of the set.
        foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
        {
            var material=renderer.sharedMaterial;
            if (material == null || !material.HasProperty("_PropContact")) continue;
            var contact=material.GetVector("_PropContact");
            if (contact.w <= 0f) continue;
            contact.x=TableFootX*TableWidthScale;
            material.SetVector("_PropContact",contact);
            EditorUtility.SetDirty(material);
        }

        // The socket stays inset; the moving key stands proud of it at rest.
        const float x=1.605f, y=.947f;
        var hardware=ReplaceGeneratedGroup(tv,"Recessed mains switch - baked");
        director.powerHardware=hardware;
        var rubber=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Rubber and shadow channels.mat");
        var fascia=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Smoked brushed CRT fascia.mat");
        var key=MaterialAsset("Moulded CRT power key",shader,42,new Color(.31f,.279f,.226f));
        var ink=MaterialAsset("CRT power legend ink",shader,0,new Color(.67f,.60f,.48f));
        var seat=MeshAsset("CRT power socket lip",Annulus(
            new Slice(.006f,.412f,.230f,.035f),new Slice(-.007f,.398f,.215f,.032f),
            new Slice(-.006f,.353f,.175f,.025f),new Slice(.018f,.341f,.163f,.021f)));
        Make("Chamfered switch seat",hardware,new Vector3(x,y,-.912f),Quaternion.identity,seat,fascia);
        Make("Shadow inside switch seat",hardware,new Vector3(x,y,-.873f),Quaternion.identity,
            MeshAsset("CRT power socket backing",SoftBlock(.351f,.184f,.024f,.025f)),rubber);

        power.localPosition=new Vector3(x,y,-.928f);
        power.localScale=Vector3.one;
        Assign(power,MeshAsset("Rounded CRT power plunger",Profile(
            new Slice(-.025f,.293f,.116f,.023f),new Slice(-.020f,.310f,.132f,.028f),
            new Slice(-.009f,.327f,.146f,.027f),new Slice(.012f,.329f,.148f,.027f),
            new Slice(.064f,.328f,.147f,.027f))),key);
        var hit=power.GetComponent<BoxCollider>();
        hit.size=new Vector3(.43f,.245f,.13f);
        hit.center=Vector3.zero;

        // A separate inset standby jewel, aligned with the printed legend, not the switch face.
        led.localPosition=new Vector3(x+.210f,1.090f,-.901f);
        led.localScale=Vector3.one;
        Assign(led,MeshAsset("CRT standby jewel lens",Profile(
            new Slice(-.014f,.026f,.026f,.013f),new Slice(-.009f,.038f,.038f,.019f),
            new Slice(.006f,.038f,.038f,.019f))),director.glowOff);
        Make("Standby jewel recess",hardware,led.localPosition,Quaternion.identity,
            MeshAsset("CRT standby jewel surround",Annulus(
                new Slice(.004f,.064f,.064f,.032f),new Slice(-.012f,.056f,.056f,.028f),
                new Slice(-.011f,.040f,.040f,.020f),new Slice(.005f,.040f,.040f,.020f))),rubber);
        Make("Printed I O on the fascia",hardware,new Vector3(x,1.087f,-.917f),Quaternion.identity,
            MeshAsset("CRT power I O legend",Legend("I  O",.012f)),ink);
    }

    private static void AddTitleOrnament(RectTransform parent,string objectName,Vector2 position,Vector2 size,float rotation,Color tint)
    {
        var item=new GameObject(objectName,typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.Image));
        var rect=(RectTransform)item.transform;
        rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
        rect.anchoredPosition=position;
        rect.sizeDelta=size;
        rect.localRotation=Quaternion.Euler(0,0,rotation);
        var image=item.GetComponent<UnityEngine.UI.Image>();
        image.color=tint;
        image.raycastTarget=false;
    }

    private static Transform ReplaceGeneratedGroup(Transform parent,string name)
    {
        var old=parent.Find(name);
        if (old!=null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var group=new GameObject(name).transform;
        group.SetParent(parent,false);
        return group;
    }

    private static Mesh Legend(string text,float unit=.008f)
    {

        var vertices=new List<Vector3>(); var indices=new List<int>();
        for(int i=0;i<text.Length;++i)
        {
            string glyph=text[i] switch
            {
                'C' => "111100100100111",
                'H' => "101101111101101",
                'V' => "101101101101010",
                'O' => "111101101101111",
                'L' => "100100100100111",
                'S' => "111100111001111",
                'I' => "111010010010111",
                'D' => "110101101101110",
                'U' => "101101101101111",
                'P' => "110101110100100",
                'T' => "111010010010010",
                'A' => "010101111101101",
                'E' => "111100110100111",
                _ => "000000000000000"
            };
            for(int j=0;j<glyph.Length;++j)
            {
                if(glyph[j]!='1') continue;
                float x=(i*4+j%3-(text.Length*4-1)*.5f)*unit, y=(4-j/3-2.5f)*unit;
                int a=vertices.Count;
                vertices.Add(new Vector3(x,y,0)); vertices.Add(new Vector3(x,y+unit,0));
                vertices.Add(new Vector3(x+unit,y+unit,0)); vertices.Add(new Vector3(x+unit,y,0));
                indices.Add(a); indices.Add(a+1); indices.Add(a+2);
                indices.Add(a); indices.Add(a+2); indices.Add(a+3);
            }
        }
        var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        return mesh;
    }

    private static Transform Make(string name,Transform parent,Vector3 position,Quaternion rotation,Mesh mesh,Material mat)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);
        go.transform.localPosition=position;
        go.transform.localRotation=rotation;
        Assign(go.transform,mesh,mat);
        return go.transform;
    }

    private static void Assign(Transform item,Mesh mesh,Material mat)
    {
        item.GetComponent<MeshFilter>().sharedMesh=mesh;
        item.GetComponent<MeshRenderer>().sharedMaterial=mat;
    }

    private static Material MaterialAsset(string name,Shader shader,float mode,Color color)
    {
        string path=Root+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null) { m=new Material(shader); AssetDatabase.CreateAsset(m,path); }
        m.shader=shader; m.SetFloat("_Mode",mode); m.SetColor("_Color",color);
        m.SetFloat("_ZWrite",1); m.SetFloat("_SurfaceDetail",.72f);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Mesh MeshAsset(string name,Mesh mesh)
    {
        string path=Root+"/"+name+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        mesh.name=name;
        if(existing==null) {AssetDatabase.CreateAsset(mesh,path);return mesh;}
        // Write the live geometry buffers as well as serializing the asset. CopySerialized
        // alone can leave a previously rendered mesh using its old GPU buffers in the Editor.
        existing.Clear();
        existing.indexFormat=mesh.indexFormat;
        existing.vertices=mesh.vertices;
        if(mesh.uv.Length==mesh.vertexCount) existing.uv=mesh.uv;
        if(mesh.normals.Length==mesh.vertexCount) existing.normals=mesh.normals;
        if(mesh.tangents.Length==mesh.vertexCount) existing.tangents=mesh.tangents;
        existing.subMeshCount=mesh.subMeshCount;
        for(int i=0;i<mesh.subMeshCount;i++) existing.SetTriangles(mesh.GetTriangles(i),i,false);
        existing.RecalculateBounds();
        UnityEngine.Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static Mesh SoftBlock(float w,float h,float d,float radius)
    {
        float fillet=Mathf.Min(d*.26f,radius*.45f);
        return Profile(new Slice(-d*.5f,w-fillet*2,h-fillet*2,Mathf.Max(.002f,radius-fillet)),
            new Slice(-d*.5f+fillet,w,h,radius),new Slice(d*.5f-fillet,w,h,radius),
            new Slice(d*.5f,w-fillet*2,h-fillet*2,Mathf.Max(.002f,radius-fillet)));
    }

    private static Mesh Annulus(params Slice[] slices)
    {
        var v=new List<Vector3>(); var uv=new List<Vector2>(); var t=new List<int>();
        for(int s=0;s<slices.Length;++s)
        for(int i=0;i<Ring;++i)
        {
            Slice profile=slices[s]; Vector2 p=Point(profile,i);
            v.Add(new Vector3(p.x,p.y,profile.Depth));
            uv.Add(new Vector2(p.x/profile.Width+.5f,p.y/profile.Height+.5f));
            if(s==0) continue;
            int a=(s-1)*Ring+i,b=(s-1)*Ring+(i+1)%Ring;
            int c=s*Ring+i,d=s*Ring+(i+1)%Ring;
            t.Add(a); t.Add(c); t.Add(d); t.Add(a); t.Add(d); t.Add(b);
        }
        var mesh=new Mesh(); mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.SetTriangles(t,0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CabinetFascia(float centerX,float centerY,params Slice[] slices)
    {
        // Remove the front cap and route the actual opening into the shell. The rear
        // cap stays opaque, and the inset panels sit behind the front silhouette.
        var body=ProfileMesh(false,false,slices);
        var v=new List<Vector3>(); var uv=new List<Vector2>(); var t=new List<int>();
        var opening=new[]{
            slices[0],new Slice(slices[0].Depth,.632f,2.336f,.069f),
            new Slice(slices[0].Depth+.014f,.608f,2.312f,.060f),
            new Slice(slices[0].Depth+.054f,.552f,2.255f,.047f)
        };
        for(int s=0;s<opening.Length;++s)
        for(int i=0;i<Ring;++i)
        {
            Slice profile=opening[s];
            Vector2 pointOnRing=Point(profile,i);
            if(s>0) pointOnRing+=new Vector2(centerX,centerY);
            v.Add(new Vector3(pointOnRing.x,pointOnRing.y,profile.Depth));
            uv.Add(new Vector2(pointOnRing.x/4.27f+.5f,pointOnRing.y/2.86f+.5f));
            if(s==0) continue;
            int a=(s-1)*Ring+i,b=(s-1)*Ring+(i+1)%Ring;
            int c=s*Ring+i,d=s*Ring+(i+1)%Ring;
            t.Add(a); t.Add(c); t.Add(d); t.Add(a); t.Add(d); t.Add(b);
        }
        var pocket=new Mesh();
        pocket.SetVertices(v); pocket.SetUVs(0,uv); pocket.SetTriangles(t,0);
        pocket.RecalculateNormals();
        var integrated=new Mesh();
        integrated.CombineMeshes(new[]{
            new CombineInstance{mesh=body,transform=Matrix4x4.identity},
            new CombineInstance{mesh=pocket,transform=Matrix4x4.identity}},true,false);
        integrated.RecalculateBounds();
        UnityEngine.Object.DestroyImmediate(body);
        UnityEngine.Object.DestroyImmediate(pocket);
        return integrated;
    }

    private static Mesh Profile(params Slice[] slices) => ProfileMesh(true,true,slices);

    private static Mesh ProfileMesh(bool capFront,bool capBack,params Slice[] slices)
    {
        var v=new List<Vector3>(); var uv=new List<Vector2>(); var t=new List<int>();
        for(int s=0;s<slices.Length;++s)
        {
            Slice profile=slices[s];
            for(int i=0;i<Ring;++i)
            {
                Vector2 p=Point(profile,i);
                v.Add(new Vector3(p.x,p.y,profile.Depth));
                uv.Add(new Vector2(p.x/profile.Width+.5f,p.y/profile.Height+.5f));
                if(s>0)
                {
                    int a=(s-1)*Ring+i,b=(s-1)*Ring+(i+1)%Ring;
                    int c=s*Ring+i,d=s*Ring+(i+1)%Ring;
                    t.Add(a); t.Add(b); t.Add(d); t.Add(a); t.Add(d); t.Add(c);
                }
            }
        }
        if(capFront) AddCap(slices[0],false,v,uv,t);
        if(capBack) AddCap(slices[slices.Length-1],true,v,uv,t);
        var mesh=new Mesh(); mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.SetTriangles(t,0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }

    private static Vector2 Point(Slice s,int i)
    {
        float hx=s.Width*.5f,hy=s.Height*.5f;
        float r=Mathf.Clamp(s.Radius,.001f,Mathf.Min(hx,hy));
        if(Mathf.Abs(hx-hy)<.0001f && r>=hx-.0001f)
        {
            float angle=i*(2*Mathf.PI/Ring);
            return new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r;
        }
        int corner=i/Corners,step=i%Corners;
        float a=(corner+(float)step/(Corners-1))*Mathf.PI*.5f;
        float x=(corner==0 || corner==3)?hx-r:-(hx-r);
        float y=(corner<2)?hy-r:-(hy-r);
        return new Vector2(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r);
    }

    private static void AddCap(Slice s,bool forward,List<Vector3> v,List<Vector2> uv,List<int> t)
    {
        int center=v.Count;
        v.Add(new Vector3(0,0,s.Depth)); uv.Add(new Vector2(.5f,.5f));
        for(int i=0;i<Ring;++i)
        {
            Vector2 p=Point(s,i); v.Add(new Vector3(p.x,p.y,s.Depth));
            uv.Add(new Vector2(p.x/s.Width+.5f,p.y/s.Height+.5f));
            int a=center+1+i,b=center+1+(i+1)%Ring;
            t.Add(center);t.Add(forward?a:b);t.Add(forward?b:a);
        }
    }
}
#endif
