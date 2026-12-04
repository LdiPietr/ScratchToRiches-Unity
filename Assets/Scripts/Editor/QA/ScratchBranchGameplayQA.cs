#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

// Deterministic isolated component-level regression. No scene changes or real save writes.
public static class ScratchBranchGameplayQA
{
    private static readonly List<string> Rows = new List<string>();
    private static int failures;
    private static GameObject host;

    [MenuItem("Tools/Scratch to Riches/QA Grattatura - funzionale")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || ScratchGameFeelPrefs.Active ||
            ScratchAutoplayWindow.AnyTestRunning || ScratchManualTelemetry.IsRecording)
            throw new InvalidOperationException("Run in Edit Mode with autoplay and recording stopped.");
        Rows.Clear(); Rows.Add("check;status;detail"); failures = 0;
        var folder = Path.Combine(Application.persistentDataPath, "GrattaturaQA",
            DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0,6));
        Directory.CreateDirectory(folder);
        try
        {
            Case("BASELINE", () => Fixture((skills, cells) => {
                Equal("base radius", cells.EffectiveBrushRadius, cells.BrushRadius);
                Equal("first touch", cells.FirstStrokeBonus, 0);
                Equal("stripes", cells.AdditionalScratchStripes, 0);
                Equal("threshold", cells.ScratchPercentage, 85);
                Check("fan disabled", !cells.FanModeEnabled);
                Check("continuous disabled", !cells.ContinuousDragEnabled);
                Check("Titan locked", !skills.TitanUnlocked && !skills.TryConsumeManualTitanCharge());
            }));
            for (int level = 1; level <= 5; level++)
            {
                int lv = level;
                Case("G01_L" + lv, () => Fixture((skills, cells) =>
                    Equal("MegaScratch radius", cells.EffectiveBrushRadius, cells.BrushRadius + 2 * lv), ("G01",lv)));
            }
            for (int level = 1; level <= 2; level++)
            {
                int lv = level;
                Case("G02_L" + lv, () => Fixture((skills, cells) => Equal("first touch", cells.FirstStrokeBonus,4*lv), ("G02",lv)));
                Case("G03_L" + lv, () => Fixture((skills, cells) => Equal("parallel stripes", cells.AdditionalScratchStripes,lv), ("G03",lv)));
                Case("G05_L" + lv, () => Fixture((skills, cells) => {
                    Equal("first-cell modifier", cells.SkillValue(SkillStat.FirstCellRadius),3*lv);
                    Equal("no ticket: normal radius",cells.EffectiveBrushRadius,cells.BrushRadius);
                }, ("G05",lv)));
                Case("G06_L" + lv, () => Fixture((skills, cells) => Equal("threshold",cells.ScratchPercentage,85-5*lv), ("G06",lv)));
            }
            Case("G04", () => Fixture((skills,cells) => Check("fan enabled",cells.FanModeEnabled),("G04",1)));
            Case("G07", () => Fixture((skills,cells) => Check("continuous enabled",cells.ContinuousDragEnabled),("G07",1)));
            Case("COMBINED", () => Fixture((skills,cells) => {
                Equal("radius",cells.EffectiveBrushRadius,cells.BrushRadius+10);
                Equal("first touch",cells.FirstStrokeBonus,8);
                Equal("stripes",cells.AdditionalScratchStripes,2);
                Equal("threshold",cells.ScratchPercentage,75);
                Check("both modes",cells.FanModeEnabled && cells.ContinuousDragEnabled);
                Equal("Titan radius factor",cells.SkillValue(SkillStat.TitanRadiusMultiplier,1),2.5);
                Equal("Titan extra stripes",cells.SkillValue(SkillStat.TitanExtraStripes),3);
            },("G01",5),("G02",2),("G03",2),("G04",1),("G05",2),("G06",2),("G07",1),("G08",1)));
            Case("G08", () => Fixture((skills,cells) => {
                Check("Titan enabled",skills.TitanUnlocked);
                Equal("initial fixture charge",skills.TitanCharges,1);
                Check("consume once",skills.TryConsumeManualTitanCharge());
                Equal("empty",skills.TitanCharges,0);
                Check("no activation without charge",!skills.TryConsumeManualTitanCharge());
                for(int i=0;i<4;i++) skills.OnCompletedScratchCell();
                Equal("no early recharge",skills.TitanCharges,0);
                skills.OnCompletedScratchCell();
                Equal("recharge at fifth cell",skills.TitanCharges,1);
                for(int i=0;i<30;i++) skills.OnCompletedScratchCell();
                Equal("capacity",skills.TitanCharges,3);
                Equal("persisted charge",ScratchGameFeelPrefs.GetInt("STR_GDDV2_TitanCharges"),3);
            },("G08",1)));
            Case("MODULAR_COMPOSITION", () => {
                var a = new ScratchSkillCatalogV2.Entry {id="test-a",maxLevel=2,demoEligible=true,
                    effects=new[]{new SkillEffect{stat=SkillStat.ScratchRadius,operation=SkillOperation.AddPerLevel,value=2}}};
                var b = new ScratchSkillCatalogV2.Entry {id="test-b",maxLevel=1,demoEligible=true,
                    effects=new[]{new SkillEffect{stat=SkillStat.ScratchRadius,operation=SkillOperation.AddPerLevel,value=3}}};
                var list = new List<ScratchSkillCatalogV2.Entry>{a,b};
                double Read() => SkillEffectEngine.Evaluate(list,_=>2,SkillStat.ScratchRadius,10,true);
                Equal("compose distinct IDs",Read(),17);
                list.Remove(a); Equal("remove effect",Read(),13);
                b.effects[0].value=7; Equal("edit data",Read(),17);
                b.demoEligible=false; Equal("edition lock",Read(),10);
            });
        }
        finally
        {
            if(host!=null) UnityEngine.Object.DestroyImmediate(host);
            if(ScratchGameFeelPrefs.Active) ScratchGameFeelPrefs.End();
            File.WriteAllLines(Path.Combine(folder,"grattatura_checks.csv"),Rows);
        }
        if(failures!=0) throw new InvalidOperationException("GRATTATURA QA FAIL: "+failures+" checks. "+folder);
        Debug.Log("GRATTATURA QA PASS: "+(Rows.Count-1)+" checks. "+folder);
    }

    private static void Fixture(Action<ScratchSkillTree,ScratchCellManager> run, params (string id,int level)[] owned)
    {
        ScratchGameFeelPrefs.Begin();
        try
        {
            foreach(var pair in owned) ScratchGameFeelPrefs.SetInt("STR_GDDV2_Skill_"+pair.id,pair.level);
            ScratchGameFeelPrefs.SetInt("STR_GDDV2_TitanCharges",1);
            host = new GameObject("QA isolated scratching",typeof(RectTransform)) {hideFlags=HideFlags.HideAndDontSave};
            host.SetActive(false);
            var skills=host.AddComponent<ScratchSkillTree>();
            var cells=host.AddComponent<ScratchCellManager>();
            run(skills,cells);
        }
        finally
        {
            if(host!=null) UnityEngine.Object.DestroyImmediate(host);
            host=null; ScratchGameFeelPrefs.End();
        }
    }

    private static string current;
    private static void Case(string name, Action action)
    {
        current=name;
        try { action(); } catch(Exception e) { Check("exception",false,e.GetType().Name+": "+e.Message); }
    }
    private static void Equal(string check,double actual,double expected) => Check(check,Math.Abs(actual-expected)<.00001,
        "actual="+actual.ToString("G",CultureInfo.InvariantCulture)+" expected="+expected.ToString("G",CultureInfo.InvariantCulture));
    private static void Check(string check,bool ok,string detail="")
    {
        if(!ok) failures++;
        Rows.Add(current+"/"+check+";"+(ok?"PASS":"FAIL")+";"+detail.Replace(';',',').Replace('\n',' ').Replace('\r',' '));
    }
}
#endif
