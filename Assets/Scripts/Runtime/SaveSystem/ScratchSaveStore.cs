using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Scratchaholic.Saves
{
    /// <summary>Explicit, single-writer save store. No lifecycle hooks or automatic migration.</summary>
    public sealed class ScratchSaveStore
    {
        public const int SlotCount = 3;
        public const int FormatVersion = 1;
        private const long MaxFileBytes = 1024 * 1024;
        private readonly string root;
        private readonly Func<DateTime> utcNow;

        [Serializable]
        private sealed class Envelope
        {
            public int version;
            public string content, checksum;
        }

        [Serializable]
        private sealed class Record
        {
            public int slot;
            public string runId;
            public long revision, utcTicks;
            public bool legacy;
            public ScratchSaveData data;
        }

        private enum ReadState { Missing, Valid, Damaged, NewerVersion }

        public ScratchSaveStore(string rootPath, Func<DateTime> clock = null)
        {
            if (string.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("Save folder required.", nameof(rootPath));
            root = Path.GetFullPath(rootPath);
            utcNow = clock ?? (() => DateTime.UtcNow);
        }

        public static ScratchSaveStore ForDesktopPlayer()
        {
            // Web persistence needs explicit browser synchronization and separate QA.
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                throw new PlatformNotSupportedException("The desktop save backend is not validated for WebGL.");
            string rootPath = Path.Combine(Application.persistentDataPath, "ScratchaholicSaves");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            DirectoryInfo company = Directory.GetParent(Application.persistentDataPath);
            if (company != null && company.Parent != null &&
                string.Equals(company.Name, "ludipi", StringComparison.OrdinalIgnoreCase))
            {
                string legacy = Path.Combine(company.Parent.FullName, "DefaultCompany",
                    "ScratchToRiches_Unity", "ScratchaholicSaves");
                try
                {
                    CopyPreviousCompanySlots(legacy, rootPath);
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    // A read-only or interrupted copy must not hide an existing game.
                    if (!Directory.Exists(rootPath) && Directory.Exists(legacy))
                    {
                        Debug.LogWarning("Scratchaholic: using the original save folder because migration failed.");
                        return new ScratchSaveStore(legacy);
                    }
                }
            }
#endif
            return new ScratchSaveStore(rootPath);
        }


#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        // Publish only a complete copy. Never merge with or overwrite a newer slot store.
        private static void CopyPreviousCompanySlots(string legacy, string destination)
        {
            if (Directory.Exists(destination) || !Directory.Exists(legacy)) return;

            var names = new List<string> { "legacy-imported" };
            for (int slot = 1; slot <= SlotCount; slot++)
                foreach (string suffix in new[] { ".json", ".bak", ".deleted" })
                    names.Add("slot-" + slot + suffix);

            names.RemoveAll(name => !File.Exists(Path.Combine(legacy, name)));
            if (names.Count == 0) return;

            string stage = destination + ".migration-" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(stage);
            try
            {
                foreach (string name in names)
                    File.Copy(Path.Combine(legacy, name), Path.Combine(stage, name));
                Directory.Move(stage, destination);
            }
            finally
            {
                if (Directory.Exists(stage))
                {
                    foreach (string name in names) BestEffortDelete(Path.Combine(stage, name));
                    try { Directory.Delete(stage); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
#endif

        public ScratchSaveSlot[] ListSlots()
        {
            var slots = new ScratchSaveSlot[SlotCount];
            for (int i = 0; i < slots.Length; i++) slots[i] = Load(i + 1);
            return slots;
        }

        public ScratchSaveSlot Load(int slot)
        {
            Record record = Find(slot, out SaveSlotState state);
            return new ScratchSaveSlot(slot, state, record?.runId, record?.revision ?? 0,
                record == null ? (DateTime?)null : new DateTime(record.utcTicks, DateTimeKind.Utc), record?.data);
        }

        // New Game starts on the free Classico, including after a quit before the first scratch.
        public ScratchSaveSlot CreateNew(int slot, int startingBalance = 0)
        {
            var data = new ScratchSaveData();
            data.economy.balance = startingBalance;
            data.pendingTicket = NewTicket(SavedTicketKind.Classico, 0, false);
            return Create(slot, data, false);
        }

        public static SavedPendingTicket NewTicket(SavedTicketKind kind, int paidPrice, bool guaranteedJolly)
        {
            return new SavedPendingTicket
            {
                id = Guid.NewGuid().ToString("N"), kind = kind, paidPrice = paidPrice,
                guaranteedJolly = guaranteedJolly
            };
        }

        /// <summary>
        /// Commit the complete next state proposed by gameplay. For settlement pass the ID of
        /// the pending ticket that produced this settlement, not a new ID.
        /// </summary>
        public ScratchSaveSlot Commit(ScratchSaveSlot expected, ScratchSaveData next, SaveCheckpoint checkpoint,
            string settledTicketId = null)
        {
            Record current = RequireCurrent(expected, out SaveSlotState state);
            Validate(next);
            ValidateTransition(current.data, next, checkpoint, settledTicketId);
            current.data = next;
            current.revision = checked(current.revision + 1);
            current.utcTicks = NowTicks();
            Write(current, state);
            return Load(current.slot);
        }

        /// <summary>Caller must ask for player confirmation before invoking this operation.</summary>
        public void DeleteConfirmed(ScratchSaveSlot expected)
        {
            Record current = RequireCurrent(expected, out _);
            if (current.legacy) EnsureImportReceipt();
            // The marker is the commit point. If cleanup is interrupted, Load still
            // treats the slot as empty, including when a previous backup survives.
            DeleteFiles(current.slot);
        }

        public void DeleteDamagedConfirmed(int slot)
        {
            if (Load(slot).State != SaveSlotState.Damaged)
                throw new InvalidOperationException("The selected slot is not damaged.");
            DeleteFiles(slot);
        }

        private void DeleteFiles(int slot)
        {
            WriteMarker(PathFor(slot, ".deleted"));
            BestEffortDelete(PathFor(slot, ".json"));
            BestEffortDelete(PathFor(slot, ".bak"));
        }

        /// <summary>Explicit one-time import; does not read or modify PlayerPrefs itself.</summary>
        public bool TryImportLegacy(ScratchSaveData data, out int slot)
        {
            slot = 0;
            if (File.Exists(Receipt)) return false;
            int empty = 0;
            for (int i = 1; i <= SlotCount; i++)
            {
                Record existing = Find(i, out SaveSlotState state);
                if (existing != null && existing.legacy)
                {
                    EnsureImportReceipt(); // Recover interruption between save and receipt.
                    return false;
                }
                if (empty == 0 && state == SaveSlotState.Empty) empty = i;
                if (state == SaveSlotState.NewerVersion || state == SaveSlotState.Damaged)
                    return false; // Cannot rule out a previous import.
            }
            if (empty == 0 || data == null) return false;
            Create(empty, data, true);
            EnsureImportReceipt();
            slot = empty;
            return true;
        }

        private ScratchSaveSlot Create(int slot, ScratchSaveData data, bool legacy)
        {
            if (Load(slot).State != SaveSlotState.Empty)
                throw new InvalidOperationException("Delete the occupied slot explicitly before reusing it.");
            Validate(data);
            string marker = PathFor(slot, ".deleted");
            bool deleted = File.Exists(marker);
            if (deleted)
            {
                File.Delete(PathFor(slot, ".json"));
                File.Delete(PathFor(slot, ".bak"));
            }
            Write(new Record { slot = slot, runId = Guid.NewGuid().ToString("N"), revision = 1,
                utcTicks = NowTicks(), legacy = legacy, data = data }, SaveSlotState.Empty);
            if (deleted) File.Delete(marker);
            return Load(slot);
        }

        private Record RequireCurrent(ScratchSaveSlot expected, out SaveSlotState state)
        {
            if (expected == null || !expected.CanContinue) throw new InvalidOperationException("No usable save selected.");
            Record current = Find(expected.Number, out state);
            if (current == null || current.runId != expected.RunId || current.revision != expected.Revision)
                throw new InvalidOperationException("The slot changed. Reload it before writing.");
            return current;
        }

        private Record Find(int slot, out SaveSlotState state)
        {
            string primary = PathFor(slot, ".json");
            if (File.Exists(PathFor(slot, ".deleted"))) { state = SaveSlotState.Empty; return null; }

            ReadState a = Read(primary, slot, out Record current);
            if (a == ReadState.NewerVersion) { state = SaveSlotState.NewerVersion; return null; }
            if (a == ReadState.Valid) { state = SaveSlotState.Occupied; return current; }
            ReadState b = Read(PathFor(slot, ".bak"), slot, out Record backup);
            if (b == ReadState.NewerVersion) { state = SaveSlotState.NewerVersion; return null; }
            if (b == ReadState.Valid) { state = SaveSlotState.Recovered; return backup; }
            state = a == ReadState.Missing && b == ReadState.Missing ? SaveSlotState.Empty : SaveSlotState.Damaged;
            return null;
        }

        private static ReadState Read(string path, int slot, out Record record)
        {
            record = null;
            try
            {
                string json;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (stream.Length == 0 || stream.Length > MaxFileBytes) return ReadState.Damaged;
                    using (var reader = new StreamReader(stream, Encoding.UTF8)) json = reader.ReadToEnd();
                }
                var header = JsonUtility.FromJson<Envelope>(json);
                if (header == null) return ReadState.Damaged;
                if (header.version > FormatVersion) return ReadState.NewerVersion;
                if (header.version != FormatVersion || string.IsNullOrEmpty(header.content) ||
                    header.checksum != Hash(header.content)) return ReadState.Damaged;
                record = JsonUtility.FromJson<Record>(header.content);
                if (record == null || record.slot != slot || !Guid.TryParseExact(record.runId, "N", out _) ||
                    record.revision < 1 || record.utcTicks < 1 || record.utcTicks > DateTime.MaxValue.Ticks)
                    return ReadState.Damaged;
                Validate(record.data);
                return ReadState.Valid;
            }
            catch (FileNotFoundException) { return ReadState.Missing; }
            catch (DirectoryNotFoundException) { return ReadState.Missing; }
            catch (ArgumentException) { return ReadState.Damaged; }
            catch (InvalidDataException) { return ReadState.Damaged; }
        }

        private void Write(Record record, SaveSlotState previous)
        {
            string content = JsonUtility.ToJson(record);
            string json = JsonUtility.ToJson(new Envelope { version = FormatVersion, content = content,
                checksum = Hash(content) }, true);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            if (bytes.LongLength > MaxFileBytes) throw new InvalidDataException("Save exceeds the size limit.");
            string primary = PathFor(record.slot, ".json");
            string backup = PathFor(record.slot, ".bak");
            // If recovering an older good copy, never rotate the damaged primary into its place.
            Publish(primary, bytes, previous == SaveSlotState.Occupied ? backup : null);
        }

        private void Publish(string target, byte[] bytes, string backup)
        {
            Directory.CreateDirectory(root);
            string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(target)) File.Replace(temp, target, backup, true);
                else File.Move(temp, target);
            }
            finally
            {
                // A failed cleanup must not mask a write error or mark a committed save as failed.
                BestEffortDelete(temp);
            }
        }

        private static void BestEffortDelete(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private string Receipt => Path.Combine(root, "legacy-imported");
        private void EnsureImportReceipt() => WriteMarker(Receipt);
        private void WriteMarker(string path)
        {
            if (!File.Exists(path)) Publish(path, new byte[] { 1 }, null);
        }

        private string PathFor(int slot, string suffix)
        {
            if (slot < 1 || slot > SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(root, "slot-" + slot + suffix);
        }

        private long NowTicks() => utcNow().ToUniversalTime().Ticks;

        private static string Hash(string content)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(content)));
        }

        private static bool IsTicketKind(SavedTicketKind kind) =>
            (int)kind >= (int)SavedTicketKind.Classico && (int)kind <= (int)SavedTicketKind.Diamante;

        private static void Validate(ScratchSaveData data)
        {
            if (data?.economy == null || data.powers == null || data.finale == null || data.grantedTickets == null ||
                data.powers.skills == null) throw new InvalidDataException("Incomplete save.");
            SavedEconomy e = data.economy;
            SavedPowers p = data.powers;
            SavedFinale f = data.finale;
            if (e.balance < 0 || e.totalEarned < 0 || e.winStreak < 0 || e.classicoCompleted < 0 ||
                e.fortunatoCompleted < 0 || e.doratoCompleted < 0 || e.diamanteCompleted < 0 ||
                p.titanCharges < 0 || p.titanRechargeProgress < 0 || p.titanActivations < 0 ||
                p.jollyGuarantees < 0 || p.jollyActivations < 0 || !Enum.IsDefined(typeof(SavedFinalePhase), f.phase) ||
                f.goldCompleted < 0 || f.goldPayout < 0 || f.titanBaseline < 0 || f.jollyBaseline < 0)
                throw new InvalidDataException("Invalid progression values.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SavedSkill skill in p.skills)
                if (skill == null || string.IsNullOrWhiteSpace(skill.id) || skill.level < 1 || !ids.Add(skill.id))
                    throw new InvalidDataException("Invalid or duplicate skill.");
            var grants = new HashSet<SavedTicketKind>();
            foreach (SavedTicketKind grant in data.grantedTickets)
                if (!IsTicketKind(grant) || !grants.Add(grant)) throw new InvalidDataException("Invalid ticket grant.");
            SavedPendingTicket t = data.pendingTicket;
            if (t != null && (int)t.kind == 0 && string.IsNullOrEmpty(t.id) && t.paidPrice == 0 && !t.guaranteedJolly)
                data.pendingTicket = null;
            else if (t != null && (!IsTicketKind(t.kind) || t.paidPrice < 0 || !Guid.TryParseExact(t.id, "N", out _)))
                throw new InvalidDataException("Invalid pending ticket.");
        }

        private static void ValidateTransition(ScratchSaveData before, ScratchSaveData after, SaveCheckpoint why,
            string settledTicketId)
        {
            SavedPendingTicket old = before.pendingTicket, next = after.pendingTicket;
            switch (why)
            {
                case SaveCheckpoint.TicketPurchase:
                    if (old == null && next != null && before.economy.balance - next.paidPrice == after.economy.balance &&
                        before.economy.totalEarned == after.economy.totalEarned &&
                        SameTicketStats(before.economy, after.economy) && SameSkillLevels(before.powers, after.powers)) return;
                    break;
                case SaveCheckpoint.TicketSettlement:
                    if (old != null && old.id == settledTicketId && next == null &&
                        after.economy.balance >= before.economy.balance && after.economy.totalEarned >= before.economy.totalEarned &&
                        SameSkillLevels(before.powers, after.powers)) return;
                    break;
                case SaveCheckpoint.SkillPurchase:
                    if (old == null && next == null && after.economy.balance <= before.economy.balance &&
                        after.economy.totalEarned == before.economy.totalEarned && SameTicketStats(before.economy, after.economy) &&
                        OneSkillIncreased(before.powers, after.powers))
                        return;
                    break;
                case SaveCheckpoint.OptionsExit:
                    if (SameTicket(old, next) && SameEconomy(before.economy, after.economy) &&
                        SameSkillLevels(before.powers, after.powers) && before.finale.phase == after.finale.phase) return;
                    break;
                case SaveCheckpoint.Finale:
                    if (old == null && next == null &&
                        ((before.finale.phase == SavedFinalePhase.NotStarted && after.finale.phase == SavedFinalePhase.InProgress &&
                          SameEconomy(before.economy,after.economy) && SameSkillLevels(before.powers,after.powers)) ||
                         (before.finale.phase != SavedFinalePhase.Completed && after.finale.phase == SavedFinalePhase.Completed)))
                        return;
                    break;
            }
            throw new InvalidOperationException("Invalid transition for " + why + ".");
        }

        private static bool SameEconomy(SavedEconomy a, SavedEconomy b) =>
            a.balance == b.balance && a.totalEarned == b.totalEarned && SameTicketStats(a, b);

        private static bool SameTicketStats(SavedEconomy a, SavedEconomy b) =>
            a.winStreak == b.winStreak && a.classicoCompleted == b.classicoCompleted && a.fortunatoCompleted == b.fortunatoCompleted &&
            a.doratoCompleted == b.doratoCompleted && a.diamanteCompleted == b.diamanteCompleted;

        private static bool SameTicket(SavedPendingTicket a, SavedPendingTicket b) =>
            a == null ? b == null : b != null && a.id == b.id && a.kind == b.kind &&
            a.paidPrice == b.paidPrice && a.guaranteedJolly == b.guaranteedJolly;

        private static bool SameSkillLevels(SavedPowers before, SavedPowers after)
        {
            if (before.skills.Count != after.skills.Count) return false;
            foreach (SavedSkill skill in after.skills)
                if (Level(before, skill.id) != skill.level) return false;
            return true;
        }

        private static bool OneSkillIncreased(SavedPowers before, SavedPowers after)
        {
            foreach (SavedSkill skill in before.skills)
                if (Level(after, skill.id) < skill.level) return false;
            int increased = 0;
            foreach (SavedSkill skill in after.skills)
            {
                int delta = skill.level - Level(before, skill.id);
                if (delta > 1 || delta < 0) return false;
                if (delta == 1) increased++;
            }
            return increased == 1;
        }

        private static int Level(SavedPowers data, string id)
        {
            foreach (SavedSkill skill in data.skills)
                if (skill.id == id) return skill.level;
            return 0;
        }
    }
}
