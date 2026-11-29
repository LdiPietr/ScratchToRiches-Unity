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
                return "VERSIONE COMPLETA · VISIBILE, NON ACQUISTABILE";
            case ScratchPurchaseStatus.NotImplemented:
                return "EFFETTO NON ANCORA IMPLEMENTATO";
            case ScratchPurchaseStatus.MaxLevel:
                return "POTENZIAMENTO COMPLETATO";
            case ScratchPurchaseStatus.MilestoneLocked:
                return "BLOCCATO · " + ScratchRadialProgression.SkillGoal(entry.id, game, skills);
            case ScratchPurchaseStatus.PrerequisiteLocked:
                return "BLOCCATO · " + skills.RequirementText(entry.id);
            case ScratchPurchaseStatus.InsufficientCoins:
                return "SERVONO " + skills.GetPrice(entry.id).ToString("N0") +
                    " MONETE · SALDO " + economy.Coins.ToString("N0");
            case ScratchPurchaseStatus.Available:
                return "ACQUISTABILE · COSTO " + skills.GetPrice(entry.id).ToString("N0") +
                    " MONETE";
            default:
                return "ABILITA' NON DISPONIBILE";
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
                "SELEZIONA UN POTENZIAMENTO E CLICCA ACQUISTA. TAB PER TROVARE IL PROSSIMO NODO ACQUISTABILE.";
            if (purchasableIds.Count > 0)
            {
                string nextId = purchasableIds[0];
                ScratchSkillCatalogV2.Entry next = ScratchSkillCatalogV2.Find(nextId);
                statusLabel.text = "ACQUISTABILI: " + purchasableIds.Count +
                    " · PROSSIMO: " + nextId + " " + next.title.ToUpperInvariant() +
                    " · " + skills.GetPrice(nextId).ToString("N0") + " MONETE";
                statusLabel.color = new Color(0.39f, 1f, 0.46f);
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
            selectedTitle.text = entry.title + "\nLivello " + level + " / " + entry.maxLevel;
            selectedDescription.text = "EFFETTO\n" + entry.description + "\n\nREQUISITI\n" + skills.RequirementText(entry.id);
            if (entry.id == "G04") selectedDescription.text += "  [F: VENTAGLIO]";
            if (entry.id == "G08") selectedDescription.text += "  [SHIFT + GRATTA: TITANICO]";
            if (entry.id == "C06") selectedDescription.text += "  [DESTRO/CTRL+CLIC: ISPEZIONA]";
            string selectedStatus = SkillStatus(entry);
            bool selectedBuy = skills.CanPurchase(entry.id);
            // Remind the player of their actual affordable next step EVEN
            // when inspecting a locked or already-completed node.
            if (!selectedBuy && purchasableIds.Count > 0)
            {
                string id = purchasableIds[0];
                statusLabel.text = "ORA PUOI COMPRARE " + id +
                    " (" + skills.GetPrice(id).ToString("N0") +
                    ") · TAB PER TROVARLO  |  " + selectedStatus;
            }
            else
                statusLabel.text = selectedStatus;
            statusLabel.color = selectedBuy || purchasableIds.Count > 0
                ? new Color(0.39f, 1f, 0.46f)
                : skills.GetLevel(entry.id) >= entry.maxLevel
                    ? new Color(0.49f, 0.83f, 1f)
                    : new Color(1f, 0.79f, 0.38f);
        }
        statusLabel.fontStyle = FontStyles.Normal;
        statusLabel.color = new Color(.91f,.80f,.54f);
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
            nextLevel.text = entry == null ? "" : skills.GetLevel(entry.id) >= entry.maxLevel ?
                "LIVELLO MASSIMO" : "PROSSIMO LIVELLO   " + skills.GetLevel(entry.id) + " / " + entry.maxLevel +
                "  >  " + (skills.GetLevel(entry.id) + 1) + " / " + entry.maxLevel;
        if (cost != null)
            cost.text = entry != null && entry.demoEligible && skills.GetLevel(entry.id) < entry.maxLevel ?
                "COSTO   " + skills.GetPrice(entry.id).ToString("N0") + " MONETE" : "";
        if (authoredMapNodes != null)
            foreach (var node in authoredMapNodes)
            {
                bool selected = entry != null && node.StableSkillId == entry.id;
                var ring = node.transform.Find("SelectionBorder");
                var face = node.transform.Find("SelectionFace");
                if (ring != null) ring.gameObject.SetActive(selected);
                if (face != null) face.gameObject.SetActive(selected);
            }
        bool buy = entry != null && skills.CanPurchase(entry.id);
        if (purchaseButton != null)
        {
            purchaseButton.interactable = buy;
            if (purchaseButton.targetGraphic != null)
                purchaseButton.targetGraphic.color = buy ? new Color32(234,194,92,255) : new Color32(54,74,67,255);
        }
        if (purchaseLabel != null)
        {
            purchaseLabel.text = entry == null ? "SELEZIONA" : buy ? "ACQUISTA" :
                skills.GetLevel(entry.id) >= entry.maxLevel ? "COMPLETATO" : "NON DISPONIBILE";
            purchaseLabel.color = buy ? new Color32(30,57,49,255) : new Color32(249,239,216,255);
        }
    }
}
