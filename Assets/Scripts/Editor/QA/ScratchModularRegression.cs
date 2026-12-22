#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ScratchModularRegression
{
    [MenuItem("Tools/Scratch to Riches/Test regressione MODULAR")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || ScratchGameFeelPrefs.Active)
            throw new InvalidOperationException("Run the MODULAR regression in Edit Mode with the QA profile closed.");

        CheckAssetEffects();
        CheckPowerSaves();
        int duplicates = 0;
        var candidates = new[] { true, false, false };
        for (int i = 0; i < 210; i++)
            if (ScratchGameManager.PickPreviewIndex(candidates, (i + .5f) / 210f) == 0) duplicates++;
        Require(duplicates == 10, "A repeated preview weighs one tenth of a new symbol");
        Require(ScratchGameManager.PickPreviewIndex(new[] { true, true }, 1f) == 1,
            "All repeated candidates can still fill the preview slots");
        Debug.Log("MODULAR REGRESSION PASS: scratch and ticket effects, rewards, luck, power saves and demo gates.");
    }

    private static void CheckAssetEffects()
    {
        var entries = ScratchSkillCatalogV2.All;
        var owned = new Dictionary<string, int>(StringComparer.Ordinal);
        int Level(string id) => owned.TryGetValue(id, out int level) ? level : 0;
        double Effect(SkillStat stat) => SkillEffectEngine.Evaluate(entries, Level, stat, 0, true);

        Require(Effect(SkillStat.PreviewCount) == 0, "Preview count without skills");
        owned["C01"] = 1;
        Require(Effect(SkillStat.PreviewCount) == 1, "C01 preview");
        owned["C02"] = 1;
        Require(Effect(SkillStat.PreviewCount) == 2, "C02 preview maximum");
        owned["C04"] = 1;
        Require(Effect(SkillStat.PreviewCount) == 3, "C04 preview maximum");
        CheckUnlock("C03", SkillStat.FortunatoUnlocked);
        CheckUnlock("C05", SkillStat.GoldUnlocked);
        CheckUnlock("C06", SkillStat.ManualPreview);
        for (int level = 0; level <= 2; level++)
        {
            owned["C11"] = level;
            Require(ScratchGameManager.PickLimitFromPerk((int)Effect(SkillStat.ExtraPicks)) == 3 + level,
                "C11 pick limit at level " + level);
        }

        ScratchRewardPolicy.Settlement Reward(ScratchSymbolManager.MatchTier tier, int multiplier,
            bool complete = true, int streak = 0) =>
            ScratchRewardPolicy.Calculate(new ScratchSymbolManager.MatchResult(tier, "0", multiplier),
                complete, 50, 10, 25, streak, Effect);
        Require(Reward(ScratchSymbolManager.MatchTier.Pair, 2).RequestedCoins == 100, "Base pair reward");
        Require(!Reward(ScratchSymbolManager.MatchTier.None, 0).HasAward, "Loss without E05");
        owned["E01"] = owned["E02"] = owned["E03"] = owned["E04"] = owned["E05"] = 2;
        owned["E06"] = 1;
        Require(Reward(ScratchSymbolManager.MatchTier.Pair, 2).RequestedCoins == 130, "E01 and E02 pair reward");
        Require(Reward(ScratchSymbolManager.MatchTier.Triple, 3).RequestedCoins == 211, "E03 triple reward");
        Require(Reward(ScratchSymbolManager.MatchTier.Poker, 4).RequestedCoins == 303, "E04 poker reward");
        Require(Reward(ScratchSymbolManager.MatchTier.Five, 5).RequestedCoins == 378, "E04 five-symbol reward");
        Require(Reward(ScratchSymbolManager.MatchTier.None, 0).RequestedCoins == 11, "E05 completed loss refund");
        Require(!Reward(ScratchSymbolManager.MatchTier.None, 0, complete: false).HasAward, "No refund on incomplete ticket");
        var streak = Reward(ScratchSymbolManager.MatchTier.Pair, 2, streak: 4);
        Require(streak.RequestedCoins == 156 && streak.WinningStreak == 4, "E06 capped streak bonus");

        double FavoredWeight() => SkillEffectEngine.Evaluate(entries, Level, SkillStat.FavoredWeight, 1, true);
        Require(FavoredWeight() == 1, "Default symbol weight");
        owned["F01"] = 1;
        Require(FavoredWeight() == 1.15, "F01 symbol weight");
        owned["F02"] = 1;
        Require(FavoredWeight() == 1.35, "F02 replaces F01 weight");
        owned["F03"] = 1;
        Require(FavoredWeight() == 1.60, "F03 replaces F02 weight");
        CheckUnlock("F04", SkillStat.JollyEnabled);
        Require(Effect(SkillStat.JollyChance) == 0.1 && Effect(SkillStat.JollyGuarantees) == 8,
            "F04 chance and guarantees");
        owned["G01"] = owned["G02"] = owned["G03"] = owned["G05"] = owned["G06"] = 1;
        Require(Effect(SkillStat.ScratchRadius) == 2 && Effect(SkillStat.FirstStrokeRadius) == 4 &&
            Effect(SkillStat.ExtraStripes) == 1 && Effect(SkillStat.FirstCellRadius) == 3 &&
            Effect(SkillStat.ScratchThreshold) == -5, "G01-G03 and G05-G06 scratch parameters");
        CheckUnlock("G04", SkillStat.Fan);
        CheckUnlock("G07", SkillStat.Continuous);
        CheckUnlock("G08", SkillStat.TitanEnabled);
        Require(Effect(SkillStat.TitanRadiusMultiplier) == 2.5 && Effect(SkillStat.TitanExtraStripes) == 3,
            "G08 scratch parameters");
        Require(Effect(SkillStat.TitanCapacity) == 3 && Effect(SkillStat.TitanRechargeCells) == 5 &&
            Effect(SkillStat.TitanInitialCharges) == 1, "G08 charge parameters");

        Require(entries.Count(entry => !ScratchSkillCatalogV2.EffectImplemented(entry.id)) == 65,
            "65 skills retain the implementation gate");
        var diamond = ScratchSkillCatalogV2.Find("C07");
        Require(diamond != null && !diamond.demoEligible && !ScratchSkillCatalogV2.EffectImplemented(diamond.id),
            "C07 remains unavailable in demo");

        void CheckUnlock(string id, SkillStat stat)
        {
            Require(Effect(stat) == 0, id + " locked before ownership");
            owned[id] = 1;
            Require(Effect(stat) == 1, id + " unlocked after ownership");
        }
    }

    private static void CheckPowerSaves()
    {
        ScratchGameFeelPrefs.Begin();
        GameObject host = null;
        try
        {
            ScratchGameFeelPrefs.SetInt("STR_GDDV2_Skill_G08", 1);
            ScratchGameFeelPrefs.SetInt("STR_GDDV2_Skill_F04", 1);
            ScratchGameFeelPrefs.SetInt("STR_GDDV2_TitanCharges", 2);
            ScratchGameFeelPrefs.SetInt("STR_GDDV2_TitanProgress", 4);
            ScratchGameFeelPrefs.SetInt("STR_GDDV2_JollyGoldBonus", 6);

            host = new GameObject("MODULAR isolated test") { hideFlags = HideFlags.HideAndDontSave };
            host.SetActive(false);
            var skills = host.AddComponent<ScratchSkillTree>();
            Require(skills.TitanUnlocked && skills.TitanCharges == 2, "Load saved Titan charges");
            Require(skills.TryConsumeManualTitanCharge() && skills.TitanCharges == 1, "Consume Titan charge");
            skills.OnCompletedScratchCell();
            Require(skills.TitanCharges == 2 && ScratchGameFeelPrefs.GetInt("STR_GDDV2_TitanProgress") == 0,
                "Recharge Titan at the saved threshold");
            Require(skills.JollyUnlocked && skills.JollyGoldGuaranteesRemaining == 6, "Load saved Jolly guarantees");
            skills.OnGoldenJollyTicketPurchased();
            Require(skills.JollyGoldGuaranteesRemaining == 5, "Consume a Golden Jolly guarantee");
            skills.RechargeFinalJollyGuarantees();
            Require(skills.JollyGoldGuaranteesRemaining == 8, "Recharge Jolly guarantees for the finale");
        }
        finally
        {
            if (host != null) UnityEngine.Object.DestroyImmediate(host);
            ScratchGameFeelPrefs.End();
        }
    }

    private static void Require(bool condition, string check)
    {
        if (!condition) throw new InvalidOperationException("MODULAR REGRESSION FAILED: " + check);
    }
}
#endif
