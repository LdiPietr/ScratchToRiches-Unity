using System;
using System.Collections.Generic;

/// <summary>One authoritative purchase decision, independent of Unity UI.</summary>
public enum ScratchPurchaseStatus
{
    Missing, FullGameOnly, NotImplemented, MaxLevel, NotReady,
    MilestoneLocked, PrerequisiteLocked, InsufficientCoins, Available
}

public static class ScratchPurchasePolicy
{
    // Opt-in QA experiment; normal launches and the full game keep their current prices.
#if UNITY_WEBGL && !UNITY_EDITOR && SCRATCH_BALANCE_V3_TEST
    // Opt-in from a dedicated WebGL QA build; normal WebGL builds stay at baseline.
    public const bool BalanceV3Requested = true;
#elif UNITY_WEBGL && !UNITY_EDITOR
    public const bool BalanceV3Requested = false;
#else
    public static readonly bool BalanceV3Requested =
        Array.IndexOf(Environment.GetCommandLineArgs(), "-scratchBalanceV3") >= 0;
#endif

    private static readonly Dictionary<string, int[]> DemoV3Prices =
        new Dictionary<string, int[]>(StringComparer.Ordinal)
        {
            ["C01"] = new[] { 25 },
            ["C02"] = new[] { 75 },
            ["C03"] = new[] { 240 },
            ["C04"] = new[] { 145 },
            ["C05"] = new[] { 1600 },
            ["C06"] = new[] { 570 },
            ["C11"] = new[] { 72, 170 },
            ["E01"] = new[] { 18, 27, 76, 156, 325 },
            ["E02"] = new[] { 54, 384, 1152 },
            ["E03"] = new[] { 145, 512, 1536 },
            ["E04"] = new[] { 238, 610 },
            ["E05"] = new[] { 58, 150 },
            ["E06"] = new[] { 218 },
            ["F01"] = new[] { 132 },
            ["F02"] = new[] { 380 },
            ["F03"] = new[] { 590 },
            ["F04"] = new[] { 760 },
            ["G01"] = new[] { 15, 22, 53, 112, 220 },
            ["G02"] = new[] { 33, 78 },
            ["G03"] = new[] { 68, 165 },
            ["G04"] = new[] { 158 },
            ["G05"] = new[] { 102, 220 },
            ["G06"] = new[] { 120, 255 },
            ["G07"] = new[] { 250 },
            ["G08"] = new[] { 700 },
        };

    public static int PriceForProfile(string id, int initialPrice, int level, int maxLevel,
        bool demo, bool useV3)
    {
        if (level < 0 || level >= maxLevel) return 0;
        if (demo && useV3 && id != null &&
            DemoV3Prices.TryGetValue(id, out int[] prices))
        {
            if (prices.Length != maxLevel)
                throw new InvalidOperationException("V3 price catalog mismatch: " + id);
            return prices[level];
        }
        return Price(initialPrice, level, maxLevel);
    }

    public static int Price(int initialPrice, int level, int maxLevel)
    {
        if (level >= maxLevel) return 0;
        double price = initialPrice * Math.Pow(1.5, level);
        return price >= int.MaxValue ? int.MaxValue :
            Math.Max(1, (int)Math.Ceiling(price));
    }

    // Short-circuit the checks. No callback spends coins or changes levels.
    public static ScratchPurchaseStatus Evaluate(bool editionAllowed, bool implemented,
        int level, int maxLevel, bool contextReady, Func<bool> milestoneMet,
        Func<bool> prerequisitesMet, Func<bool> canAfford)
    {
        if (!editionAllowed) return ScratchPurchaseStatus.FullGameOnly;
        if (!implemented) return ScratchPurchaseStatus.NotImplemented;
        if (level >= maxLevel) return ScratchPurchaseStatus.MaxLevel;
        if (!contextReady) return ScratchPurchaseStatus.NotReady;
        if (!milestoneMet()) return ScratchPurchaseStatus.MilestoneLocked;
        if (!prerequisitesMet()) return ScratchPurchaseStatus.PrerequisiteLocked;
        return canAfford() ? ScratchPurchaseStatus.Available :
            ScratchPurchaseStatus.InsufficientCoins;
    }
}
