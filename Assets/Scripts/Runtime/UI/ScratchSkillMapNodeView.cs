using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Scene node view adapter: appearance only, not purchase authority.</summary>
internal static class ScratchSkillMapNodeView
{
    public static void Render(ScratchHoldToBuy control, ScratchSkillCatalogV2.Entry entry,
        int branch, Color branchColor, int level, bool unavailable, bool locked,
        bool canBuy, bool completed, ScratchPurchaseStatus status, int price, string chapterBadge)
    {
        Color tint;
        switch (status)
        {
            case ScratchPurchaseStatus.Available: tint = new Color32(57,72,48,255); break;
            case ScratchPurchaseStatus.InsufficientCoins: tint = new Color32(62,45,31,255); break;
            case ScratchPurchaseStatus.MaxLevel: tint = new Color32(36,77,53,255); break;
            default: tint = new Color32(27,42,36,255); break;
        }
        Image backdrop = control.GetComponent<Image>();
        if (backdrop != null) backdrop.color = tint;
        var border = control.transform.Find("StateBorder")?.GetComponent<Image>();
        var face = control.transform.Find("CardFace")?.GetComponent<Image>();
        if (border != null) border.color = StatusColor(status);
        if (face != null) face.color = tint;
        // All structural graphics are authored in the scene.
        Transform iconTransform = control.transform.Find("Icon");
        if (iconTransform != null)
        {
            Image icon = iconTransform.GetComponent<Image>();
            if (icon != null)
            {
                icon.color = unavailable ? new Color(1, 1, 1, .40f)
                    : locked ? new Color(1, 1, 1, .72f)
                    : Color.white;
            }
        }
        TMP_Text smallLabel = control.GetComponentInChildren<TMP_Text>(true);
        var compact = control.transform.Find("CompactState");
        if ((branch >= 0 && branch <= 3) && entry.demoEligible && compact != null)
        {
            var stateLabel = compact.GetComponent<TMP_Text>();
            ScratchLocalization.Set(stateLabel, "<b>" + (chapterBadge ?? StatusText(status)) + "</b>");
            stateLabel.color = StatusColor(status);
            for (int i = 0; i < entry.maxLevel; i++)
            {
                var pip = control.transform.Find("CompactLevel" + i)?.GetComponent<Image>();
                if (pip != null) pip.color = i < level ? new Color32(234,194,92,255) : new Color32(100,125,111,255);
            }
            return;
        }
        if (smallLabel != null)
        {
            string state = chapterBadge ?? StatusText(status);
            if (status == ScratchPurchaseStatus.Available ||
                status == ScratchPurchaseStatus.InsufficientCoins)
                state += "</b></color>\n<color=#F9EFD8><b>" + price.ToString("N0") + " monete";
            string stateColor = status == ScratchPurchaseStatus.MilestoneLocked || status == ScratchPurchaseStatus.PrerequisiteLocked
                ? "ABBDB2" : ColorUtility.ToHtmlStringRGB(StatusColor(status));
            int required = 0;
            foreach (string raw in (entry.prerequisites ?? "").Split(';'))
                if (!string.IsNullOrEmpty(raw)) required++;
            string ownership = level > 0 ? "<color=#A6D6AE>PRESO " + level + "/" + entry.maxLevel + "</color>" :
                "LV 0/" + entry.maxLevel;
            ScratchLocalization.Set(smallLabel, "<b>" + entry.title + "</b>\n<size=85%>" + ownership +
                "\n<color=#" + stateColor + ">" + "<b>" + state + "</b></color></size>" +
                (required == 0 || completed ? "" : "\n<size=75%><color=#B9CFD9>" +
                    required + (required == 1 ? " requisito" : " requisiti") + "</color></size>"));
            smallLabel.color = unavailable ? new Color(.74f,.79f,.75f) : new Color(.98f,.94f,.85f);
            smallLabel.fontStyle = FontStyles.Normal;
        }
    }
    internal static Color32 StatusColor(ScratchPurchaseStatus status)
    {
        switch (status)
        {
            case ScratchPurchaseStatus.Available: return new Color32(234,194,92,255);
            case ScratchPurchaseStatus.InsufficientCoins: return new Color32(236,151,83,255);
            case ScratchPurchaseStatus.MaxLevel: return new Color32(142,212,157,255);
            default: return new Color32(135,151,142,255);
        }
    }

    internal static string StatusText(ScratchPurchaseStatus status)
    {
        switch (status)
        {
            case ScratchPurchaseStatus.Available: return "ACQUISTABILE";
            case ScratchPurchaseStatus.InsufficientCoins: return "SALDO BASSO";
            case ScratchPurchaseStatus.MaxLevel: return "COMPLETATO";
            case ScratchPurchaseStatus.FullGameOnly: return "GIOCO COMPLETO";
            default: return "BLOCCATO";
        }
    }

}
