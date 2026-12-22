#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Opens the committed scene. No scene or asset generation.
internal static class ScratchMainMenuPrototypeBaker
{
    private const string ScenePath = "Assets/Scenes/MainMenuPrototype.unity";
    private const string QaKey = "Scratchaholic.MainMenuPrototype.QA";

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/1 - Open saved scene")]
    private static void OpenMenu() { OpenSavedScene(); }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/2 - Play manual")]
    private static void PlayManual() { Play(false); }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/3 - Run visual QA")]
    private static void RunQA() { Play(true); }

    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/4 - Build Windows intro verification")]
    private static void BuildWindowsIntroVerification()
    {
        var scenes = System.Array.FindAll(EditorBuildSettings.scenes, scene => scene.enabled);
        int menu = System.Array.FindIndex(scenes, scene => scene.path == ScenePath);
        int gameplay = System.Array.FindIndex(scenes, scene => scene.path == "Assets/Scenes/ScratchToRiches.unity");
        if (menu < 0 || gameplay <= menu)
        {
            Debug.LogError("Intro build requires the baked menu before the gameplay scene.");
            return;
        }
        var folder = Path.Combine(Path.GetTempPath(), "ScratchaholicIntroQA", System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(folder);
        var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = System.Array.ConvertAll(scenes, scene => scene.path),
            locationPathName = Path.Combine(folder, "ScratchaholicIntroQA.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        Debug.Log($"Scratchaholic intro Windows build: {build.summary.result} | {build.summary.outputPath}");
    }

    private static bool OpenSavedScene(bool reloadForQa = false)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("Missing committed prototype scene. Pull Main-Menu; no scene generation is performed.");
            return false;
        }
        if (reloadForQa || SceneManager.GetActiveScene().path != ScenePath || SceneManager.sceneCount != 1)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        return true;
    }

    private static void Play(bool qa)
    {
        if (!OpenSavedScene(reloadForQa: qa)) return;
        if (SceneManager.GetActiveScene().isDirty)
        {
            Debug.LogError("Save the prototype scene before testing.");
            return;
        }
        EditorPrefs.SetBool(QaKey, qa);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.isPlaying = true;
    }
}
#endif
