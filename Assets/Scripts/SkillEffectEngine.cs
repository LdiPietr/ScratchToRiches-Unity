using System;
using System.Collections.Generic;

// Serialized values: append new targets, never reorder.
public enum SkillStat { None, ScratchRadius, FirstCellRadius, FirstStrokeRadius, ExtraStripes, Fan, Continuous, ScratchThreshold, TitanEnabled, TitanRadiusMultiplier, TitanExtraStripes, TitanCapacity, TitanRechargeCells, TitanInitialCharges, PreviewCount, FortunatoUnlocked, GoldUnlocked, DiamondUnlocked, ManualPreview, ExtraPicks, BaseReward, PairBonus, TripleBonus, PokerBonus, RefundFlat, RefundRate, StreakBonus, FavoredWeight, JollyEnabled, JollyChance, JollyGuarantees }
public enum SkillOperation { AddPerLevel, MultiplyPerLevel, Maximum, Replace }
[Serializable]
public sealed class SkillEffect
{
    public SkillStat stat;
    public SkillOperation operation;
    public float value;
    public bool IsValid => stat != SkillStat.None && Enum.IsDefined(typeof(SkillStat), stat) &&
        Enum.IsDefined(typeof(SkillOperation), operation) && !float.IsNaN(value) && !float.IsInfinity(value);
}
public static class SkillEffectEngine
{
    public static double Evaluate(IEnumerable<ScratchSkillCatalogV2.Entry> entries,
        Func<string, int> owned, SkillStat stat, double initial, bool demo)
    {
        double result = initial;
        foreach (var e in entries)
        {
            if (e == null || (demo && !e.demoEligible) || e.effects == null) continue;
            int level = Math.Max(0, Math.Min(e.maxLevel, owned(e.id)));
            if (level == 0) continue;
            foreach (var f in e.effects)
            {
                if (f == null || f.stat != stat || !f.IsValid) continue;
                double value = Math.Round((double)f.value, 6);
                switch (f.operation)
                {
                    case SkillOperation.AddPerLevel: result += value * level; break;
                    case SkillOperation.MultiplyPerLevel: result *= Math.Pow(value, level); break;
                    case SkillOperation.Maximum: result = Math.Max(result, value); break;
                    case SkillOperation.Replace: result = value; break;
                }
            }
        }
        return result;
    }
}
