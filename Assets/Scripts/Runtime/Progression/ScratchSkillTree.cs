using PlayerPrefs = ScratchProgressPrefs;
using Scratchaholic.Saves;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// M5: four independent skill branches with explicit prerequisites.
/// Implemented skills affect gameplay; planned skills cannot be purchased.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ScratchEconomyManager))]
public sealed partial class ScratchSkillTree : MonoBehaviour
{
    public const string SavePrefix = "STR_V2_Skill_";
    private readonly int[] levels = new int[32];
    private Dictionary<string, int> stableLevels;
    private const string StableSavePrefix = "STR_GDDV2_Skill_";
    private const string MigratedKey = "STR_GDDV2_Migrated_01";
    private const string TitanChargesKey = "STR_GDDV2_TitanCharges";
    private const string TitanProgressKey = "STR_GDDV2_TitanProgress";
    private const string TitanUsedKey = "STR_GDDV2_TitanUsed";
    private const string JollyBonusKey = "STR_GDDV2_JollyGoldBonus";
    private const string JollyUsedKey = "STR_GDDV2_JollyUsed";
    private int jollyGoldGuarantees;
    private int jollyUsedCount;
    private int titanCharges;
    private int titanChargeProgress;
    private int titanUsedCount;
    public const bool DemoEdition = true;
    private ScratchEconomyManager economy;
    private ScratchGameManager game;

    public event Action Changed;
    public static IReadOnlyList<Definition> All => definitions;

    private void Awake()
    {
        economy = GetComponent<ScratchEconomyManager>();
        game = GetComponent<ScratchGameManager>();
        for (int i = 0; i < levels.Length; i++)
            levels[i] = Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + i, 0), 0, definitions[i].MaxLevel);
        EnsureStableLevels();
    }

    public static string StableId(SkillId legacyId)
    {
        string name = legacyId.ToString();
        if (name.Length < 2) return string.Empty;
        return name.Substring(0, 1) + int.Parse(name.Substring(1)).ToString("D2");
    }

    private void EnsureStableLevels()
    {
        if (stableLevels != null) return;
        stableLevels = new Dictionary<string, int>(StringComparer.Ordinal);
        titanCharges = Mathf.Max(0, PlayerPrefs.GetInt(TitanChargesKey, 0));
        titanChargeProgress = Mathf.Max(0, PlayerPrefs.GetInt(TitanProgressKey, 0));
        titanUsedCount = Mathf.Max(0, PlayerPrefs.GetInt(TitanUsedKey, 0));
        jollyUsedCount = Mathf.Max(0, PlayerPrefs.GetInt(JollyUsedKey, 0));
        foreach (ScratchSkillCatalogV2.Entry entry in ScratchSkillCatalogV2.All)
            stableLevels.Add(entry.id, Mathf.Clamp(
                PlayerPrefs.GetInt(StableSavePrefix + entry.id, 0), 0, entry.maxLevel));

        // One-time import. Existing V2 values take precedence, and legacy
        // unimplemented skills (notably old G6/G7/G8) are never imported.
        if (PlayerPrefs.GetInt(MigratedKey, 0) == 0)
        {
            string[] oldImplemented =
            {
                "G01", "G02", "G03", "G04", "G05",
                "C01", "C02", "C03", "C04", "C05", "C06", "C07",
                "E01", "E02", "E03", "E04", "E05"
            };
            foreach (string id in oldImplemented)
            {
                ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(id);
                if (entry == null) continue;
                int legacy = ((int)(id[0] == 'G' ? 0 : id[0] == 'C' ? 1 :
                    id[0] == 'E' ? 2 : 3) * 8) + int.Parse(id.Substring(1)) - 1;
                int value = Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + legacy, 0),
                    0, entry.maxLevel);
                if (stableLevels[id] == 0 && value > 0)
                {
                    stableLevels[id] = value;
                    PlayerPrefs.SetInt(StableSavePrefix + id, value);
                }
            }
            PlayerPrefs.SetInt(MigratedKey, 1);
            PlayerPrefs.Save();
        }
        if (TitanUnlocked)
        {
            titanCharges = Mathf.Min(titanCharges, TitanCapacity);
            titanChargeProgress = Mathf.Min(titanChargeProgress, TitanRechargeCells - 1);
        }
        jollyGoldGuarantees = Mathf.Clamp(PlayerPrefs.GetInt(JollyBonusKey, 0), 0, JollyGuaranteeLimit);
    }

    public IReadOnlyList<ScratchSkillCatalogV2.Entry> Catalog => ScratchSkillCatalogV2.All;

#if UNITY_EDITOR
    // Only the isolated Game Feel profile may seed levels directly.
    // Never bypass purchases in a regular Play Mode session.
    public void ConfigureGameFeelQA(int extraPicks, bool refund, bool inspectAndJolly,
        int brushLevel, int stripes, bool fan, bool titan)
    {
        if (!ScratchGameFeelPrefs.Active || !Application.isPlaying || game == null || game.TicketActive)
            throw new InvalidOperationException("Game Feel QA requires its isolated profile at ticket selection.");
        EnsureStableLevels();
        void Set(string id, int value)
        {
            var entry = ScratchSkillCatalogV2.Find(id);
            if (entry != null) stableLevels[id] = Mathf.Clamp(value, 0, entry.maxLevel);
        }
        Set("C11", extraPicks);
        Set("E05", refund ? 2 : 0);
        Set("C06", inspectAndJolly ? 1 : 0);
        Set("F04", inspectAndJolly ? 1 : 0);
        Set("G01", brushLevel);
        Set("G03", stripes);
        Set("G04", fan ? 1 : 0);
        Set("G08", titan ? 1 : 0);
        titanCharges = TitanInitialCharges;
        titanChargeProgress = 0;
        Changed?.Invoke();
    }
#endif

    public double Effect(SkillStat stat, double initial = 0) =>
        SkillEffectEngine.Evaluate(Catalog, GetLevel, stat, initial, DemoEdition);
    public int IntEffect(SkillStat stat, int initial = 0) => Mathf.RoundToInt((float)Effect(stat, initial));
    public int GetLevel(SkillId id) => GetLevel(StableId(id));

    public int GetLevel(string stableId)
    {
        EnsureStableLevels();
        ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(stableId);
        // A saved former full-game unlock cannot bypass the demo's edition lock.
        if (entry == null || (DemoEdition && !entry.demoEligible)) return 0;
        return stableLevels.TryGetValue(stableId, out int value) ? value : 0;
    }

    public int GetPrice(SkillId id) => GetPrice(StableId(id));

    public int GetPrice(string stableId)
    {
        ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(stableId);
        return entry == null ? 0 : ScratchPurchasePolicy.PriceForProfile(stableId,
            entry.initialPrice, GetLevel(stableId), entry.maxLevel, DemoEdition, ScratchPurchasePolicy.BalanceV3Requested);
    }

    public bool RequirementsMet(SkillId id) => RequirementsMet(StableId(id));

    public bool RequirementsMet(string stableId)
    {
        ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(stableId);
        if (entry == null) return false;
        foreach (string raw in (entry.prerequisites ?? "").Split(';'))
        {
            if (string.IsNullOrEmpty(raw)) continue;
            string[] parts = raw.Split(':');
            if (parts.Length != 2 || !int.TryParse(parts[1], out int required) ||
                GetLevel(parts[0]) < required)
                return false;
        }
        return true;
    }

    public string RequirementText(SkillId id) => RequirementText(StableId(id));

    public string RequirementText(string stableId)
    {
        ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(stableId);
        if (entry == null) return "ABILITA' NON TROVATA";
        foreach (string raw in (entry.prerequisites ?? "").Split(';'))
        {
            if (string.IsNullOrEmpty(raw)) continue;
            string[] parts = raw.Split(':');
            if (GetLevel(parts[0]) < int.Parse(parts[1]))
            {
                ScratchSkillCatalogV2.Entry previous = ScratchSkillCatalogV2.Find(parts[0]);
                return previous == null ? "Abilità richiesta non disponibile" : "Prima " + previous.title + " livello " + parts[1];
            }
        }
        return string.Empty;
    }

    // Count individually affordable next levels, not a simulated shopping cart.
    public int PurchasableCount
    {
        get
        {
            if (game == null || game.TicketActive || game.DemoFinished) return 0;
            int count = 0;
            foreach (var entry in Catalog)
                if (CanPurchase(entry.id)) count++;
            return count;
        }
    }

    public bool CanPurchase(SkillId id) => CanPurchase(StableId(id));

    public bool CanPurchase(string stableId) =>
        GetPurchaseStatus(stableId) == ScratchPurchaseStatus.Available;

    /// <summary>Read-only decision shared by purchases and explanatory UI.</summary>
    public ScratchPurchaseStatus GetPurchaseStatus(string stableId)
    {
        ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(stableId);
        if (entry == null) return ScratchPurchaseStatus.Missing;
        return ScratchPurchasePolicy.Evaluate(!DemoEdition || entry.demoEligible,
            ScratchSkillCatalogV2.EffectImplemented(stableId), GetLevel(stableId),
            entry.maxLevel, game != null && economy != null,
            () => ScratchRadialProgression.Available(stableId, game, this),
            () => RequirementsMet(stableId),
            () => economy.Coins >= GetPrice(stableId));
    }

    internal SavedPowers GetSlotPowers()
    {
        EnsureStableLevels();
        var result=new SavedPowers { titanCharges=titanCharges, titanRechargeProgress=titanChargeProgress,
            titanActivations=titanUsedCount, jollyGuarantees=jollyGoldGuarantees, jollyActivations=jollyUsedCount };
        foreach (var rank in stableLevels)
            if (rank.Value > 0) result.skills.Add(new SavedSkill { id=rank.Key,level=rank.Value });
        result.skills.Sort((a,b)=>StringComparer.Ordinal.Compare(a.id,b.id));
        return result;
    }

    internal void RestoreSlotPowers(SavedPowers saved)
    {
        EnsureStableLevels();
        stableLevels.Clear();
        foreach (var entry in ScratchSkillCatalogV2.All) stableLevels[entry.id]=0;
        foreach (var skill in saved.skills) stableLevels[skill.id]=skill.level;
        for (int i=0;i<levels.Length;i++)
            levels[i]=stableLevels.TryGetValue(StableId((SkillId)i),out int level) ? level : 0;
        titanCharges=saved.titanCharges;
        titanChargeProgress=saved.titanRechargeProgress;
        titanUsedCount=saved.titanActivations;
        jollyGoldGuarantees=saved.jollyGuarantees;
        jollyUsedCount=saved.jollyActivations;
        Changed?.Invoke();
    }

    public bool TryPurchase(SkillId id) => TryPurchase(StableId(id));

    public bool TryPurchase(string stableId)
    {
        // A live ticket must keep its original scratch limit and economy rules.
        if (game == null || game.TicketActive || (game.UsesSaveSlots && !game.HasActiveSaveSlot) ||
            !CanPurchase(stableId))
            return false;
        bool challengeWasActive = game.DemoChallengeActive;
        bool hadFortunato = game.IsTicketUnlocked(ScratchGameManager.TicketKind.Fortunato);
        bool hadDorato = game.IsTicketUnlocked(ScratchGameManager.TicketKind.Gold);
        int paidPrice = GetPrice(stableId);
        if (!economy.TrySpendCoins(paidPrice))
            return false;
        EnsureStableLevels();
        stableLevels[stableId]++;
        PlayerPrefs.SetInt(StableSavePrefix + stableId, stableLevels[stableId]);
        if (stableId == "G08" && stableLevels[stableId] == 1)
        {
            // V2 capstone: one charge is available IMMEDIATELY on purchase.
            titanCharges = Mathf.Clamp(titanCharges, TitanInitialCharges, TitanCapacity);
            titanChargeProgress = 0;
            PlayerPrefs.SetInt(TitanChargesKey, titanCharges);
            PlayerPrefs.SetInt(TitanProgressKey, titanChargeProgress);
        }
        if (stableId == "F04" && stableLevels[stableId] == 1)
        {
            // The eight-ticket finale lets the player enjoy the new Joker
            // without extending its duration by artificial idle time.
            jollyGoldGuarantees = JollyGuaranteeLimit;
            PlayerPrefs.SetInt(JollyBonusKey, jollyGoldGuarantees);
        }
        // Keep legacy indices mirrored while gameplay and QA transition to IDs.
        if (stableId.Length == 3 && stableId[0] != 'A' &&
            int.TryParse(stableId.Substring(1), out int number) && number <= 8)
        {
            int group = stableId[0] == 'G' ? 0 : stableId[0] == 'C' ? 1 :
                stableId[0] == 'E' ? 2 : 3;
            int index = group * 8 + number - 1;
            if (index >= 0 && index < levels.Length)
            {
                levels[index] = stableLevels[stableId];
                PlayerPrefs.SetInt(SavePrefix + index, levels[index]);
            }
        }
        PlayerPrefs.Save();
        if ((stableId == "G08" || stableId == "F04") && game != null)
            game.OnDemoCapstonePurchased();
        if (game.UsesSaveSlots && !game.SaveSkillPurchase()) return false;
        var audio = ScratchIntroAudio.GetOrCreate();
        audio.SkillPurchased();
        if ((!challengeWasActive && game.DemoChallengeActive) ||
            (!hadFortunato && game.IsTicketUnlocked(ScratchGameManager.TicketKind.Fortunato)) ||
            (!hadDorato && game.IsTicketUnlocked(ScratchGameManager.TicketKind.Gold)))
            audio.Milestone(afterPurchase: true);
#if UNITY_EDITOR
        ScratchManualTelemetry.Emit("SKILL_PURCHASED", "id=" + stableId +
            "|level=" + stableLevels[stableId] + "|price=" + paidPrice +
            "|wallet=" + economy.Coins);
#endif
        Changed?.Invoke();
        return true;
    }
}
