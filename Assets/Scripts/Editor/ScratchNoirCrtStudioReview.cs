#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Studio reference of the actual baked meshes, without modifying the game scene or materials.
internal static class ScratchNoirCrtStudioReview
{
    [MenuItem("Tools/Scratch to Riches/Main Menu Prototype/6 - Capture CRT in neutral light")]
    private static void Capture()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = SceneManager.GetActiveScene();
        Transform source = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            source = root.transform.Find("CRT cabinet");
            if (source != null) break;
        }
        if (source == null)
        {
            Debug.LogError("Open the saved Scratchaholic intro before capturing its CRT.");
            return;
        }

        string output = Path.Combine(Application.persistentDataPath, "CRTStudioReview",
            System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(output);
        var utility = new PreviewRenderUtility();
        var materials = new Dictionary<Material, Material>();
        try
        {
            var set = new GameObject("Studio CRT specimen");
            utility.AddSingleGO(set);
            CopyMeshes(source, set.transform, materials);
            InspectSightline(set.transform,new Vector2(1.605f,2.657f),output);
            utility.camera.clearFlags = CameraClearFlags.SolidColor;
            utility.camera.backgroundColor = new Color(.148f, .156f, .172f, 1);
            utility.camera.orthographic = true;
            utility.camera.orthographicSize = 2.0f;
            utility.camera.nearClipPlane = .05f;
            utility.camera.farClipPlane = 40f;
            utility.camera.allowHDR = false;
            utility.ambientColor = new Color(.42f, .43f, .45f, 1f);
            utility.lights[0].transform.rotation = Quaternion.Euler(31f, -29f, 0f);
            utility.lights[0].color = Color.white;
            utility.lights[0].intensity = 1.36f;
            utility.lights[1].transform.rotation = Quaternion.Euler(15f, 55f, 0f);
            utility.lights[1].color = Color.white;
            utility.lights[1].intensity = .72f;
            Shoot(utility, output, "CRT_front.png", new Vector3(0, 2.04f, -8));
            Shoot(utility, output, "CRT_three_quarter.png", new Vector3(4.05f, 3.28f, -7.0f));
            var caseFront=set.transform.Find("Front casing");
            if(caseFront!=null)
            {
                caseFront.gameObject.SetActive(false);
                Shoot(utility, output, "CRT_exploded.png", new Vector3(0, 2.04f, -8));
                caseFront.gameObject.SetActive(true);
            }
            Debug.Log("Scratchaholic CRT studio captures: " + output);
        }
        finally
        {
            utility.Cleanup();
            foreach (var material in materials.Values) Object.DestroyImmediate(material);
        }
    }

    private static void Shoot(PreviewRenderUtility utility, string output, string file, Vector3 eye)
    {
        Vector3 target = new Vector3(0, 1.94f, -.10f);
        utility.camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target-eye));
        utility.BeginStaticPreview(new Rect(0, 0, 1280, 860));
        utility.Render();
        Texture2D texture = utility.EndStaticPreview();
        try { File.WriteAllBytes(Path.Combine(output, file), texture.EncodeToPNG()); }
        finally { Object.DestroyImmediate(texture); }
    }

    private static void InspectSightline(Transform set, Vector2 sample, string output)
    {
        var intersections=new List<(float depth,string name)>();
        foreach(var filter in set.GetComponentsInChildren<MeshFilter>())
        {
            var mesh=filter.sharedMesh;
            if(mesh==null || !mesh.isReadable) continue;
            var world=filter.transform.localToWorldMatrix;
            var vertices=mesh.vertices;
            var indices=mesh.triangles;
            float best=float.PositiveInfinity;
            for(int i=0;i<indices.Length;i+=3)
            {
                Vector3 a=world.MultiplyPoint3x4(vertices[indices[i]]);
                Vector3 b=world.MultiplyPoint3x4(vertices[indices[i+1]]);
                Vector3 c=world.MultiplyPoint3x4(vertices[indices[i+2]]);
                float d=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);
                if(Mathf.Abs(d)<.000001f) continue;
                float u=((b.y-c.y)*(sample.x-c.x)+(c.x-b.x)*(sample.y-c.y))/d;
                float v=((c.y-a.y)*(sample.x-c.x)+(a.x-c.x)*(sample.y-c.y))/d;
                float w=1-u-v;
                if(u>=0 && v>=0 && w>=0) best=Mathf.Min(best,u*a.z+v*b.z+w*c.z);
            }
            if(!float.IsPositiveInfinity(best)) intersections.Add((best,filter.name));
        }
        intersections.Sort((a,b)=>a.depth.CompareTo(b.depth));
        var lines=intersections.ConvertAll(hit=>hit.depth.ToString("F4")+"  "+hit.name);
        File.WriteAllLines(Path.Combine(output,"SpeakerSightline.txt"),lines);
    }

    private static void CopyMeshes(Transform src, Transform dst, Dictionary<Material, Material> materials)
    {
        foreach (Transform child in src)
        {
            if (!child.gameObject.activeSelf || child.name.Contains("scanlines") || child.name.Contains("boot")) continue;
            var filter = child.GetComponent<MeshFilter>();
            var renderer = child.GetComponent<MeshRenderer>();
            if (filter == null && child.childCount == 0) continue;
            var copy = new GameObject(child.name);
            copy.transform.SetParent(dst, false);
            copy.transform.localPosition = child.localPosition;
            copy.transform.localRotation = child.localRotation;
            copy.transform.localScale = child.localScale;
            if (filter != null && renderer != null && filter.sharedMesh != null)
            {
                copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var visual = copy.AddComponent<MeshRenderer>();
                var mapped = new List<Material>();
                foreach (var m in renderer.sharedMaterials)
                {
                    if (m == null) { mapped.Add(null); continue; }
                    if (!materials.TryGetValue(m, out var neutral))
                    {
                        neutral = new Material(Shader.Find("Standard"));
                        Color color = m.HasProperty("_Color") ? m.color : Color.gray;
                        float mode = m.HasProperty("_Mode") ? m.GetFloat("_Mode") : 0f;
                        bool glass = m.name == "Screen Off" || m.name == "Screen On";
                        neutral.color = glass ? new Color(.078f,.087f,.088f) : color;
                        neutral.SetFloat("_Metallic", mode >= 27.5f && mode < 28.5f ? .7f : 0f);
                        neutral.SetFloat("_Glossiness", glass ? .89f : mode >= 27.5f && mode < 28.5f ? .58f : .27f);
                        materials.Add(m, neutral);
                    }
                    mapped.Add(neutral);
                }
                visual.sharedMaterials = mapped.ToArray();
                visual.shadowCastingMode = ShadowCastingMode.On;
            }
            CopyMeshes(child, copy.transform, materials);
        }
    }
}
#endif