using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Details responsibility of ScratchSkillTreeUI.
public sealed partial class ScratchSkillTreeUI
{
    private string SkillStatus(ScratchSkillCatalogV2.Entry entry)
    {
        switch (skills.GetPurchaseStatus(entry.id))
        {
            case ScratchPurchaseStatus.FullGameOnly:
                return "GIOCO COMPLETO · Non acquistabile";
            case ScratchPurchaseStatus.NotImplemented:
                return "BLOCCATO · Effetto non disponibile";
            case ScratchPurchaseStatus.MaxLevel:
                return "COMPLETATO · LIVELLO MASSIMO";
            case ScratchPurchaseStatus.MilestoneLocked:
                return "BLOCCATO · " + ScratchRadialProgression.SkillGoal(entry.id, game, skills);
            case ScratchPurchaseStatus.PrerequisiteLocked:
                return "BLOCCATO · Requisiti non soddisfatti";
            case ScratchPurchaseStatus.InsufficientCoins:
                return "SALDO BASSO · Mancano " + Mathf.Max(0, skills.GetPrice(entry.id) - economy.Coins).ToString("N0") + " monete";
            case ScratchPurchaseStatus.Available:
                return "ACQUISTABILE";
            default:
                return "BLOCCATO";
        }
    }

    private void DrawDetails()
    {
        if (skills == null || economy == null || game == null ||
            selectedTitle == null || selectedDescription == null || statusLabel == null)
            return;
        ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(hoveredId);
        if (entry == null)
        {
            int chapter = ScratchRadialProgression.UnlockedChapter(game, skills);
            selectedTitle.text = "CAPITOLO " + chapter +
                " · " + ScratchRadialProgression.ChapterNames[chapter - 1];
            selectedDescription.text =
                "Scegli un potenziamento per scoprire gli effetti e le abilità richieste.\n\nTAB: prossimo acquisto.";
            if (purchasableIds.Count > 0)
            {
                string nextId = purchasableIds[0];
                ScratchSkillCatalogV2.Entry next = ScratchSkillCatalogV2.Find(nextId);
                statusLabel.text = "<b>ACQUISTABILI: " + purchasableIds.Count + "</b>" +
                    "\nProssimo: " + next.title +
                    " · " + skills.GetPrice(nextId).ToString("N0") + " MONETE";
                statusLabel.color = ScratchSkillMapNodeView.StatusColor(ScratchPurchaseStatus.Available);
            }
            else
            {
                statusLabel.text = "NESSUN ACQUISTO ORA · " +
                    ScratchRadialProgression.NextGoal(game, skills);
                statusLabel.color = new Color(1f, 0.79f, 0.38f);
            }
        }
        else
        {
            int level = skills.GetLevel(entry.id);
            selectedTitle.text = "<b>" + entry.title + "</b>\n<size=80%>" + (level > 0 ? "<color=#A6D6AE>PRESO " : "Livello ") + level + " / " + entry.maxLevel + (level > 0 ? "</color>" : "") + "</size>";
            string requirements = AllPrerequisites(entry);
            selectedDescription.text = "<color=#E9C879><b>COSA FA</b></color>\n" + CompactDescription(entry) + "\n\n<color=#E9C879><b>REQUISITI</b></color>\n" + (string.IsNullOrWhiteSpace(requirements) ? "Nessuno" : requirements);
            string stateText = SkillStatus(entry);
            int separator = stateText.IndexOf(" · ", StringComparison.Ordinal);
            statusLabel.text = separator < 0 ? "<b>" + stateText + "</b>" :
                "<b>" + stateText.Substring(0, separator) + "</b>\n<size=85%>" + stateText.Substring(separator + 3) + "</size>";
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
        if (nextLevel != null)
            nextLevel.text = entry == null ? "<size=75%>SCEGLI IL TUO PERCORSO</size>\n<b>Scopri il prossimo miglioramento</b>" : skills.GetLevel(entry.id) >= entry.maxLevel ?
                "LIVELLO MASSIMO" : "<size=70%><color=#E9C879>DOPO IL POTENZIAMENTO</color></size>\n<b>" + NextEffect(entry.id, skills.GetLevel(entry.id)) + "</b>";
        if (cost != null)
            cost.text = entry != null && entry.demoEligible && skills.GetLevel(entry.id) < entry.maxLevel ?
                "SALDO: " + economy.Coins.ToString("N0") + " MONETE" : "";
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
            purchaseButton.interactable = buy;
            if (purchaseButton.targetGraphic != null)
                purchaseButton.targetGraphic.color = Color.white; // Authored SpriteSwap conveys availability.
        }
        if (purchaseLabel != null)
        {
            purchaseLabel.text = entry == null ? "SELEZIONA" : buy ? "ACQUISTA · " + skills.GetPrice(entry.id).ToString("N0") + " MONETE" :
                ScratchSkillMapNodeView.StatusText(skills.GetPurchaseStatus(entry.id));
            purchaseLabel.color = buy ? new Color32(46,34,20,255) : new Color32(249,239,216,255);
        }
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
                string color = met ? "#B1D8A8" : "#F0B57D";
                lines.Add("<color=" + color + ">" + source.title + " · Lv " + owned + "/" + required + (met ? " OK" : " MANCA") + "</color>");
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
