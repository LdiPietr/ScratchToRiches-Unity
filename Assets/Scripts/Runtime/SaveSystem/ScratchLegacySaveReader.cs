using System;
using System.Collections.Generic;
using System.Globalization;

namespace Scratchaholic.Saves
{
    /// <summary>Read-only projection of the shipped single-slot keys. Reads only when explicitly invoked.</summary>
    public static class ScratchLegacySaveReader
    {
        private const string Prefix = "STR_GDDV2_";
        private static readonly HashSet<string> OldImplemented = new HashSet<string>(StringComparer.Ordinal)
        {
            "G01", "G02", "G03", "G04", "G05", "C01", "C02", "C03", "C04", "C05", "C06", "C07",
            "E01", "E02", "E03", "E04", "E05"
        };

        // Supply the current catalog's (stable ID, maximum rank) pairs. QA can pass fake readers.
        public static ScratchSaveData Capture(Func<string, int, int> readInt, Func<string, string, string> readString,
            IEnumerable<KeyValuePair<string, int>> catalog, int startingBalance = 0)
        {
            if (readInt == null) throw new ArgumentNullException(nameof(readInt));
            if (readString == null) throw new ArgumentNullException(nameof(readString));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            bool hasRun = readInt("STR_Options_StartedGame", 0) == 1;
            var data = new ScratchSaveData();
            int Nonnegative(string key, int fallback = 0) => Math.Max(0, readInt(key, fallback));
            int Counter(int tier) => Nonnegative("STR_Radial_CompletedTier_" + tier);

            var e = data.economy;
            e.balance = Nonnegative("STR_M5_Wallet", startingBalance);
            if (long.TryParse(readString("STR_M5_TotalEarned", "0"), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out long total))
                e.totalEarned = Math.Max(0L, total);
            e.winStreak = Math.Min(4, Nonnegative(Prefix + "WinStreak"));
            e.classicoCompleted = Counter(0);
            e.fortunatoCompleted = Counter(1);
            e.doratoCompleted = Counter(2);
            e.diamanteCompleted = Counter(3);

            var p = data.powers;
            bool oldSkillMigrationPending = readInt(Prefix + "Migrated_01", 0) == 0;
            foreach (var skill in catalog)
            {
                int level = Nonnegative(Prefix + "Skill_" + skill.Key);
                if (level == 0 && oldSkillMigrationPending && OldImplemented.Contains(skill.Key))
                {
                    int group = skill.Key[0] == 'G' ? 0 : skill.Key[0] == 'C' ? 1 : 2;
                    level = Nonnegative("STR_V2_Skill_" + (group * 8 + int.Parse(skill.Key.Substring(1),
                        CultureInfo.InvariantCulture) - 1));
                }
                level = Math.Min(skill.Value, level);
                if (level > 0) p.skills.Add(new SavedSkill { id = skill.Key, level = level });
            }
            p.titanCharges = Nonnegative(Prefix + "TitanCharges");
            p.titanRechargeProgress = Nonnegative(Prefix + "TitanProgress");
            p.titanActivations = Nonnegative(Prefix + "TitanUsed");
            p.jollyGuarantees = Nonnegative(Prefix + "JollyGoldBonus");
            p.jollyActivations = Nonnegative(Prefix + "JollyUsed");

            var f = data.finale;
            if (readInt(Prefix + "DemoFinished", 0) == 1) f.phase = SavedFinalePhase.Completed;
            else if (readInt(Prefix + "FinalRuleVersion", 0) == 3 && readInt(Prefix + "DemoCapstoneActive", 0) == 1)
                f.phase = SavedFinalePhase.InProgress;
            if (f.phase != SavedFinalePhase.NotStarted)
            {
                f.goldCompleted = Nonnegative(Prefix + "DemoGoldTickets");
                f.goldPayout = Nonnegative(Prefix + "FinalGoldPayout");
                f.titanBaseline = Nonnegative(Prefix + "DemoTitanBaseline");
                f.jollyBaseline = Nonnegative(Prefix + "DemoJollyBaseline");
            }

            // Old saves never stored a pending ticket; don't fabricate one.
            bool hasProgress = e.balance != Math.Max(0, startingBalance) || e.totalEarned > 0 || e.winStreak > 0 ||
                e.classicoCompleted > 0 || e.fortunatoCompleted > 0 || e.doratoCompleted > 0 ||
                e.diamanteCompleted > 0 || p.skills.Count > 0 || p.titanCharges > 0 || p.titanRechargeProgress > 0 ||
                p.titanActivations > 0 || p.jollyGuarantees > 0 || p.jollyActivations > 0 ||
                f.phase != SavedFinalePhase.NotStarted;
            return hasRun || hasProgress ? data : null;
        }
    }
}
