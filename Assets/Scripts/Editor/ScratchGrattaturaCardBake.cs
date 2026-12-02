#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only authoring; no UI objects are created during gameplay.
[InitializeOnLoad]
internal static class ScratchGrattaturaCardBake
{
    private const string ScenePath = "Assets/Scenes/ScratchToRiches.unity";

    static ScratchGrattaturaCardBake()
    {
        EditorApplication.delayCall += BakeOpenScene;
        EditorSceneManager.sceneOpened += (scene, mode) => BakeOpenScene();
    }

    [MenuItem("Tools/Scratchaholic/Bake Grattatura Cards")]
    private static void BakeOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded) return;
        bool wasDirty = scene.isDirty;
        bool changed = false;
        foreach (var root in scene.GetRootGameObjects())
        foreach (var node in root.GetComponentsInChildren<ScratchHoldToBuy>(true))
        {
            var entry = ScratchSkillCatalogV2.Find(node.StableSkillId);
            if (entry == null || !entry.demoEligible || !entry.id.StartsWith("G")) continue;
            if (node.transform.Find("CompactState") != null) continue;
            var icon = node.transform.Find("Icon")?.GetComponent<Image>();
            var title = node.GetComponentInChildren<TMP_Text>(true);
            if (icon == null || title == null) { Debug.LogError("Grattatura card missing authored references: " + entry.id); continue; }
            Place(icon.rectTransform, 9, 15, 76, 76);
            icon.preserveAspect = true;
            Place(title.rectTransform, 95, 10, 112, 30);
            title.text = entry.title;
            title.fontStyle = FontStyles.Bold;
            title.fontSize = 17;
            title.enableAutoSizing = true;
            title.fontSizeMin = 11;
            title.fontSizeMax = 17;
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.raycastTarget = false;
            title.margin = Vector4.zero;
            title.overflowMode = TextOverflowModes.Truncate;
            var state = Object.Instantiate(title.gameObject, node.transform);
            state.name = "CompactState";
            var stateText = state.GetComponent<TMP_Text>();
            Place(stateText.rectTransform, 95, 65, 112, 25);
            stateText.fontSize = 12;
            stateText.fontSizeMin = 10;
            stateText.fontSizeMax = 12;
            stateText.alignment = TextAlignmentOptions.Center;
            stateText.fontStyle = FontStyles.Normal;
            stateText.text = "<b>BLOCCATO</b>";
            float width = Mathf.Min(19f, (112f - 4f * (entry.maxLevel - 1)) / entry.maxLevel);
            for (int i = 0; i < entry.maxLevel; i++)
            {
                var go = new GameObject("CompactLevel" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(node.transform, false);
                var pip = go.GetComponent<Image>();
                pip.raycastTarget = false;
                pip.color = new Color32(77,94,85,255);
                Place(pip.rectTransform, 95 + i * (width + 4), 45, width, 11);
            }
            EditorUtility.SetDirty(node);
            changed = true;
        }
        if (!changed) return;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!wasDirty) EditorSceneManager.SaveScene(scene);
        Debug.Log("Grattatura cards baked in editor. " + (wasDirty ? "Save scene to persist." : "Scene saved."));
    }

    private static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
    }
}
#endif
