#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static class ScratchClassicoPrintBaker
{
    private const string Root="Assets/Art/UI/";
    private const string Art=Root+"VintageDesignSystem/";
    internal static void Apply(RectTransform ticket)
    {
        var paper=ticket.Find("Classico artwork")?.GetComponent<RawImage>();
        var label=ticket.Find("NewGame/Label")?.GetComponent<TMP_Text>();
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"S02_Classic/Ticket/Ticket_Classic.png");
        var logo=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"S02_Classic/Branding/Logo_HUD.png");
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(Art+"ScratchClassicoContinuousPrint.shader");
        if (!paper || !label || !texture || !logo || !shader) throw new InvalidOperationException("Missing Classico print assets.");
        var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"Classico_ContinuousPrint.mat");
        if (!material)
        {
            material=new Material(shader);
            AssetDatabase.CreateAsset(material,Art+"Classico_ContinuousPrint.mat");
        }
        Undo.RecordObject(paper,"Use one continuous set of rays");
        paper.texture=texture;
        paper.material=material;
        Stamp(ticket,logo,label);
        foreach (string name in new[]{"NewGame","ContinueGame","TitleOptions","TitleExit"})
        {
            var cell=ticket.Find(name);
            if (!cell) continue;
            var caption=cell.GetComponentInChildren<TMP_Text>(true);
            if (caption)
            {
                Undo.RecordObject(caption,"Unify printed button typography");
                caption.fontSize=27;
                caption.fontStyle=FontStyles.Bold;
                caption.characterSpacing=1.1f;
                caption.alignment=TextAlignmentOptions.Center;
            }
            var foil=cell.Find("Classico silver foil")?.GetComponent<RawImage>();
            if (!foil || cell.Find("Ink under foil")) continue;
            var under=Rect("Ink under foil",cell,0,0,0,0);
            under.anchorMin=Vector2.zero; under.anchorMax=Vector2.one;
            under.offsetMin=new Vector2(9,9); under.offsetMax=new Vector2(-9,-9);
            var exposed=Undo.AddComponent<Image>(under.gameObject);
            exposed.color=new Color32(246,227,184,255);
            exposed.raycastTarget=false;
            under.SetSiblingIndex(foil.transform.GetSiblingIndex());
        }
    }

    internal static void CopyStamps(RectTransform source,RectTransform target)
    {
        foreach(string name in new[]{"Printed brand","Printed serial"})
        {
            var original=source.Find(name);
            if (!original) continue;
            var copy=UnityEngine.Object.Instantiate(original.gameObject,target,false);
            Undo.RegisterCreatedObjectUndo(copy,"Copy printed brand on Classico");
            copy.name=name;
        }
    }

    private static void Stamp(RectTransform sheet,Texture2D logo,TMP_Text example)
    {
        var brand=sheet.Find("Printed brand") as RectTransform;
        if (!brand)
        {
            brand=Rect("Printed brand",sheet,0,252,605,88);
            var ink=Undo.AddComponent<RawImage>(brand.gameObject); ink.texture=logo; ink.raycastTarget=false;
            brand.SetSiblingIndex(2);
        }
        if (sheet.Find("Printed serial") is RectTransform existing) { Undo.RecordObject(existing,"Inset the printed serial"); existing.anchoredPosition=new Vector2(-266,358); return; }
        var serial=Rect("Printed serial",sheet,-266,358,142,24);
        var label=Undo.AddComponent<TextMeshProUGUI>(serial.gameObject);
        label.font=example.font; label.fontSize=19; label.fontStyle=FontStyles.Bold;
        label.color=new Color32(255,235,160,255); label.text="SERIE 01"; label.characterSpacing=1.7f;
        label.raycastTarget=false; label.alignment=TextAlignmentOptions.MidlineLeft;
        serial.SetSiblingIndex(3);
    }

    private static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var go=new GameObject(name,typeof(RectTransform)) { layer=parent.gameObject.layer };
        Undo.RegisterCreatedObjectUndo(go,"Author printed Classico layer");
        var r=(RectTransform)go.transform;
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.anchoredPosition=new Vector2(x,y); r.sizeDelta=new Vector2(w,h);
        return r;
    }
}
#endif