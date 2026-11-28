#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One-time authoring command. No runtime objects, textures or layout changes.
internal static class ScratchRewardButtonAuthoring
{
    private const string ScenePath = "Assets/Scenes/ScratchToRiches.unity";
    private const string Folder = "Assets/Art/UI/S02_Classic/Panels/RewardButtons";
    private static Color C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

    [MenuItem("Tools/Scratch to Riches/Applica rifinitura pulsanti popup")]
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { Debug.LogError("Esci dal Play Mode prima di modificare la scena."); return; }
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || scene.isDirty)
        { Debug.LogError("Apri ScratchToRiches e salva eventuali modifiche prima di eseguire il comando."); return; }
        ScratchFlowPresentation flow = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            flow = root.GetComponentInChildren<ScratchFlowPresentation>(true);
            if (flow != null) break;
        }
        if (flow == null) { Debug.LogError("ScratchFlowPresentation non trovato."); return; }
        var so = new SerializedObject(flow);
        Button repeat = Ref<Button>(so, "repeatTicketButton");
        Button change = Ref<Button>(so, "nextTicketButton");
        Button upgrades = Ref<Button>(so, "resultUpgradesButton");
        GameObject badge = Ref<GameObject>(so, "resultUpgradeBadge");
        if (repeat == null || change == null || upgrades == null || badge == null ||
            !(repeat.targetGraphic is Image) || !(change.targetGraphic is Image) ||
            !(upgrades.targetGraphic is Image))
        { Debug.LogError("Riferimenti serializzati del popup non validi. Nessuna modifica."); return; }

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Art/UI/S02_Classic/Panels", "RewardButtons");
        Sprite[] primary = CreateSet(true);
        Sprite[] secondary = CreateSet(false);
        foreach (Sprite sprite in primary) if (sprite == null) { Debug.LogError("Import sprite primario fallito."); return; }
        foreach (Sprite sprite in secondary) if (sprite == null) { Debug.LogError("Import sprite secondario fallito."); return; }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Refine reward buttons");
        Configure(repeat, primary);
        Configure(change, secondary);
        Configure(upgrades, secondary);
        Undo.RecordObject(badge.transform, "Refine upgrade badge");
        badge.transform.localScale = new Vector3(.85f, .85f, 1f);
        EditorUtility.SetDirty(badge.transform);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
        { Debug.LogError("Impossibile salvare la scena."); return; }
        Debug.Log("REWARD BUTTON AUTHORING PASS: 3 pulsanti, 8 sprite, badge 85%, scena salvata. Avvia il test visivo popup.");
    }

    private static T Ref<T>(SerializedObject so, string name) where T : Object
        => so.FindProperty(name)?.objectReferenceValue as T;

    private static void Configure(Button button, Sprite[] sprites)
    {
        var image = (Image)button.targetGraphic;
        Undo.RecordObjects(new Object[] { button, image }, "Author reward button states");
        image.sprite = sprites[0];
        image.overrideSprite = null;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.color = Color.white;
        button.transition = Selectable.Transition.SpriteSwap;
        var state = button.spriteState;
        state.highlightedSprite = sprites[1];
        state.selectedSprite = sprites[1];
        state.pressedSprite = sprites[2];
        state.disabledSprite = sprites[3];
        button.spriteState = state;
        // ColorBlock stays intact for the existing QA and label contrast policy.
        EditorUtility.SetDirty(button);
        EditorUtility.SetDirty(image);
        PrefabUtility.RecordPrefabInstancePropertyModifications(button);
        PrefabUtility.RecordPrefabInstancePropertyModifications(image);
    }

    private static Sprite[] CreateSet(bool gold)
    {
        string[] names = { "Normal", "Hover", "Pressed", "Disabled" };
        var sprites = new Sprite[4];
        for (int i = 0; i < names.Length; i++)
            sprites[i] = CreateSprite(gold, i, (gold ? "Primary_" : "Secondary_") + names[i]);
        return sprites;
    }

    private static Sprite CreateSprite(bool gold, int state, string name)
    {
        int w = gold ? 720 : 344, h = gold ? 84 : 100;
        bool down = state == 2, disabled = state == 3, hover = state == 1;
        float lip = down ? 4f : 9f;
        Color top = gold ? C(249, 220, 143) : C(53, 94, 77);
        Color bottom = gold ? C(191, 143, 49) : C(28, 59, 49);
        Color rim = gold ? C(255, 231, 165) : C(200, 160, 83);
        Color baseColor = gold ? C(118, 79, 26) : C(15, 33, 29);
        if (hover) { top = Color.Lerp(top, Color.white, .12f); rim = Color.Lerp(rim, Color.white, .2f); }
        if (down) { top = Color.Lerp(top, bottom, .35f); bottom = Color.Lerp(bottom, baseColor, .2f); }
        if (disabled)
        {
            top = gold ? C(100, 83, 50) : C(54, 67, 58);
            bottom = gold ? C(70, 57, 34) : C(32, 43, 37);
            rim = gold ? C(139, 114, 66) : C(107, 109, 76);
            baseColor = C(38, 33, 24);
        }
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float px = x + .5f, py = y + .5f;
            float body = RoundedDistance(px, py, 2f, 2f, w - 2f, h - 2f, 9f);
            float face = RoundedDistance(px, py, 2f, lip + 2f, w - 2f, h - 2f, 9f);
            float a = Mathf.Clamp01(.5f - body);
            Color col = baseColor;
            if (face < .5f)
            {
                float t = Mathf.Clamp01((py - lip - 2f) / (h - lip - 4f));
                float shade = Mathf.SmoothStep(0f, 1f, t);
                Color fill = Color.Lerp(bottom, top, shade);
                float grain = (((x * 73 + y * 151 + x * y * 13) & 31) / 31f - .5f) * .012f;
                fill = new Color(fill.r + grain, fill.g + grain, fill.b + grain, 1f);
                float inset = -face;
                if (inset < 1.5f) fill = rim;
                else if (inset < 3f) fill = Color.Lerp(fill, rim, t > .65f ? .62f : .22f);
                else if (inset < 4.5f && t > .7f) fill = Color.Lerp(fill, Color.white, .1f);
                col = Color.Lerp(baseColor, fill, Mathf.Clamp01(.5f - face));
            }
            col.a = a;
            pixels[y * w + x] = col;
        }
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();
        string path = Folder + "/" + name + ".png";
        try { File.WriteAllBytes(path, texture.EncodeToPNG()); }
        finally { Object.DestroyImmediate(texture); }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static float RoundedDistance(float x, float y, float l, float b, float r, float t, float radius)
    {
        float dx = Mathf.Abs(x - (l + r) * .5f) - ((r - l) * .5f - radius);
        float dy = Mathf.Abs(y - (b + t) * .5f) - ((t - b) * .5f - radius);
        return new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude +
            Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
    }
}
#endif
