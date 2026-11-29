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
        Color tint = unavailable ? new Color(.12f,.19f,.17f) :
            completed ? new Color(.23f,.36f,.27f) :
            canBuy ? Color.Lerp(new Color(.20f,.29f,.23f), branchColor, .18f) :
            locked ? new Color(.16f,.24f,.21f) : new Color(.22f,.31f,.25f);
        Image backdrop = control.GetComponent<Image>();
        if (backdrop != null)
            backdrop.color = tint;
        var border = control.transform.Find("StateBorder")?.GetComponent<Image>();
        var face = control.transform.Find("CardFace")?.GetComponent<Image>();
        if (border != null) border.color = canBuy ? new Color(.91f,.73f,.35f) :
            completed ? new Color(.49f,.73f,.50f) : unavailable ? Color.Lerp(branchColor, tint, .80f) : Color.Lerp(branchColor, tint, .38f);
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
                icon.color = unavailable ? new Color(1, 1, 1, .40f)
                    : locked ? new Color(1, 1, 1, .72f)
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
                case ScratchPurchaseStatus.FullGameOnly: state = "Gioco completo"; break;
                default: state = "Bloccato"; break;
            }
            string stateColor = completed ? "#A9D7A0" : canBuy ? "#F2D28A" : unavailable ? "#A7B5AC" : "#C8D0C5";
            string sources = "";
            foreach (string raw in (entry.prerequisites ?? "").Split(';'))
            {
                if (string.IsNullOrEmpty(raw)) continue;
                sources += (sources.Length == 0 ? "" : " ") + raw.Split(':')[0];
            }
            smallLabel.text = "<b>" + entry.title + "</b>\n<size=80%>" + entry.id + " · LV " + level + "/" + entry.maxLevel +
                "\n<color=" + stateColor + ">" + state + "</color></size>" +
                (sources.Length == 0 ? "" : "\n<size=75%><color=#B9CFD9>Da " + sources + "</color></size>");
            smallLabel.color = unavailable ? new Color(.74f,.79f,.75f) : new Color(.98f,.94f,.85f);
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
