#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// This is an Editor-only maintenance operation. No objects are made in the player.
// Use the actual saved local scene, including the approved options curtain.
internal static class ScratchProjectCleanup
{
    private const string MainScene = "Assets/Scenes/ScratchToRiches.unity";
    // The active design system, newly approved perk artwork, CRT, ticket family,
    // TMP and all Resources are excluded. Legacy folders may still contain live art:
    // dependency closure and explicit source references always win.
    private static readonly string[] LegacyRoots = {
        "Assets/Art/Branding/", "Assets/Art/ScratchCovers/", "Assets/Art/Symbols/",
        "Assets/Art/Tickets/", "Assets/Art/Upgrades/",
        "Assets/Art/PhysicalPrint/Branding/", "Assets/Art/PhysicalPrint/Environment/",
        "Assets/Art/PhysicalPrint/ScratchCovers/", "Assets/Art/PhysicalPrint/Symbols/",
        "Assets/Art/PhysicalPrint/Tickets/", "Assets/Art/PhysicalPrint/UI/",
        "Assets/Art/PhysicalPrint/Upgrades/Caselle/", "Assets/Art/PhysicalPrint/Upgrades/Economia/",
        "Assets/Art/PhysicalPrint/Upgrades/Grattamento/", "Assets/Art/PhysicalPrint/Upgrades/Roots/",
        "Assets/Art/PhysicalPrint/Upgrades/Tempo/"
    };
    [MenuItem("Tools/Scratch to Riches/Maintenance/Audit unused legacy assets")]
    private static void Audit() => Run(false);
    [MenuItem("Tools/Scratch to Riches/Maintenance/Clean unused legacy assets")]
    private static void Clean() => Run(true);

    private static void Run(bool apply)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || ScratchGameFeelPrefs.Active ||
           ScratchAutoplayWindow.AnyTestRunning || ScratchManualTelemetry.IsRecording)
        { Debug.LogError("Cleanup: stop Play Mode, autoplay, recording and QA first."); return; }
        if(SceneManager.GetActiveScene().path!=MainScene || SceneManager.sceneCount!=1)
        { Debug.LogError("Cleanup: open ScratchToRiches alone first."); return; }
        if(SceneManager.GetActiveScene().isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        { Debug.LogWarning("Cleanup cancelled."); return; }
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty){Debug.LogError("Cleanup: save the scene first.");return;}
        var options=ScratchOptionsMenuBaker.FindAuthoredController(scene);
        if(!ScratchOptionsMenuBaker.ValidateAuthored(options,out string reason))
        {
            Debug.Log("Cleanup: baking approved Options V4 first ("+reason+").");
            if(!ScratchOptionsMenuBaker.TryBake()){Debug.LogError("Cleanup aborted: "+ScratchOptionsMenuBaker.LastError);return;}
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var all=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/",StringComparison.Ordinal)
            && !AssetDatabase.IsValidFolder(p) && File.Exists(p)).ToArray();
        var candidates=all.Where(p=>p.EndsWith(".png",StringComparison.OrdinalIgnoreCase) &&
            LegacyRoots.Any(r=>p.StartsWith(r,StringComparison.Ordinal))).ToArray();
        var candidateSet=new HashSet<string>(candidates,StringComparer.Ordinal);
        // Keep everything referenced by ANY retained asset (main scene, lab,
        // prefabs, ScriptableObjects, materials and nonlegacy art), not only the build scene.
        var retained=all.Where(p=>!candidateSet.Contains(p)).ToArray();
        var dependencies=new HashSet<string>(AssetDatabase.GetDependencies(retained,true),StringComparer.Ordinal);
        var sources=all.Where(p=>p.EndsWith(".cs",StringComparison.OrdinalIgnoreCase) &&
            !p.EndsWith("/ScratchProjectCleanup.cs",StringComparison.Ordinal)).Select(File.ReadAllText).ToArray();
        string text=string.Join("\n",sources);
        var safe=new List<string>();
        var report=new List<string>{"status;asset;reason"};
        foreach(string path in candidates.OrderBy(p=>p,StringComparer.Ordinal))
        {
            var guid=AssetDatabase.AssetPathToGUID(path);
            string filename=Path.GetFileNameWithoutExtension(path);
            string parent=Path.GetDirectoryName(path).Replace('\\','/')+"/";
            string why=dependencies.Contains(path)?"Unity dependency":
                text.IndexOf(path,StringComparison.OrdinalIgnoreCase)>=0 ||
                text.IndexOf(filename,StringComparison.OrdinalIgnoreCase)>=0 ||
                text.IndexOf(parent,StringComparison.OrdinalIgnoreCase)>=0 ||
                (!string.IsNullOrEmpty(guid) && text.IndexOf(guid,StringComparison.OrdinalIgnoreCase)>=0)
                    ?"Explicit or potentially dynamic C# reference":null;
            if(why==null){safe.Add(path);report.Add("CANDIDATE;"+path+";No dependency or source reference");}
            else report.Add("KEEP;"+path+";"+why);
        }
        // If a retained candidate itself depends on another candidate, preserve that too.
        var protectedCandidates=candidates.Except(safe).ToArray();
        if(protectedCandidates.Length>0)
        {
            var extra=new HashSet<string>(AssetDatabase.GetDependencies(protectedCandidates,true),StringComparer.Ordinal);
            foreach(string path in safe.Where(extra.Contains).ToArray())
            {safe.Remove(path);report.Add("KEEP;"+path+";Dependency of protected legacy art");}
        }
        string output=Path.Combine(Application.persistentDataPath,"ProjectCleanup",DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(output);
        string csv=Path.Combine(output,"asset_cleanup.csv");
        File.WriteAllLines(csv,report);
        long bytes=safe.Sum(p=>new FileInfo(p).Length);
        Debug.Log("CLEANUP AUDIT: "+safe.Count+"/"+candidates.Length+" unused legacy sprites ("+(bytes/1048576d).ToString("F2")+" MiB). "+csv);
        if(!apply||safe.Count==0)return;
        if(!EditorUtility.DisplayDialog("Scratchaholic project cleanup",
            "Remove "+safe.Count+" unused legacy sprites and their .meta files?\n"+
            "The saved Options V4 scene, all retained dependencies and current art families are protected.\n"+
            "Review: "+csv+"\nGit can restore tracked files.","Remove unused sprites","Cancel"))return;
        int deleted=0;
        var touched=new HashSet<string>(StringComparer.Ordinal);
        foreach(string path in safe)
        {
            if(AssetDatabase.DeleteAsset(path))
            {deleted++;report.Add("DELETED;"+path+";Unused legacy sprite");touched.Add(Path.GetDirectoryName(path).Replace('\\','/'));}
            else report.Add("FAIL;"+path+";AssetDatabase.DeleteAsset returned false");
        }
        // Delete only empty folders from the retired families; preserve all nonempty folders.
        foreach(string folder in touched.OrderByDescending(p=>p.Length))
        {
            string p=folder;
            while(LegacyRoots.Any(r=>(p+"/").StartsWith(r,StringComparison.Ordinal)) &&
                Directory.Exists(p) && !Directory.EnumerateFileSystemEntries(p).Any())
            {
                if(!AssetDatabase.DeleteAsset(p))break;
                report.Add("DELETED_FOLDER;"+p+";Empty legacy folder");
                p=Path.GetDirectoryName(p).Replace('\\','/');
            }
        }
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        File.WriteAllLines(csv,report);
        if(deleted!=safe.Count)Debug.LogError("CLEANUP PARTIAL: "+deleted+"/"+safe.Count+" removed. "+csv);
        else Debug.Log("CLEANUP PASS: "+deleted+" legacy sprites removed. "+csv);
    }
}
#endif
