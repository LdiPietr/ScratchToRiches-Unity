using PlayerPrefs = ScratchProgressPrefs;
using Scratchaholic.Saves;
using System;
using System.Collections.Generic;
using UnityEngine;

// Powers responsibility of ScratchSkillTree.
public sealed partial class ScratchSkillTree
{
    public bool JollyUnlocked => IntEffect(SkillStat.JollyEnabled) > 0;
    private int JollyGuaranteeLimit => IntEffect(SkillStat.JollyGuarantees);
    public int JollyGoldGuaranteesRemaining => JollyUnlocked ? jollyGoldGuarantees : 0;
    public int JollyActivationCount => jollyUsedCount;

    /// <summary>
    /// Begin the genuine final challenge with eight guaranteed Golden jokers,
    /// even if F04 was bought well before G08 and its initial uses ran out.
    /// Called only once by the authored demo milestone.
    /// </summary>
    public void RechargeFinalJollyGuarantees()
    {
        if (!JollyUnlocked) return;
        jollyGoldGuarantees = Math.Max(jollyGoldGuarantees, JollyGuaranteeLimit);
        PlayerPrefs.SetInt(JollyBonusKey, jollyGoldGuarantees);
        PlayerPrefs.Save();
        // The enclosing skill purchase and GameManager already refresh UI.
        // Avoid a nested shop refresh while a hold-to-buy is still completing.
    }

    public void OnGoldenJollyTicketPurchased()
    {
        if (!JollyUnlocked || jollyGoldGuarantees <= 0) return;
        jollyGoldGuarantees--;
        PlayerPrefs.SetInt(JollyBonusKey, jollyGoldGuarantees);
        PlayerPrefs.Save();
    }

    public void OnJollyScratched()
    {
        if (!JollyUnlocked) return;
        jollyUsedCount++;
        PlayerPrefs.SetInt(JollyUsedKey, jollyUsedCount);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        ScratchManualTelemetry.Emit("JOLLY_SCRATCHED", "total=" + jollyUsedCount);
#endif
        Changed?.Invoke();
    }

    public bool TitanUnlocked => IntEffect(SkillStat.TitanEnabled) > 0;
    public int TitanCapacity => Mathf.Max(0, IntEffect(SkillStat.TitanCapacity));
    private int TitanRechargeCells => Mathf.Max(1, IntEffect(SkillStat.TitanRechargeCells));
    private int TitanInitialCharges => Mathf.Clamp(IntEffect(SkillStat.TitanInitialCharges), 0, TitanCapacity);
    public int TitanCharges => TitanUnlocked ? titanCharges : 0;
    public int TitanActivationCount => titanUsedCount;

    /// <summary>Manual input only; pressing SHIFT while scratching consumes one charge.</summary>
    public bool TryConsumeManualTitanCharge()
    {
        if (!TitanUnlocked || titanCharges <= 0) return false;
        titanCharges--;
        titanUsedCount++;
        PlayerPrefs.SetInt(TitanChargesKey, titanCharges);
        PlayerPrefs.SetInt(TitanUsedKey, titanUsedCount);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        ScratchManualTelemetry.Emit("TITAN_USED", "total=" + titanUsedCount +
            "|charges_left=" + titanCharges);
#endif
        Changed?.Invoke();
        return true;
    }

    public void OnCompletedScratchCell()
    {
        if (!TitanUnlocked) return;
        int previousCharges = titanCharges;
        titanChargeProgress++;
        if (titanChargeProgress >= TitanRechargeCells)
        {
            titanChargeProgress = 0;
            titanCharges = Mathf.Min(TitanCapacity, titanCharges + 1);
        }
        PlayerPrefs.SetInt(TitanProgressKey, titanChargeProgress);
        PlayerPrefs.SetInt(TitanChargesKey, titanCharges);
        PlayerPrefs.Save();
        if (titanCharges > previousCharges) ScratchIntroAudio.GetOrCreate().TitanReady();
        Changed?.Invoke();
    }
}
