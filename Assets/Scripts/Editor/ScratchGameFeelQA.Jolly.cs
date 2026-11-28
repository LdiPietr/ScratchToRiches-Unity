#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine.UI;

internal static partial class ScratchGameFeelQA
{
    private static bool CheckInspectionPresentation(ScratchCell cell, bool pulsing)
    {
        var so = new SerializedObject(cell);
        var cover = so.FindProperty("scratchImage").objectReferenceValue as RawImage;
        var glow = so.FindProperty("jollyGlow").objectReferenceValue as Image;
        var help = new SerializedObject(hud).FindProperty("abilityCounters").GetArrayElementAtIndex(1).objectReferenceValue as TMP_Text;
        return game.InspectionUsedThisTicket && game.SelectedCount == 0 &&
            game.RevealedCount == 0 && cell.IsPreviewVisible && !cell.IsComplete &&
            cell.RevealedArtwork == null && cover != null && cover.enabled && cover.raycastTarget &&
            UnityEngine.Mathf.Abs(cover.color.a - .60f) < .01f &&
            glow != null && !glow.raycastTarget && glow.gameObject.activeSelf == pulsing &&
            help != null && help.text == "0/1";
    }

    private static bool CheckJollyPresentation(bool revealed, bool matched)
    {
        var jolly = symbols.JollyCell;
        if (jolly == null || jolly.IsComplete != revealed) return false;
        var so = new SerializedObject(hud);
        var icon = so.FindProperty("matchJolly").objectReferenceValue as Image;
        var detail = so.FindProperty("matchMultiplier").objectReferenceValue as TMP_Text;
        var authored = new SerializedObject(symbols).FindProperty("jollyArtwork").objectReferenceValue as UnityEngine.Sprite;
        if (icon == null || detail == null || authored == null || icon.sprite != authored ||
            icon.gameObject.activeInHierarchy != revealed) return false;
        var glow = new SerializedObject(jolly).FindProperty("jollyGlow").objectReferenceValue as Image;
        if (glow == null || glow.sprite == null || glow.raycastTarget || !glow.transform.IsChildOf(jolly.transform)) return false;
        if (!revealed)
            return !glow.gameObject.activeSelf && jolly.RevealedArtwork == null && !detail.text.Contains("Jolly");
        if (jolly.RevealedArtwork != authored || game.CurrentMatch.IsMatch != matched) return false;
        return matched ? detail.text.Contains("+ Jolly") : detail.text == "Jolly in attesa di un simbolo";
    }
}
#endif
