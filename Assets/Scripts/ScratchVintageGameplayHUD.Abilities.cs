using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ScratchVintageGameplayHUD
{
    [SerializeField] private TMP_Text abilityTitle, abilityTooltip;
    [SerializeField] private Image[] abilityIcons;
    [SerializeField] private TMP_Text[] abilityStatuses;
    [SerializeField] private Sprite[] abilityArt;

    private bool HasAbilityHud => abilityTitle != null && abilityTooltip != null &&
        abilityIcons != null && abilityStatuses != null && abilityArt != null &&
        abilityIcons.Length == 4 && abilityStatuses.Length == 4 && abilityArt.Length == 3;

    // Authored slots only. No Instantiate, AddComponent, or runtime layout construction.
    private void RefreshActiveAbilities()
    {
        if (!HasAbilityHud) return;
        bool live = game.TicketActive && flow.ShowingTicketHud && !flow.ShowingResult;
        bool fanUnlocked = live && skills.GetLevel("G04") > 0;
        bool hawkUnlocked = live && skills.GetLevel("C06") > 0;
        bool titanUnlocked = live && skills.GetLevel("G08") > 0;
        int slot = 0;
        string hint = "";
        if (live)
        {
            if (hawkUnlocked)
                RenderAbility(1, 0, "Falco " + (game.InspectionUsedThisTicket ? "0/1" : "1/1"),
                    !game.InspectionUsedThisTicket, "Destro / Ctrl+clic: ispeziona", ref hint);
            if (fanUnlocked)
            {
                bool fan = matchCells != null && matchCells.FanModeEnabled;
                RenderAbility(0, 1, "Ventaglio " + (fan ? "ON" : "OFF"), fan,
                    "F: attiva / disattiva ventaglio", ref hint);
            }
            if (titanUnlocked)
                RenderAbility(2, 2, "Titan " + skills.TitanCharges + "/3", skills.TitanCharges > 0,
                    "Shift + gratta: colpo titanico", ref hint);
        }
        for (int i = 0; i < abilityIcons.Length; i++)
        {
            if ((i == 0 && fanUnlocked) || (i == 1 && hawkUnlocked) || (i == 2 && titanUnlocked)) { slot++; continue; }
            if (abilityIcons[i] != null) Visible(abilityIcons[i].gameObject, false);
            if (abilityStatuses[i] != null) Visible(abilityStatuses[i].gameObject, false);
        }
        Visible(abilityTitle.gameObject, slot > 0);
        Visible(abilityTooltip.gameObject, hint.Length > 0);
        Set(abilityTooltip, hint);
    }

    private void RenderAbility(int slot, int art, string status, bool availableNow, string detail, ref string hint)
    {
        if (slot >= abilityIcons.Length) return;
        Image icon = abilityIcons[slot];
        TMP_Text label = abilityStatuses[slot];
        if (icon == null || label == null) return;
        Visible(icon.gameObject, true);
        Visible(label.gameObject, true);
        // Sprite is assigned in the scene, never replaced at runtime.
        icon.color = availableNow ? Color.white : new Color(1f, 1f, 1f, .38f);
        label.color = availableNow ? Cream : Muted;
        Set(label, status);
        Vector2 pointer = Input.mousePosition;
        if (RectTransformUtility.RectangleContainsScreenPoint(icon.rectTransform, pointer, null) ||
            RectTransformUtility.RectangleContainsScreenPoint(label.rectTransform, pointer, null))
            hint = detail;
    }
}
