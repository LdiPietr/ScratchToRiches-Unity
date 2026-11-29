using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Scene node view adapter: appearance only, not purchase authority.</summary>
internal static class ScratchSkillMapNodeView
{
    public static void Render(ScratchHoldToBuy control, ScratchSkillCatalogV2.Entry entry,
        int branch, Color branchColor, int level, bool unavailable, bool locked,
        bool canBuy, bool completed, Sprite[] upgradeSprites)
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
                int ord = 1;
                if (entry.id.Length >= 2)
                    int.TryParse(entry.id.Substring(1), out ord);
                int artIndex = branch == 4 ? 7 :
                    branch * 8 + Mathf.Clamp((ord - 1) % 8, 0, 7);
                if (upgradeSprites != null && artIndex < upgradeSprites.Length)
                    icon.sprite = upgradeSprites[artIndex];
                icon.color = unavailable ? new Color(1, 1, 1, .24f)
                    : locked ? new Color(1, 1, 1, .54f)
                    : Color.white;
            }
        }
        TMP_Text smallLabel = control.GetComponentInChildren<TMP_Text>(true);
        if (smallLabel != null)
        {
            smallLabel.text = entry.title + "\n" + (completed ? "MAX" : locked ? "BLOCCATO" : "LV " + level + "/" + entry.maxLevel);
            smallLabel.color = locked ? new Color(.66f,.73f,.68f) : new Color(.98f,.94f,.80f);
            smallLabel.fontStyle = FontStyles.Normal;
        }
    }
}
