using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Scene node view adapter: appearance only, not purchase authority.</summary>
internal static class ScratchSkillMapNodeView
{
    public static void Render(ScratchHoldToBuy control, ScratchSkillCatalogV2.Entry entry,
        int branch, Color branchColor, int level, bool unavailable, bool locked,
        bool canBuy, bool completed, Sprite[] upgradeSprites, ScratchPurchaseStatus status, int price)
    {
        Color tint = locked || unavailable ? new Color(.15f,.23f,.20f) : new Color(.25f,.37f,.29f);
        Image backdrop = control.GetComponent<Image>();
        if (backdrop != null)
            backdrop.color = tint;
        var border = control.transform.Find("StateBorder")?.GetComponent<Image>();
        var face = control.transform.Find("CardFace")?.GetComponent<Image>();
        if (border != null) border.color = canBuy ? new Color(.91f,.73f,.35f) :
            completed ? new Color(.49f,.73f,.50f) : Color.Lerp(branchColor, tint, .65f);
        if (face != null) face.color = tint;
        // All structural graphics are authored in the scene.
        Transform iconTransform = control.transform.Find("Icon");
        if (iconTransform != null)
        {
            Image icon = iconTransform.GetComponent<Image>();
            if (icon != null)
            {
                int artIndex = ArtIndex(entry.id);
                if (upgradeSprites != null && artIndex >= 0 && artIndex < upgradeSprites.Length)
                    icon.sprite = upgradeSprites[artIndex];
                icon.color = unavailable ? new Color(1, 1, 1, .24f)
                    : locked ? new Color(1, 1, 1, .54f)
                    : Color.white;
            }
        }
        TMP_Text smallLabel = control.GetComponentInChildren<TMP_Text>(true);
        if (smallLabel != null)
        {
            string state;
            switch (status)
            {
                case ScratchPurchaseStatus.MaxLevel: state = "MAX"; break;
                case ScratchPurchaseStatus.MilestoneLocked: state = "Cap. " + ScratchRadialProgression.ChapterOf(entry.id); break;
                case ScratchPurchaseStatus.PrerequisiteLocked: state = "Requisiti"; break;
                case ScratchPurchaseStatus.Available: state = price.ToString("N0") + " monete"; break;
                case ScratchPurchaseStatus.InsufficientCoins: state = price.ToString("N0") + " monete"; break;
                default: state = "Bloccato"; break;
            }
            smallLabel.text = entry.title + "\n<size=85%>LV " + level + "/" + entry.maxLevel + "\n" + state + "</size>";
            smallLabel.color = locked ? new Color(.66f,.73f,.68f) : new Color(.98f,.94f,.80f);
            smallLabel.fontStyle = FontStyles.Normal;
        }
    }
    // Explicit mappings for the demo; no modulo reuse across unrelated skills.
    private static int ArtIndex(string id)
    {
        switch (id)
        {
            case "G01": return 0; case "G02": return 1; case "G03": return 2; case "G04": return 3;
            case "G05": return 4; case "G06": return 5; case "G07": return 3; case "G08": return 7;
            case "C01": return 8; case "C02": return 9; case "C03": return 11; case "C04": return 14;
            case "C05": return 15; case "C06": return 12; case "C11": return 10;
            case "E01": return 16; case "E02": return 17; case "E03": return 18; case "E04": return 19;
            case "E05": return 20; case "E06": return 21;
            default: return -1;
        }
    }
}
