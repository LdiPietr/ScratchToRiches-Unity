using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Details responsibility of ScratchSkillTreeUI.
public sealed partial class ScratchSkillTreeUI
{
    private void DrawDetails()
    {
        if (skills == null || economy == null || game == null ||
            selectedTitle == null || selectedDescription == null || statusLabel == null)
            return;
        ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(hoveredId);
        if (entry == null)
        {
            int chapter = ScratchRadialProgression.UnlockedChapter(game, skills);
            selectedTitle.text = "<b>" + ScratchRadialProgression.ChapterNames[chapter - 1] + "</b>";
            selectedDescription.text = "<b>" + ScratchRadialProgression.NextGoal(game, skills) + "</b>";
            if (purchasableIds.Count > 0)
            {
                statusLabel.text = "<size=180%><b>" + purchasableIds.Count + "</b></size>\n<size=85%>Abilità acquistabili</size>";
                statusLabel.color = new Color32(177,216,168,255);
            }
            else
            {
                statusLabel.text = "<color=#B9C9BF>Continua a giocare</color>";
                statusLabel.color = new Color(1f, 0.79f, 0.38f);
            }
        }
        else
        {
            int level = skills.GetLevel(entry.id);
            selectedTitle.text = "<b>" + entry.title + "</b>";
            selectedDescription.text = CompactDescription(entry);
            var state = skills.GetPurchaseStatus(entry.id);
            statusLabel.text = state == ScratchPurchaseStatus.PrerequisiteLocked ? AllPrerequisites(entry) :
                state == ScratchPurchaseStatus.MilestoneLocked ? ScratchRadialProgression.SkillGoal(entry.id, game, skills) :
                state == ScratchPurchaseStatus.FullGameOnly ? "Nel gioco completo" :
                state == ScratchPurchaseStatus.NotImplemented ? "In arrivo" : "";
        }
        statusLabel.fontStyle = FontStyles.Normal;
        if (entry != null)
        {
            var status = skills.GetPurchaseStatus(entry.id);
            statusLabel.color = ScratchSkillMapNodeView.StatusColor(status);
        }
        var panel = selectedTitle.transform.parent;
        var skillIcon = panel.Find("SelectedSkillIcon")?.GetComponent<Image>();
        var nextLevel = panel.Find("SkillNextLevel")?.GetComponent<TMP_Text>();
        var cost = panel.Find("SkillCost")?.GetComponent<TMP_Text>();
        if (skillIcon != null)
        {
            skillIcon.enabled = entry != null;
            if (entry != null && byId.TryGetValue(entry.id, out var selectedNode))
                skillIcon.sprite = selectedNode.transform.Find("Icon")?.GetComponent<Image>()?.sprite;
        }
        var heading = panel.Find("DetailsHeading")?.GetComponent<TMP_Text>();
        if (heading != null)
        {
            heading.text = entry == null ? "CAPITOLO " + ScratchRadialProgression.UnlockedChapter(game, skills) : "";
            heading.color = new Color32(166,191,177,255);
        }
        var stateForVisuals = entry == null ? ScratchPurchaseStatus.Missing : skills.GetPurchaseStatus(entry.id);
        int owned = entry == null ? 0 : skills.GetLevel(entry.id);
        int price = entry == null ? 0 : skills.GetPrice(entry.id);
        bool poor = stateForVisuals == ScratchPurchaseStatus.InsufficientCoins;
        bool locked = stateForVisuals == ScratchPurchaseStatus.PrerequisiteLocked || stateForVisuals == ScratchPurchaseStatus.MilestoneLocked;
        bool done = stateForVisuals == ScratchPurchaseStatus.MaxLevel;
        if (nextLevel != null)
        {
            string effect = entry == null ? "PROSSIMO TRAGUARDO" : NextEffect(entry.id, done ? Mathf.Max(0, owned - 1) : owned);
            if (done && effect.StartsWith("Sblocca ", StringComparison.Ordinal)) effect = effect.Substring(8);
            int arrow = effect.IndexOf(" > ", StringComparison.Ordinal);
            if (done && arrow >= 0) { effect = effect.Substring(arrow + 3); arrow = -1; }
            nextLevel.text = arrow < 0 ? "<color=#E9C879><b>" + effect + "</b></color>" :
                "<color=#B9C9BF>" + effect.Substring(0, arrow) + "</color>  >  <color=#E9C879><b>" + effect.Substring(arrow + 3) + "</b></color>";
        }
        if (cost != null)
            cost.text = poor ? economy.Coins.ToString("N0") + " / " + price.ToString("N0") : "";
        for (int i = 0; i < 5; i++)
        {
            var pip = panel.Find("SkillLevelPip" + i)?.GetComponent<Image>();
            if (pip == null) continue;
            bool show = entry != null && i < entry.maxLevel;
            pip.gameObject.SetActive(show);
            if (show) pip.rectTransform.anchoredPosition = new Vector2(675 + (i - (entry.maxLevel - 1) * .5f) * 23f, 140);
            pip.color = i < owned ? new Color32(234,194,92,255) :
                i == owned && stateForVisuals == ScratchPurchaseStatus.Available ? new Color32(126,159,134,255) : new Color32(64,99,82,255);
        }
        SetDetailVisible(panel, "SkillFundsTrack", poor);
        SetDetailVisible(panel, "SkillFundsFill", poor);
        var fill = panel.Find("SkillFundsFill") as RectTransform;
        if (fill != null && poor)
        {
            float width = 250f * Mathf.Clamp01((float)economy.Coins / Mathf.Max(1, price));
            fill.sizeDelta = new Vector2(width, 6);
            fill.anchoredPosition = new Vector2(550 + width * .5f, -199);
        }
        SetDetailVisible(panel, "DetailBranchAccent", entry != null);
        var accent = panel.Find("DetailBranchAccent")?.GetComponent<Image>();
        if (accent != null && entry != null) accent.color = BranchColors[BranchOf(entry.id)];
        SetDetailVisible(panel, "DetailNextEffectPlate", entry != null);
        SetDetailVisible(panel, "DetailStatusPlate", true);
        SetDetailVisible(panel, "SkillOverviewHint", entry == null);
        statusLabel.rectTransform.anchoredPosition = new Vector2(entry == null ? 675 : 690, -134);
        var goal = System.Text.RegularExpressions.Regex.Match(entry == null ? selectedDescription.text : "", @"\((\d+)\s*/\s*(\d+)\)");
        bool goalVisible = entry == null && goal.Success;
        SetDetailVisible(panel, "SkillGoalTrack", goalVisible);
        SetDetailVisible(panel, "SkillGoalFill", goalVisible);
        var goalFill = panel.Find("SkillGoalFill") as RectTransform;
        if (goalVisible && goalFill != null && int.TryParse(goal.Groups[1].Value, out int goalDone) && int.TryParse(goal.Groups[2].Value, out int goalTotal))
        {
            float width = 320f * Mathf.Clamp01((float)goalDone / Mathf.Max(1, goalTotal));
            goalFill.sizeDelta = new Vector2(width, 8);
            goalFill.anchoredPosition = new Vector2(515 + width * .5f, -76);
        }
        bool showLock = locked || poor || stateForVisuals == ScratchPurchaseStatus.Available;
        SetDetailVisible(panel, "SkillOpenLock", showLock);
        var lockRoot = panel.Find("SkillOpenLock");
        if (showLock && lockRoot != null)
        {
            SetDetailVisible(lockRoot, "ShackleRight", !locked);
            SetDetailVisible(lockRoot, "ShackleClosed", locked);
            foreach (var graphic in lockRoot.GetComponentsInChildren<Image>(true))
                graphic.color = locked ? new Color32(234,194,92,255) : new Color32(177,216,168,255);
        }
        if (entry != null)
        {
            if (locked) { statusLabel.text = "<color=#E9C879>" + statusLabel.text + "</color>"; statusLabel.color = new Color32(249,239,216,255); }
            else if (done) { statusLabel.text = "Livello massimo raggiunto"; statusLabel.color = new Color32(177,216,168,255); }
            else if (poor) { statusLabel.text = "<color=#B1D8A8>Requisiti soddisfatti</color>\nMancano " + Mathf.Max(0, price - economy.Coins).ToString("N0") + " monete"; }
            else if (stateForVisuals == ScratchPurchaseStatus.Available) { statusLabel.text = "Requisiti soddisfatti"; statusLabel.color = new Color32(177,216,168,255); }
        }
        SetDetailVisible(panel, "SkillCompleteCheck", done);
        var requirementIcon = panel.Find("SkillRequirementIcon")?.GetComponent<Image>();
        if (requirementIcon != null)
        {
            requirementIcon.gameObject.SetActive(false);
            if (entry != null && stateForVisuals == ScratchPurchaseStatus.PrerequisiteLocked)
                foreach (string raw in (entry.prerequisites ?? "").Split(';'))
                {
                    var p = raw.Split(':');
                    if (p.Length != 2 || !int.TryParse(p[1], out int required) || skills.GetLevel(p[0]) >= required) continue;
                    if (byId.TryGetValue(p[0], out var sourceNode))
                    {
                        requirementIcon.sprite = sourceNode.transform.Find("Icon")?.GetComponent<Image>()?.sprite;
                        requirementIcon.gameObject.SetActive(false);
                    }
                    break;
                }
        }
        if (authoredMapNodes != null)
            foreach (var node in authoredMapNodes)
            {
                bool selected = entry != null && node.StableSkillId == entry.id;
                var ring = node.transform.Find("SelectionBorder");
                var face = node.transform.Find("SelectionFace");
                if (ring != null)
                {
                    bool prerequisite = entry != null && IsPrerequisite(entry, node.StableSkillId);
                    ring.gameObject.SetActive(selected || prerequisite);
                    var image = ring.GetComponent<Image>();
                    if (image != null) image.color = prerequisite ? new Color32(124,203,225,255) : new Color32(249,239,216,255);
                }
                if (face != null)
                {
                    bool prerequisite = entry != null && IsPrerequisite(entry, node.StableSkillId);
                    face.gameObject.SetActive(selected || prerequisite);
                    var image = face.GetComponent<Image>();
                    var original = node.transform.Find("CardFace")?.GetComponent<Image>();
                    if (image != null && original != null) image.color = original.color;
                }
            }
        bool buy = entry != null && skills.CanPurchase(entry.id);
        if (purchaseButton != null)
        {
            purchaseButton.gameObject.SetActive(entry != null && !done);
            purchaseButton.interactable = buy;
            if (purchaseButton.targetGraphic != null)
                purchaseButton.targetGraphic.color = Color.white; // Authored SpriteSwap conveys availability.
        }
        if (purchaseLabel != null)
        {
            purchaseLabel.text = entry == null ? "SELEZIONA" : buy || poor ? "POTENZIA · " + price.ToString("N0") :
                done ? "COMPLETATO" : locked ? "DA SBLOCCARE" : ScratchSkillMapNodeView.StatusText(stateForVisuals);
            purchaseLabel.color = buy ? new Color32(46,34,20,255) : new Color32(249,239,216,255);
        }
    }
    private static void SetDetailVisible(Transform panel, string name, bool visible)
    {
        var child = panel.Find(name);
        if (child != null) child.gameObject.SetActive(visible);
    }

    private static bool IsPrerequisite(ScratchSkillCatalogV2.Entry entry, string id)
    {
        foreach (string raw in (entry.prerequisites ?? "").Split(';'))
            if (raw.Split(':')[0] == id) return true;
        return false;
    }

    private string AllPrerequisites(ScratchSkillCatalogV2.Entry entry)
    {
        var lines = new List<string>();
        foreach (string raw in (entry.prerequisites ?? "").Split(';'))
        {
            var parts = raw.Split(':');
            if (parts.Length != 2) continue;
            var source = ScratchSkillCatalogV2.Find(parts[0]);
            if (source != null && int.TryParse(parts[1], out int required))
            {
                int owned = skills.GetLevel(source.id);
                bool met = owned >= required;
                string color = met ? "#B1D8A8" : "#F9EFD8";
                lines.Add("<color=" + color + ">" + source.title + " · Lv " + owned + "/" + required + "</color>");
            }
        }
        return string.Join("\n", lines);
    }

    // Presentation-only summaries. The catalog remains the purchase authority.
    private static string CompactDescription(ScratchSkillCatalogV2.Entry entry)
    {
        switch (entry.id)
        {
            case "G03": return "Una traccia parallela a 12 px. Al livello 2, due tracce extra.";
            case "G04": return "Tre tracce a ventaglio durante la grattata. F: attiva/disattiva.";
            case "G07": return "Passa tra caselle selezionate senza interrompere il gesto. Limite invariato.";
            case "G08": return "1 carica all'acquisto, poi ogni 5 caselle. SHIFT + gratta: raggio x2,5 e 3 tracce extra. Solo manuale.";
            case "C03": return "Fortunato 4x4: costo 10, premio base 50. Scelte regolate da Scelta bonus.";
            case "C05": return "Dorato 5x5: costo 25, premio base 110. Scelte regolate da Scelta bonus.";
            case "C06": return "Destro/CTRL+clic: scopri un simbolo coperto una volta per biglietto. Mantieni le 3 anteprime, senza consumare scelte.";
            case "C11": return "+1 casella grattabile per livello: da 3 a 5, su tutti i biglietti.";
            case "E05": return "Se perdi: 3 monete per livello + 20% del costo, arrotondato in alto.";
            case "F04": return "Primi 8 Dorati: jolly certo e anteprima gratuita. Poi 10% per biglietto. Vale solo se grattato.";
            default: return entry.description;
        }
    }

    private static string NextEffect(string id, int lv)
    {
        switch (id)
        {
            case "G01": return "+" + (lv * 2) + " > +" + ((lv + 1) * 2) + " px raggio";
            case "G02": return "+" + (lv * 4) + " > +" + ((lv + 1) * 4) + " px iniziali";
            case "G03": return lv + " > " + (lv + 1) + " tracce extra";
            case "G04": return "Sblocca ventaglio a 3 tracce";
            case "G05": return "+" + (lv * 3) + " > +" + ((lv + 1) * 3) + " px prima casella";
            case "G06": return (85 - lv * 5) + "% > " + (80 - lv * 5) + "% soglia";
            case "G07": return "Trascinamento tra caselle selezionate";
            case "G08": return "Raggio x2,5 e 3 tracce extra";
            case "C01": return "0 > 1 anteprima";
            case "C02": return "1 > 2 anteprime";
            case "C03": return "Sblocca Fortunato 4x4";
            case "C04": return "2 > 3 anteprime";
            case "C05": return "Sblocca Dorato 5x5";
            case "C06": return "1 anteprima a scelta per biglietto";
            case "C11": return (3 + lv) + " > " + (4 + lv) + " caselle grattabili";
            case "E01": return "+" + (lv * 2) + " > +" + ((lv + 1) * 2) + " monete base";
            case "E02": return "+" + (lv * 10) + "% > +" + ((lv + 1) * 10) + "% coppia";
            case "E03": return "+" + (lv * 15) + "% > +" + ((lv + 1) * 15) + "% tris";
            case "E04": return "+" + (lv * 20) + "% > +" + ((lv + 1) * 20) + "% poker/cinquina";
            case "E05": return "+" + (lv * 3) + " > +" + ((lv + 1) * 3) + " monete rimborso";
            case "E06": return "+5% per vincita consecutiva";
            case "F01": return "Peso favorito 1 > 1,15";
            case "F02": return "Peso favorito 1,15 > 1,35";
            case "F03": return "Peso favorito 1,35 > 1,60";
            case "F04": return "8 Dorato con jolly garantito";
            default: return "Disponibile nel gioco completo";
        }
    }
}
