using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Authoritative 90-node catalog imported from GDD V2.
/// Catalog browsing is not the same as permission to buy a skill.
/// No UI is created at runtime. Art and controls live in the authored scene.
/// </summary>
public static class ScratchSkillCatalogV2
{
    [Serializable]
    public sealed class Entry
    {
        public string id;
        public string branch;
        public string title;
        public string description;
        public int maxLevel;
        public int initialPrice;
        public string prerequisites;
        public string phase;
        public string kind;
        public bool demoEligible;
        public string source;
        public string test;
        public string note;
        [Range(1, 8)] public int chapter = 1;
        [Min(0)] public int requiredFortunato;
        [Min(0)] public int requiredGold;
        public int sortOrder;
        public SkillEffect[] effects = Array.Empty<SkillEffect>();
    }

    private static Entry[] entries;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() { entries = null; byId = null; }
    private static Dictionary<string, Entry> byId;
    private static readonly string[] branchPrefixes = { "G", "C", "E", "F", "A" };
    public static readonly string[] BranchNames =
        { "SCRATCH POWER", "TICKET MASTERY", "CASH FLOW", "LADY LUCK", "AUTOMAZIONE" };

    public static IReadOnlyList<Entry> All
    {
        get { EnsureLoaded(); return entries; }
    }

    public static int BranchCount => 5;

    public static int CountForBranch(int branch)
    {
        EnsureLoaded();
        if (branch < 0 || branch >= BranchCount) return 0;
        int count = 0;
        foreach (var e in entries) if (e.id.StartsWith(branchPrefixes[branch], StringComparison.Ordinal)) count++;
        return count;
    }

    public static Entry At(int branch, int position)
    {
        EnsureLoaded();
        if (branch < 0 || branch >= BranchCount || position < 0) return null;
        var list = new List<Entry>();
        foreach (var e in entries) if (e.id.StartsWith(branchPrefixes[branch], StringComparison.Ordinal)) list.Add(e);
        if (branch == 1) list.Sort((a,b) => TicketOrder(a).CompareTo(TicketOrder(b)));
        return position < list.Count ? list[position] : null;
    }

    private static int TicketOrder(Entry e)
    {
        switch (e.id) { case "C03": return 2; case "C02": return 3; case "C11": return 4; case "C04": return 11; }
        return int.TryParse(e.id.Substring(1), out int n) ? n : e.sortOrder;
    }

    public static Entry Find(string id)
    {
        EnsureLoaded();
        return !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out Entry value)
            ? value : null;
    }

    /// <summary>
    /// Staged implementation gate. A demo-eligible skill with no gameplay
    /// implementation is visibly marked NOT READY and cannot take money.
    /// Only update this list together with a tested gameplay implementation.
    /// </summary>
    private static readonly HashSet<string> implementedEffects =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "G01", "G02", "G03", "G04", "G05", "G06", "G07", "G08",
            "C01", "C02", "C03", "C04", "C05", "C06", "C11",
            "E01", "E02", "E03", "E04", "E05", "E06",
            "F01", "F02", "F03", "F04"
        };

    public static bool EffectImplemented(string id) => implementedEffects.Contains(id);

    public static void EnsureLoaded()
    {
        if (entries != null) return;
        var assets = Resources.LoadAll<ScratchSkillDefinition>("Skills");
        var list = new List<Entry>();
        var ids = new Dictionary<string, Entry>(StringComparer.Ordinal);
        foreach (var asset in assets)
        {
            if (asset == null || !asset.included) continue;
            var entry = asset.data;
            if (entry == null || string.IsNullOrEmpty(entry.id) || entry.id.Length < 2 ||
                Array.IndexOf(branchPrefixes, entry.id.Substring(0, 1)) < 0 ||
                string.IsNullOrEmpty(entry.title) || entry.maxLevel <= 0 ||
                entry.initialPrice <= 0 || entry.chapter < 1 || entry.chapter > 8 || ids.ContainsKey(entry.id))
                throw new InvalidOperationException("Invalid skill definition: " + asset.name);
            ids.Add(entry.id, entry);
            list.Add(entry);
        }
        list.Sort((a,b) => { int order = a.sortOrder.CompareTo(b.sortOrder); return order != 0 ? order : string.CompareOrdinal(a.id,b.id); });

        // Verify all requirement edges and reject circular prerequisites.
        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Entry entry in list)
            CheckPrerequisites(entry.id, ids, state);

        byId = ids;
        entries = list.ToArray();
    }

    private static void CheckPrerequisites(string id, Dictionary<string, Entry> ids,
        Dictionary<string, int> state)
    {
        if (state.TryGetValue(id, out int visit))
        {
            if (visit == 1) throw new InvalidOperationException("Circular skill prerequisite: " + id);
            if (visit == 2) return;
        }
        state[id] = 1;
        foreach (string raw in (ids[id].prerequisites ?? "").Split(';'))
        {
            if (string.IsNullOrEmpty(raw)) continue;
            string[] parts = raw.Split(':');
            if (parts.Length != 2 || !int.TryParse(parts[1], out int level) || level < 1 ||
                (ids.TryGetValue(parts[0], out Entry prereq) && level > prereq.maxLevel))
                throw new InvalidOperationException("Invalid prerequisite " + raw + " for " + id);
            if (ids.ContainsKey(parts[0])) CheckPrerequisites(parts[0], ids, state);
        }
        state[id] = 2;
    }
}
