using System;

/// <summary>Deterministic payout policy. No scene, persistence, clock or randomness.</summary>
public static class ScratchRewardPolicy
{
    public readonly struct Settlement
    {
        public readonly bool HasAward;
        public readonly long RequestedCoins;
        public readonly int WinningStreak;

        public Settlement(bool hasAward, long requestedCoins, int winningStreak)
        {
            HasAward = hasAward;
            RequestedCoins = requestedCoins;
            WinningStreak = winningStreak;
        }
    }

    public static Settlement Calculate(ScratchSymbolManager.MatchResult match,
        bool allPicksCompleted, int ticketBasePrize, int fallbackBasePrize, int ticketPrice,
        int consecutiveWinningTickets, Func<SkillStat, double> effect)
    {
        if (!match.IsMatch)
        {
            double flatRefund = effect(SkillStat.RefundFlat);
            double refundRate = effect(SkillStat.RefundRate);
            if (allPicksCompleted && (flatRefund > 0 || refundRate > 0))
                return new Settlement(true, (long)flatRefund +
                    (long)Math.Ceiling(Math.Max(0, ticketPrice) * refundRate), 0);
            return new Settlement(false, 0L, 0);
        }

        int rewardBase = Math.Max(1, ticketBasePrize > 0 ? ticketBasePrize : fallbackBasePrize)
            + (int)effect(SkillStat.BaseReward);
        double multiplier = MatchBonus(match.Tier, effect);
        long requested = (long)Math.Ceiling(rewardBase * (double)match.Multiplier * multiplier);
        double streakBonus = effect(SkillStat.StreakBonus);
        if (streakBonus > 0 && consecutiveWinningTickets > 0)
            requested = (long)Math.Ceiling(requested *
                (1.0 + streakBonus * Math.Min(4, consecutiveWinningTickets)));
        return new Settlement(true, requested, Math.Min(4, consecutiveWinningTickets + 1));
    }

    private static double MatchBonus(ScratchSymbolManager.MatchTier tier,
        Func<SkillStat, double> effect)
    {
        switch (tier)
        {
            case ScratchSymbolManager.MatchTier.Pair:
                return 1.0 + effect(SkillStat.PairBonus);
            case ScratchSymbolManager.MatchTier.Triple:
                return 1.0 + effect(SkillStat.TripleBonus);
            case ScratchSymbolManager.MatchTier.Poker:
            case ScratchSymbolManager.MatchTier.Five:
                return 1.0 + effect(SkillStat.PokerBonus);
            default:
                return 1.0;
        }
    }
}
