using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Rendering responsibility of ScratchSkillTreeUI.
public sealed partial class ScratchSkillTreeUI
{
    public void Refresh()
    {
        if (skills == null || economy == null || game == null) return;
        int chapter = ScratchRadialProgression.UnlockedChapter(game, skills);
        if (nucleusLabel != null)
            ScratchLocalization.Set(nucleusLabel, "NUCLEO\nLV " + chapter +
                "\n" + ScratchRadialProgression.ChapterNames[chapter - 1]);
        purchasableIds.Clear();
        foreach (ScratchSkillCatalogV2.Entry e in ScratchSkillCatalogV2.All)
            if (skills.CanPurchase(e.id)) purchasableIds.Add(e.id);
        purchasableIds.Sort(ComparePurchasable);
        if (availableFocusIndex >= purchasableIds.Count)
            availableFocusIndex = -1;

        if (pageLabel != null)
        {
            ScratchLocalization.Set(pageLabel, purchasableIds.Count == 1 ? "1 POTENZIAMENTO ACQUISTABILE" : purchasableIds.Count + " POTENZIAMENTI ACQUISTABILI");
            if (availableJumpButton != null)
                availableJumpButton.interactable = purchasableIds.Count > 0;
        }

        if (authoredMapNodes != null)
        {
            foreach (ScratchHoldToBuy control in authoredMapNodes)
            {
                ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(control.StableSkillId);
                if (entry == null) continue;
                int branch = BranchOf(entry.id);
                int level = skills.GetLevel(entry.id);
                bool unavailable = ScratchSkillTree.DemoEdition && !entry.demoEligible;
                var status = skills.GetPurchaseStatus(entry.id);
                bool locked = status == ScratchPurchaseStatus.MilestoneLocked ||
                    status == ScratchPurchaseStatus.PrerequisiteLocked;
                bool canBuy = status == ScratchPurchaseStatus.Available;
                string chapterBadge = status == ScratchPurchaseStatus.MilestoneLocked &&
                    entry.chapter > chapter ? "CAPITOLO " + entry.chapter : null;
                bool completed = level >= entry.maxLevel;
                ScratchSkillMapNodeView.Render(control, entry, branch, BranchColors[branch],
                    level, unavailable, locked, canBuy, completed,
                    status, skills.GetPrice(entry.id), chapterBadge);
            }
        }
        if (navigation != null)
        {
            var map = navigation.transform.Find("RadialMapContent");
            if (map == null && navigation.transform.childCount > 0) map = navigation.transform.GetChild(0);
            if (map != null)
                for (int b = 0; b < 4; b++)
                {
                    int total = 0, unlocked = 0;
                    foreach (var e in ScratchSkillCatalogV2.All)
                        if (e.demoEligible && BranchOf(e.id) == b)
                        { total++; if (skills.GetLevel(e.id) > 0) unlocked++; }
                    var header = map.Find("BranchHeader_" + b)?.GetComponent<TMP_Text>();
                    string[] names = { "SCRATCH POWER", "TICKET MASTERY", ScratchSkillCatalogV2.BranchNames[2], ScratchSkillCatalogV2.BranchNames[3] };
                    if (header != null) ScratchLocalization.Set(header, names[b]);
                    // Slots are scene-authored; only the earned-state tint changes.
                    for (int i = 0; i < total; i++)
                    {
                        var pip = map.Find("BranchPip_" + b + "_" + i)?.GetComponent<Image>();
                        if (pip != null)
                            pip.color = i < unlocked ? new Color32(234,194,92,255) : new Color32(77,110,94,255);
                    }
                }
        }
        if (selectedTitle != null && selectedTitle.transform.parent != null)
        {
            var root = selectedTitle.transform.parent.parent;
            if (root != null)
            {
                var chapterText = root.Find("SkillChapter")?.GetComponent<TMP_Text>();
                var balance = root.Find("ShopWallet")?.GetComponent<TMP_Text>();
                if (chapterText != null) ScratchLocalization.Set(chapterText, "CAPITOLO " + chapter.ToString("D2"));
                if (balance != null) ScratchLocalization.Set(balance, economy.Coins.ToString("N0"));
            }
        }
        DrawDetails();
    }
}
