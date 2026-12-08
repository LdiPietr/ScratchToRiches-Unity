using System;
using System.Collections.Generic;
using Match = ScratchSymbolManager.MatchResult;
using Tier = ScratchSymbolManager.MatchTier;
using Skill = ScratchSkillTree.SkillId;

// Executes the actual production C# policies, without stubs, Unity or NuGet packages.
// The independent reference functions preserve the pre-refactor formulas.
internal static class Program
{
    private static int assertions;
    private static readonly string[] Labels = { "0", "1", "2", "3", "4", "5", "6" };

    private static void Main()
    {
        for (int count = 0; count <= 5; count++)
        {
            int variants = (int)Math.Pow(8, count);
            for (int code = 0; code < variants; code++)
            {
                var symbols = new int[count];
                int digits = code;
                for (int i = 0; i < count; i++)
                {
                    symbols[i] = digits % 8;
                    digits /= 8;
                }
                Match actual = ScratchMatchEvaluator.Evaluate(symbols, 7, Labels);
                Match expected = ReferenceMatch(symbols);
                Assert(actual.Tier == expected.Tier && actual.Symbol == expected.Symbol &&
                    actual.MatchingCount == expected.MatchingCount &&
                    actual.Multiplier == expected.Multiplier, "Combination changed");
            }
        }
        var rng = new Random(9379);
        int[] bases = { 0, 10, 50, 110, 250 };
        int[] costs = { 0, 10, 25, 60 };
        for (int n = 0; n < 50000; n++)
        {
            int[] levels = new int[33];
            for (int i = (int)Skill.E1; i <= (int)Skill.E6; i++)
                levels[i] = rng.Next(0, 6);
            int Level(Skill id) => levels[(int)id];
            Tier tier = (Tier)rng.Next(0, 5);
            Match match = new Match(tier, "0", (int)tier + 1);
            int prize = bases[rng.Next(bases.Length)];
            int price = costs[rng.Next(costs.Length)];
            int streak = rng.Next(0, 5);
            bool complete = rng.Next(2) == 0;
            var expected = ReferenceReward(match, complete, prize, 10, price, streak, Level);
            double Effect(SkillStat stat) => stat switch
            {
                SkillStat.BaseReward => 2 * Level(Skill.E1),
                SkillStat.PairBonus => 0.1 * Level(Skill.E2),
                SkillStat.TripleBonus => 0.15 * Level(Skill.E3),
                SkillStat.PokerBonus => 0.2 * Level(Skill.E4),
                SkillStat.RefundFlat => 3 * Level(Skill.E5),
                SkillStat.RefundRate => Level(Skill.E5) > 0 ? 0.2 : 0,
                SkillStat.StreakBonus => Level(Skill.E6) > 0 ? 0.05 : 0,
                _ => 0
            };
            var actual = ScratchRewardPolicy.Calculate(match, complete, prize, 10, price, streak, Effect);
            Assert(actual.HasAward == expected.HasAward &&
                actual.RequestedCoins == expected.RequestedCoins &&
                actual.WinningStreak == expected.WinningStreak, "Reward changed");
        }
        Assert(ScratchPurchasePolicy.Price(19, 0, 5) == 19, "Price first level");
        Assert(ScratchPurchasePolicy.Price(19, 1, 5) == 29, "Price rounding");
        Assert(ScratchPurchasePolicy.Price(512, 1, 1) == 0, "Max level price");
        Assert(ScratchPurchasePolicy.Price(int.MaxValue, 1, 2) == int.MaxValue, "Price saturation");
        for (int bits = 0; bits < 128; bits++)
        {
            bool Flag(int n) => (bits & (1 << n)) != 0;
            bool edition = Flag(0), implemented = Flag(1), maxed = Flag(2);
            bool ready = Flag(3), gate = Flag(4), prereq = Flag(5), coins = Flag(6);
            bool expected = edition && implemented && !maxed && ready && gate && prereq && coins;
            var state = ScratchPurchasePolicy.Evaluate(edition, implemented, maxed ? 1 : 0,
                1, ready, () => gate, () => prereq, () => coins);
            Assert((state == ScratchPurchaseStatus.Available) == expected, "Purchase decision changed");
        }
        // The independently parsed source-audit checks also reconcile all 44
        // live prices against their original asset/curve and the simulator CSV.
        var table = new (string id, int initial, int[] prices)[]
        {
            ("C01", 26, new[] { 25 }),
            ("C02", 67, new[] { 75 }),
            ("C03", 256, new[] { 240 }),
            ("C04", 136, new[] { 145 }),
            ("C05", 512, new[] { 1600 }),
            ("C06", 288, new[] { 570 }),
            ("C11", 75, new[] { 72, 170 }),
            ("E01", 19, new[] { 18, 27, 76, 156, 325 }),
            ("E02", 56, new[] { 54, 384, 1152 }),
            ("E03", 136, new[] { 145, 512, 1536 }),
            ("E04", 224, new[] { 238, 610 }),
            ("E05", 61, new[] { 58, 150 }),
            ("E06", 176, new[] { 218 }),
            ("F01", 120, new[] { 132 }),
            ("F02", 144, new[] { 380 }),
            ("F03", 232, new[] { 590 }),
            ("F04", 352, new[] { 760 }),
            ("G01", 16, new[] { 15, 22, 53, 112, 220 }),
            ("G02", 35, new[] { 33, 78 }),
            ("G03", 72, new[] { 68, 165 }),
            ("G04", 152, new[] { 158 }),
            ("G05", 104, new[] { 102, 220 }),
            ("G06", 112, new[] { 120, 255 }),
            ("G07", 232, new[] { 250 }),
            ("G08", 416, new[] { 700 }),
        };
        int ranks = 0;
        foreach (var (id, initial, prices) in table)
        {
            for (int level = 0; level < prices.Length; level++)
            {
                int current = ScratchPurchasePolicy.Price(initial, level, prices.Length);
                int local = ScratchPurchasePolicy.PriceForProfile(id, initial, level, prices.Length, true, true);
                Assert(local == prices[level] && local != current, "Approved rank table " + id);
                Assert(ScratchPurchasePolicy.PriceForProfile(id, initial, level, prices.Length, true, false) == current, "Normal launch unchanged");
                Assert(ScratchPurchasePolicy.PriceForProfile(id, initial, level, prices.Length, false, true) == current, "Full game unchanged");
                Assert(ScratchPurchasePolicy.Evaluate(true, true, level, prices.Length, true,
                    () => true, () => true, () => local >= prices[level]) == ScratchPurchaseStatus.Available,
                    "No timer blocks a funded rank");
                Assert(ScratchPurchasePolicy.Evaluate(true, true, level, prices.Length, true,
                    () => true, () => true, () => local - 1 >= prices[level]) == ScratchPurchaseStatus.InsufficientCoins,
                    "Exact affordability boundary");
                ranks++;
            }
            Assert(ScratchPurchasePolicy.PriceForProfile(id, initial, prices.Length, prices.Length, true, true) == 0, "Max rank stays max");
        }
        Assert(ranks == 44, "All 44 ranks tested");
        Console.WriteLine("DOMAIN REGRESSION PASS: " + assertions + " deterministic checks");
    }

    private static Match ReferenceMatch(int[] symbols)
    {
        var counts = new Dictionary<int, int>();
        int bestSymbol = -1, bestCount = 0, jokers = 0;
        foreach (int symbol in symbols)
        {
            if (symbol == 7) { jokers++; continue; }
            counts.TryGetValue(symbol, out int count);
            counts[symbol] = ++count;
            if (count > bestCount) { bestCount = count; bestSymbol = symbol; }
        }
        if (bestSymbol >= 0) bestCount += jokers;
        Tier tier = bestCount >= 5 ? Tier.Five : bestCount == 4 ? Tier.Poker :
            bestCount == 3 ? Tier.Triple : bestCount == 2 ? Tier.Pair : Tier.None;
        return new Match(tier, tier == Tier.None || bestSymbol < 0 ? string.Empty :
            Labels[bestSymbol], bestCount);
    }

    private static ScratchRewardPolicy.Settlement ReferenceReward(Match match,
        bool allPicksCompleted, int ticketBasePrize, int basePrize, int ticketPrice,
        int consecutiveWinningTickets, Func<Skill, int> Level)
    {
        if (match.IsMatch)
        {
            int rewardBase = Math.Max(1, ticketBasePrize > 0 ? ticketBasePrize : basePrize)
                + 2 * Level(Skill.E1);
            double multiplier = match.Tier == Tier.Pair ? 1.0 + 0.1 * Level(Skill.E2)
                : match.Tier == Tier.Triple ? 1.0 + 0.15 * Level(Skill.E3)
                : (match.Tier == Tier.Poker || match.Tier == Tier.Five)
                    ? 1.0 + 0.2 * Level(Skill.E4) : 1.0;
            long requested = (long)Math.Ceiling(rewardBase * (double)match.Multiplier * multiplier);
            if (Level(Skill.E6) > 0 && consecutiveWinningTickets > 0)
                requested = (long)Math.Ceiling(requested *
                    (1.0 + 0.05 * Math.Min(4, consecutiveWinningTickets)));
            return new ScratchRewardPolicy.Settlement(true, requested,
                Math.Min(4, consecutiveWinningTickets + 1));
        }
        int parachuteLevel = Level(Skill.E5);
        return allPicksCompleted && parachuteLevel > 0
            ? new ScratchRewardPolicy.Settlement(true, 3L * parachuteLevel +
                (long)Math.Ceiling(Math.Max(0, ticketPrice) * 0.2), 0)
            : new ScratchRewardPolicy.Settlement(false, 0L, 0);
    }

    private static void Assert(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new InvalidOperationException(message + " at check " + assertions);
    }
}
