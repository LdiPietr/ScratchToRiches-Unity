using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ScratchVintageGameplayHUD
{
    [SerializeField] private TMP_Text abilityTitle, abilityTooltip;
    [SerializeField] private Image[] abilityIcons;
    [SerializeField] private TMP_Text[] abilityStatuses, abilityCounters;
    [SerializeField] private Sprite[] abilityArt;

    private bool HasAbilityHud => abilityTitle != null && abilityTooltip != null &&
        abilityIcons != null && abilityStatuses != null && abilityArt != null &&
        abilityCounters != null && abilityCounters.Length == 4 && abilityIcons.Length == 4 && abilityStatuses.Length == 4 && abilityArt.Length == 3;

    // Authored slots only. No Instantiate, AddComponent, or runtime layout construction.
    private void RefreshActiveAbilities()
    {
        if (!HasAbilityHud) return;
        bool live = game.TicketActive && flow.ShowingTicketHud && !flow.ShowingResult;
        bool fanUnlocked = live && skills.IntEffect(SkillStat.Fan) > 0;
        bool hawkUnlocked = live && game.InspectionUnlocked;
        bool titanUnlocked = live && skills.TitanUnlocked;
        int slot = 0;
        string hint = "";
        if (live)
        {
            if (hawkUnlocked)
                RenderAbility(1, "Falco", (game.InspectionUsedThisTicket ? "0/1" : "1/1"),
                    !game.InspectionUsedThisTicket, "Occhio di falco — rivela un simbolo · Destro / Ctrl+clic", ref hint);
            if (fanUnlocked)
            {
                bool fan = matchCells != null && matchCells.FanModeEnabled;
                RenderAbility(0, "Ventaglio", (fan ? "ON" : "OFF"), fan,
                    "Super pennello — tre tracce convergenti · F: ON/OFF", ref hint);
            }
            if (titanUnlocked)
                RenderAbility(2, "Titan", skills.TitanCharges + "/" + skills.TitanCapacity, skills.TitanCharges > 0,
                    "Colpo titanico — grattata potenziata · Shift + gratta", ref hint);
        }
        for (int i = 0; i < abilityIcons.Length; i++)
        {
            if ((i == 0 && fanUnlocked) || (i == 1 && hawkUnlocked) || (i == 2 && titanUnlocked)) { slot++; continue; }
            if (abilityIcons[i] != null) Visible(abilityIcons[i].gameObject, false);
            if (abilityStatuses[i] != null) Visible(abilityStatuses[i].gameObject, false);
            if (abilityCounters[i] != null) Visible(abilityCounters[i].transform.parent.gameObject, false);
        }
        Visible(abilityTitle.gameObject, slot > 0);
        Visible(abilityTooltip.gameObject, false);
        if (live) Set(helpSecondary, hint.Length > 0 ? hint : game.TicketVoided ? "Biglietto di prova: nessun premio" : "Tieni premuto e trascina");
    }

    private void RenderAbility(int slot, string name, string status, bool availableNow, string detail, ref string hint)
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
        Set(label, name);
        var counter = abilityCounters[slot];
        if (counter != null)
        {
            Visible(counter.transform.parent.gameObject, true);
            counter.color = availableNow ? Cream : Muted;
            Set(counter, status);
        }
        Vector2 pointer = Input.mousePosition;
        if (RectTransformUtility.RectangleContainsScreenPoint(icon.rectTransform, pointer, null) ||
            RectTransformUtility.RectangleContainsScreenPoint(label.rectTransform, pointer, null))
            hint = detail;
    }
}
