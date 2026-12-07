
using System;
using System.Collections.Generic;
using System.IO;
using Scratchaholic.Saves;
using UnityEngine;

internal static class ScratchSlotEnvironment
{
#if UNITY_EDITOR
    internal const string TestPathKey = "Scratchaholic.SlotIntegration.TestPath";
    internal static string TestPath => UnityEditor.SessionState.GetString(TestPathKey,"");
#endif
    internal static bool Enabled
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return false;
#else
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(TestPath)) return true;
            if (ScratchGameFeelPrefs.Active || ScratchGameFeelPrefs.IsolatedPreview) return false;
#endif
            return true;
#endif
        }
    }

    internal static ScratchSaveStore Open()
    {
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(TestPath)) return new ScratchSaveStore(TestPath);
#endif
        return ScratchSaveStore.ForDesktopPlayer();
    }
}

// Read the old progression only during explicit import. During desktop gameplay,
// old keys are never changed, so the pre-slot save remains a recovery source.
internal static class ScratchProgressPrefs
{
#if UNITY_WEBGL && !UNITY_EDITOR
    private static readonly Dictionary<string, object> RunValues = new Dictionary<string, object>();
    internal static int GetInt(string key,int fallback=0) =>
        RunValues.TryGetValue(key,out var value) && value is int number ? number : fallback;
    internal static string GetString(string key,string fallback="") =>
        RunValues.TryGetValue(key,out var value) && value is string str ? str : fallback;
    internal static void SetInt(string key,int value) => RunValues[key] = value;
    internal static void SetString(string key,string value) => RunValues[key] = value;
    internal static void DeleteKey(string key) => RunValues.Remove(key);
    internal static void Save() { }
#else
    internal static int GetInt(string key,int fallback=0) => ScratchSlotEnvironment.Enabled ? fallback :
#if UNITY_EDITOR
        ScratchGameFeelPrefs.GetInt(key,fallback);
#else
        PlayerPrefs.GetInt(key,fallback);
#endif
    internal static string GetString(string key,string fallback="") => ScratchSlotEnvironment.Enabled ? fallback :
#if UNITY_EDITOR
        ScratchGameFeelPrefs.GetString(key,fallback);
#else
        PlayerPrefs.GetString(key,fallback);
#endif
    internal static void SetInt(string key,int value)
    {
        if (ScratchSlotEnvironment.Enabled) return;
#if UNITY_EDITOR
        ScratchGameFeelPrefs.SetInt(key,value);
#else
        PlayerPrefs.SetInt(key,value);
#endif
    }
    internal static void SetString(string key,string value)
    {
        if (ScratchSlotEnvironment.Enabled) return;
#if UNITY_EDITOR
        ScratchGameFeelPrefs.SetString(key,value);
#else
        PlayerPrefs.SetString(key,value);
#endif
    }
    internal static void DeleteKey(string key)
    {
        if (ScratchSlotEnvironment.Enabled) return;
#if UNITY_EDITOR
        ScratchGameFeelPrefs.DeleteKey(key);
#else
        PlayerPrefs.DeleteKey(key);
#endif
    }
    internal static void Save()
    {
        if (ScratchSlotEnvironment.Enabled) return;
#if UNITY_EDITOR
        ScratchGameFeelPrefs.Save();
#else
        PlayerPrefs.Save();
#endif
    }
#endif
}

public sealed partial class ScratchGameManager
{
    private ScratchSaveStore slotStore;
    private ScratchSaveSlot activeSlot;
    private SavedPendingTicket paidTicket;
    private bool finaleAwaitingChoice;
    internal bool UsesSaveSlots => ScratchSlotEnvironment.Enabled;
    internal bool HasActiveSaveSlot => activeSlot != null;
    internal bool ShouldShowDemoEnding => UsesSaveSlots ? finaleAwaitingChoice : demoFinished;
    internal string SlotError { get; private set; }

    internal ScratchSaveSlot[] ReadSlotList()
    {
        if (!UsesSaveSlots || economyManager == null) return Array.Empty<ScratchSaveSlot>();
        try
        {
            if (slotStore == null)
            {
                slotStore = ScratchSlotEnvironment.Open();
#if UNITY_EDITOR
                if (string.IsNullOrEmpty(ScratchSlotEnvironment.TestPath))
#endif
                {
                    var entries = new List<KeyValuePair<string,int>>();
                    foreach (var e in ScratchSkillCatalogV2.All)
                        entries.Add(new KeyValuePair<string,int>(e.id,e.maxLevel));
                    var legacy = ScratchLegacySaveReader.Capture(PlayerPrefs.GetInt,
                        PlayerPrefs.GetString,entries,economyManager.InitialBalance);
                    if (legacy != null) slotStore.TryImportLegacy(legacy,out _);
                }
            }
            SlotError = null;
            return slotStore.ListSlots();
        }
        catch (Exception ex) when (IsSaveFailure(ex))
        {
            ReportSlotError(ex);
            return Array.Empty<ScratchSaveSlot>();
        }
    }

    internal bool EnterSlot(int number,bool create)
    {
        if (slotStore == null) return false;
        try
        {
            var target = create ? slotStore.CreateNew(number,economyManager.InitialBalance) : slotStore.Load(number);
            if (!target.CanContinue) return false;
            SlotError = null;
            ApplySlot(target);
            return true;
        }
        catch (Exception ex) when (IsSaveFailure(ex)) { ReportSlotError(ex); return false; }
    }

    internal bool DeleteSaveSlot(int number)
    {
        if (slotStore == null) return false;
        try
        {
            var deleting = slotStore.Load(number);
            if (deleting.CanContinue) slotStore.DeleteConfirmed(deleting);
            else if (deleting.State == SaveSlotState.Damaged) slotStore.DeleteDamagedConfirmed(number);
            else return false;
            if (activeSlot?.Number == number) activeSlot = null;
            SlotError = null;
            return true;
        }
        catch (Exception ex) when (IsSaveFailure(ex)) { ReportSlotError(ex); return false; }
    }

    private void ApplySlot(ScratchSaveSlot value)
    {
        activeSlot = value;
        ScratchSaveData data = value.Data;
        paidTicket = data.pendingTicket;
        RestoreProgress(data);
        selectedCells.Clear();
        ticketPayout = 0;
        settledMatch = default;
        endReason = RoundEndReason.None;
        ticketVoided = targetedPreviewUsed = false;
        demoExcludedTicketId = -1;
        ticketNumberInRun = 0;
        ticketsCompleted = 0;
        ticketActive = false;
        finaleAwaitingChoice = false;
        state = RoundState.Ready;
        if (demoEndOverlay != null) demoEndOverlay.SetActive(false);
        presentation?.ResetForSlot();
        if (paidTicket == null && !demoCapstoneActive && !demoFinished &&
            skillTree.TitanUnlocked && skillTree.JollyUnlocked)
        {
            OnDemoCapstonePurchased();
            if (demoCapstoneActive && !CommitSlot(SaveCheckpoint.Finale,null)) RestoreProgress(data);
        }
        RefreshHud();
        if (paidTicket == null) return;
        StartNewRun();
        if (!BeginTicket(ToGameKind(paidTicket.kind),false,paidTicket))
            throw new InvalidOperationException("The saved ticket could not be regenerated.");
    }

    private void RestoreProgress(ScratchSaveData data)
    {
        economyManager.RestoreSlotEconomy(data.economy);
        skillTree.RestoreSlotPowers(data.powers);
        completedByTier[0] = data.economy.classicoCompleted;
        completedByTier[1] = data.economy.fortunatoCompleted;
        completedByTier[2] = data.economy.doratoCompleted;
        completedByTier[3] = data.economy.diamanteCompleted;
        demoCapstoneActive = data.finale.phase == SavedFinalePhase.InProgress;
        demoFinished = data.finale.phase == SavedFinalePhase.Completed;
        demoGoldCompleted = data.finale.goldCompleted;
        demoGoldPayout = data.finale.goldPayout;
        titanActivationBaseline = data.finale.titanBaseline;
        jollyActivationBaseline = data.finale.jollyBaseline;
    }

    private ScratchSaveData BuildSlotData(SavedPendingTicket pending) => new ScratchSaveData
    {
        economy = new SavedEconomy {
            balance = economyManager.Coins, totalEarned = economyManager.TotalEarned,
            winStreak = economyManager.ConsecutiveWinningTickets, classicoCompleted = completedByTier[0],
            fortunatoCompleted = completedByTier[1], doratoCompleted = completedByTier[2], diamanteCompleted = completedByTier[3]
        },
        powers = skillTree.GetSlotPowers(),
        finale = new SavedFinale {
            phase = demoFinished ? SavedFinalePhase.Completed :
                demoCapstoneActive ? SavedFinalePhase.InProgress : SavedFinalePhase.NotStarted,
            goldCompleted = demoGoldCompleted, goldPayout = demoGoldPayout,
            titanBaseline = titanActivationBaseline, jollyBaseline = jollyActivationBaseline
        },
        grantedTickets = activeSlot == null ? new List<SavedTicketKind>() :
            new List<SavedTicketKind>(activeSlot.Data.grantedTickets),
        pendingTicket = pending
    };

    internal bool SaveOnOptionsExit() => activeSlot == null ||
        CommitSlot(SaveCheckpoint.OptionsExit,paidTicket);
    internal bool SaveSkillPurchase()
    {
        if (activeSlot == null) return !UsesSaveSlots;
        if (CommitSlot(SaveCheckpoint.SkillPurchase,null)) return true;
        RestoreProgress(activeSlot.Data);
        RefreshHud();
        return false;
    }

    private bool CommitSlot(SaveCheckpoint checkpoint,SavedPendingTicket pending,string settlement = null)
    {
        if (activeSlot == null) return !UsesSaveSlots;
        try
        {
            activeSlot = slotStore.Commit(activeSlot,BuildSlotData(pending),checkpoint,settlement);
            paidTicket = activeSlot.Data.pendingTicket;
            SlotError = null;
            return true;
        }
        catch (Exception ex) when (IsSaveFailure(ex)) { ReportSlotError(ex); return false; }
    }

    private void ReportSlotError(Exception ex)
    {
        SlotError = ex.Message;
        Debug.LogWarning("Scratchaholic save: " + ex.Message,this);
        GetComponent<ScratchOptionsMenu>()?.ReportSaveFailure();
    }

    private static bool IsSaveFailure(Exception ex) => ex is IOException ||
        ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is PlatformNotSupportedException ||
        ex is InvalidDataException;

    internal void ResumeAfterFinale()
    {
        finaleAwaitingChoice = false;
        if (demoEndOverlay != null) demoEndOverlay.SetActive(false);
        state = RoundState.Ready;
        presentation?.ResetForSlot();
        RefreshHud();
    }

    private static SavedTicketKind ToSavedKind(TicketKind kind) => kind switch
    {
        TicketKind.Standard => SavedTicketKind.Classico, TicketKind.Fortunato => SavedTicketKind.Fortunato,
        TicketKind.Gold => SavedTicketKind.Dorato, TicketKind.Diamond => SavedTicketKind.Diamante,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private static TicketKind ToGameKind(SavedTicketKind kind) => kind switch
    {
        SavedTicketKind.Classico => TicketKind.Standard, SavedTicketKind.Fortunato => TicketKind.Fortunato,
        SavedTicketKind.Dorato => TicketKind.Gold, SavedTicketKind.Diamante => TicketKind.Diamond,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}