#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static partial class ScratchOptionsMenuQA
{
    private static void CheckCleanScene(ScratchOptionsMenu menu,ScratchCRTController crt)
    {
        var scene=SceneManager.GetActiveScene();
        var objects=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
        var missingScripts=objects.Where(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0).Select(t=>t.name).ToArray();
        Check("CLEANUP_MISSING_SCRIPTS",missingScripts.Length==0,string.Join("|",missingScripts));
        string yaml=File.ReadAllText(scene.path);
        var guids=Regex.Matches(yaml,@"guid: ([0-9a-f]{32})").Cast<Match>().Select(m=>m.Groups[1].Value).Distinct();
        var missing=guids.Where(g=>!g.StartsWith("0000000000000000",StringComparison.Ordinal)&&
            string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        Check("CLEANUP_EXTERNAL_GUIDS",missing.Length==0,string.Join("|",missing));
        Check("CLEANUP_90_NODES",objects.Count(t=>t.name.StartsWith("MapSkillNode_",StringComparison.Ordinal))==90);
        Check("CLEANUP_25_CELLS",objects.Count(t=>Regex.IsMatch(t.name,@"^Cell_\d+$"))==25);
        var mat=crt.CRTMaterial;
        Check("CLEANUP_CRT_V9",mat!=null&&mat.shader!=null&&mat.shader.isSupported&&
            mat.HasProperty("_FineDetail")&&mat.GetFloat("_FineDetail")>=.90f&&
            mat.HasProperty("_PixelBlock")&&mat.GetFloat("_PixelBlock")>=4&&
            mat.HasProperty("_Scanlines")&&mat.GetFloat("_Scanlines")>=.43f);
        Check("CLEANUP_HUD_ART",ScratchVintageHudAudit.ValidateRightPanels(menu.GetComponent<ScratchVintageGameplayHUD>(),out string detail),detail);
    }

    private static void CheckSkillCopy()
    {
        var all=ScratchSkillCatalogV2.All;
        var missing=new List<string>();
        var mismatch=new List<string>();
        foreach(var e in all)
        {
            if(!ScratchLocalization.TryGetSkillEnglish(e.id,out string title,out string description)||
                string.IsNullOrWhiteSpace(title)||string.IsNullOrWhiteSpace(description))
            {missing.Add(e.id);continue;}
            if(!string.Equals(ScratchLocalization.Translate(e.title),title,StringComparison.OrdinalIgnoreCase)||
                !string.Equals(ScratchLocalization.Translate(e.description),description,StringComparison.OrdinalIgnoreCase))
                mismatch.Add(e.id);
        }
        Check("L10N_CATALOG_90",all.Count==90&&missing.Count==0,string.Join("|",missing));
        Check("L10N_CATALOG_TRANSLATIONS",mismatch.Count==0,string.Join("|",mismatch));
        Check("L10N_APPROVED_NAMES",ScratchLocalization.TryGetSkillEnglish("C03",out string c3,out _)&&c3=="FORTUNATO"&&
            ScratchLocalization.TryGetSkillEnglish("C05",out string c5,out _)&&c5=="DORATO"&&
            ScratchLocalization.TryGetSkillEnglish("F04",out string f4,out string d4)&&f4=="Jolly"&&d4=="A jolly up your sleeve.");
        Check("L10N_AUTOMATION_COPY",ScratchLocalization.Translate("AUTOMAZIONE progressiva")=="Progressive automation"&&
            ScratchLocalization.Translate("Sblocca nuovi automatismi")=="Unlock new automation"&&
            ScratchLocalization.Translate("Mantieni il controllo manuale")=="Keep manual control");
        Check("L10N_AUTOMATION_CATALOG",all.Count(e=>e.id.StartsWith("A",StringComparison.Ordinal))==10&&
            all.Where(e=>e.id.StartsWith("A",StringComparison.Ordinal)).All(e=>!missing.Contains(e.id)&&!mismatch.Contains(e.id)));
        Check("PAYOUT_FORMAT_NO_PLUS",ScratchFlowPresentation.PopupAmount(0)=="0"&&
            ScratchFlowPresentation.PopupAmount(20)=="20"&&ScratchFlowPresentation.PopupAmount(12345)==12345.ToString("N0")&&
            ScratchFlowPresentation.PopupNet(5,10,false).Contains("-5"));
        string[] ticketNames={"CLASSICO","FORTUNATO","DORATO","DIAMANTE"};
        Check("L10N_TICKET_BRANDS",ticketNames.All(name=>
            ScratchLocalization.Translate(name)==name&&
            ScratchLocalization.Translate(name.ToLowerInvariant())==name.ToLowerInvariant()&&
            ScratchLocalization.Translate("BIGLIETTO "+name)=="TICKET "+name&&
            ScratchLocalization.Translate("RIACQUISTA "+name+"\n<size=24>GRATIS</size>")=="BUY AGAIN "+name+"\n<size=24>FREE</size>")));
        Check("L10N_TICKET_BRANDS_MILESTONES",ScratchLocalization.Translate("COMPLETA 14 DORATI")=="COMPLETE 14 DORATO TICKETS"&&
            ScratchLocalization.Translate("biglietti dorati")=="DORATO tickets");
        Check("L10N_DYNAMIC_FORMAT",ScratchLocalization.Translate("SCELTE 2/3 | GRATTATE 1/3")=="PICKS 2/3 | SCRATCHES 1/3"&&
            ScratchLocalization.Translate("<color=#EAC25C>Bilancio netto: +20 monete</color>")=="<color=#EAC25C>Net balance: +20 coins</color>"&&
            ScratchLocalization.Translate("DIAMANTE")=="DIAMANTE"&&ScratchLocalization.Translate("DIAMANTE",true)=="DIAMOND");
    }

    private static bool HasVisibleText(Transform root,string expected)
    {
        return root.GetComponentsInChildren<TMP_Text>(false).Any(t=>t.isActiveAndEnabled&&
            t.text.IndexOf(expected,StringComparison.Ordinal)>=0);
    }

    private static IEnumerator CheckAllSkillDetails(ScratchSkillTreeUI ui)
    {
        var so=new SerializedObject(ui);
        var title=so.FindProperty("selectedTitle")?.objectReferenceValue as TMP_Text;
        var description=so.FindProperty("selectedDescription")?.objectReferenceValue as TMP_Text;
        if(title==null||description==null)
        {Check("L10N_90_DETAIL_VIEWS",false,"Missing authored detail labels");yield break;}
        int tested=0;
        var bad=new List<string>();
        foreach(var entry in ScratchSkillCatalogV2.All)
        {
            ui.HoverSkill(entry.id);
            if(!ScratchLocalization.TryGetSkillEnglish(entry.id,out string name,out string copy)||
                title.text.IndexOf(name,StringComparison.OrdinalIgnoreCase)<0||
                description.text.IndexOf(copy,StringComparison.OrdinalIgnoreCase)<0)
                bad.Add(entry.id);
            tested++;
            if(tested%10==0)yield return null;
        }
        Check("L10N_90_DETAIL_VIEWS",tested==90&&bad.Count==0,string.Join("|",bad));
    }

    private static bool VisibleOnScreen(TMP_Text t)
    {
        if(t==null||!t.isActiveAndEnabled||t.color.a<=.01f||string.IsNullOrWhiteSpace(t.text))return false;
        foreach(var group in t.GetComponentsInParent<CanvasGroup>(true))
            if(group.alpha<=.01f)return false;
        var canvas=t.canvas;
        Camera cam=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        var corners=new Vector3[4];t.rectTransform.GetWorldCorners(corners);
        var a=RectTransformUtility.WorldToScreenPoint(cam,corners[0]);
        var b=RectTransformUtility.WorldToScreenPoint(cam,corners[2]);
        var visible=new Rect(0,0,Screen.width,Screen.height);
        var box=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
        if(!visible.Overlaps(box))return false;
        // A node cut by the authored scroll mask is not an on-screen text overflow.
        foreach(var mask in t.GetComponentsInParent<RectMask2D>(true))
        {
            mask.rectTransform.GetWorldCorners(corners);
            a=RectTransformUtility.WorldToScreenPoint(cam,corners[0]);b=RectTransformUtility.WorldToScreenPoint(cam,corners[2]);
            var clip=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
            if(!clip.Contains(box.center))return false;
        }
        return true;
    }

    private static void CheckEnglishFit(Transform root,string stage)
    {
        Canvas.ForceUpdateCanvases();
        var overflow=new List<string>();
        var rendered=new List<string>();
        foreach(var t in root.GetComponentsInChildren<TMP_Text>(false))
        {
            if(!VisibleOnScreen(t)||ScratchLocalization.Source(t)==t.text)continue;
            t.ForceMeshUpdate();
            rendered.Add(t.name+"="+t.text.Replace("\n"," "));
            var rect=t.rectTransform.rect;
            var bounds=t.textBounds.size;
            if(rect.width>0&&rect.height>0&&(t.isTextOverflowing||bounds.x>rect.width+3||bounds.y>rect.height+3))
                overflow.Add(t.name+"="+t.text.Replace("\n"," "));
        }
        File.AppendAllLines(Path.Combine(folder,"localized_visible_text.txt"),
            new[]{"["+stage+"]"}.Concat(rendered).Concat(overflow.Select(x=>"OVERFLOW: "+x)));
        Check("L10N_FIT_"+stage,rendered.Count>0&&overflow.Count==0,string.Join("|",overflow));
    }

    private static Dictionary<string,int> AbilityLevels(ScratchSkillTree skills)
    {
        return typeof(ScratchSkillTree).GetField("stableLevels",
            System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
            ?.GetValue(skills) as Dictionary<string,int>;
    }

    private static Dictionary<string,int> EnableAbilityNamesFixture(ScratchSkillTree skills)
    {
        var old=new Dictionary<string,int>();
        var levels=AbilityLevels(skills);
        if(!ScratchGameFeelPrefs.Active||levels==null)
        {Check("ABILITY_FIXTURE",false,"Missing isolated QA profile");return old;}
        foreach(string id in new[]{"G04","C06","G08"})
        {old[id]=skills.GetLevel(id);levels[id]=1;}
        Check("ABILITY_FIXTURE",true,"G04,C06,G08 in isolated memory only");
        return old;
    }

    private static void RestoreAbilityNamesFixture(ScratchSkillTree skills,Dictionary<string,int> previous)
    {
        var levels=AbilityLevels(skills);
        if(levels!=null)foreach(var pair in previous)levels[pair.Key]=pair.Value;
    }

    private static void CheckAbilityNames(Transform root,string locale)
    {
        Canvas.ForceUpdateCanvases();
        string[] ids={"G04","C06","G08"};
        var failures=new List<string>();
        for(int i=0;i<ids.Length;i++)
        {
            string key="AbilityStatus_"+(i+1);
            var label=root.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name==key);
            var entry=ScratchSkillCatalogV2.Find(ids[i]);
            if(label==null||entry==null||!label.isActiveAndEnabled||label.text!=entry.title)
            {failures.Add(key+": "+(label==null?"missing":label.text));continue;}
            label.ForceMeshUpdate();
            if(label.isTextOverflowing||label.textBounds.size.x>label.rectTransform.rect.width+2f||
                label.textBounds.size.y>label.rectTransform.rect.height+2f)
                failures.Add(key+": text does not fit");
        }
        Check("L10N_ACTIVE_ABILITY_NAMES_"+locale,failures.Count==0,string.Join("|",failures));
    }

    private static IEnumerator ScratchOne(ScratchCell cell)
    {
        var image=new SerializedObject(cell).FindProperty("scratchImage")?.objectReferenceValue as RawImage;
        if(image==null||EventSystem.current==null){Check("SCRATCH_"+cell.name,false,"Missing coating or EventSystem");yield break;}
        var rt=image.rectTransform;
        var canvas=image.canvas;
        Camera cam=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        var raycaster=canvas!=null?canvas.GetComponent<GraphicRaycaster>():null;
        var pointer=new PointerEventData(EventSystem.current){pointerId=-809,button=PointerEventData.InputButton.Left};
        if(raycaster!=null)pointer.pointerPressRaycast=new RaycastResult{module=raycaster,gameObject=image.gameObject};
        Action<float,float> position=(u,v)=>{
            var r=rt.rect;
            pointer.position=RectTransformUtility.WorldToScreenPoint(cam,rt.TransformPoint(
                new Vector3(Mathf.Lerp(r.xMin,r.xMax,u),Mathf.Lerp(r.yMin,r.yMax,v),0)));
        };
        position(.5f,.5f);cell.OnPointerDown(pointer);
        for(int i=0;i<360&&!cell.IsComplete;i++)
        {
            int row=(i%180)/15,col=i%15;
            float u=.04f+(row%2==0?col:14-col)*(.92f/14f);
            float v=.07f+row*(.86f/11f);
            position(u,v);cell.OnDrag(pointer);
            if(i%8==0)yield return null;
        }
        cell.OnPointerUp(pointer);
        Check("SCRATCH_"+cell.name,cell.IsComplete,cell.RevealedPercentage.ToString("F1"));
    }
}
#endif
