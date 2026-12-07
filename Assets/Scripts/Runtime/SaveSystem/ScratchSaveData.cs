using System;
using System.Collections.Generic;

namespace Scratchaholic.Saves
{
    // Stable values for the save format, not casts from the gameplay enum.
    public enum SavedTicketKind { Classico = 1, Fortunato = 2, Dorato = 3, Diamante = 4 }
    public enum SavedFinalePhase { NotStarted = 0, InProgress = 1, Completed = 2 }
    public enum SaveSlotState { Empty, Occupied, Recovered, Damaged, NewerVersion }
    public enum SaveCheckpoint { TicketPurchase, SkillPurchase, TicketSettlement, OptionsExit, Finale }

    [Serializable]
    public sealed class ScratchSaveData
    {
        public SavedEconomy economy = new SavedEconomy();
        public SavedPowers powers = new SavedPowers();
        public SavedFinale finale = new SavedFinale();
        // Keep only independent grants here; computed unlocks stay in gameplay.
        public List<SavedTicketKind> grantedTickets = new List<SavedTicketKind>();
        public SavedPendingTicket pendingTicket;
    }

    [Serializable]
    public sealed class SavedEconomy
    {
        public int balance;
        public long totalEarned;
        public int winStreak;
        public int classicoCompleted, fortunatoCompleted, doratoCompleted, diamanteCompleted;
    }

    [Serializable]
    public sealed class SavedSkill
    {
        public string id;
        public int level;
    }

    [Serializable]
    public sealed class SavedPowers
    {
        public List<SavedSkill> skills = new List<SavedSkill>();
        public int titanCharges, titanRechargeProgress, titanActivations;
        public int jollyGuarantees, jollyActivations;
    }

    [Serializable]
    public sealed class SavedPendingTicket
    {
        // Zero means no ticket. Unity's inline serializer may instantiate an empty
        // nested class even if the original field was null.
        public SavedTicketKind kind;
        public string id;
        public int paidPrice;
        public bool guaranteedJolly;
    }

    [Serializable]
    public sealed class SavedFinale
    {
        public SavedFinalePhase phase;
        public int goldCompleted, goldPayout, titanBaseline, jollyBaseline;
    }

    public sealed class ScratchSaveSlot
    {
        public int Number { get; }
        public SaveSlotState State { get; }
        public string RunId { get; }
        public long Revision { get; }
        public DateTime? SavedAtUtc { get; }
        public ScratchSaveData Data { get; }
        public bool CanContinue => State == SaveSlotState.Occupied || State == SaveSlotState.Recovered;

        internal ScratchSaveSlot(int number, SaveSlotState state, string runId = null, long revision = 0,
            DateTime? savedAtUtc = null, ScratchSaveData data = null)
        {
            Number = number;
            State = state;
            RunId = runId;
            Revision = revision;
            SavedAtUtc = savedAtUtc;
            Data = data;
        }
    }
}
