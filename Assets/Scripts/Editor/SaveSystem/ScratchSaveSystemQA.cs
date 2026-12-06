using System;
using System.Collections.Generic;
using System.IO;
using Scratchaholic.Saves;
using UnityEditor;
using UnityEngine;

public static class ScratchSaveSystemQA
{
    [MenuItem("Tools/Scratch to Riches/QA/Verify isolated save system")]
    public static void Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "Scratchaholic-SaveQA-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        int passed = 0;
        try
        {
            Case("Slots, empty-only creation, reload and isolation", "slots", store =>
            {
                Check(store.ListSlots().Length == 3 && store.Load(1).State == SaveSlotState.Empty, "three empty slots");
                store.CreateNew(1, 150);
                store.CreateNew(3, 900);
                var reopened = store.Load(1);
                Check(reopened.CanContinue && reopened.Data.economy.balance == 150 && reopened.Revision == 1, "slot one");
                Check(reopened.Data.pendingTicket.kind == SavedTicketKind.Classico &&
                    reopened.Data.pendingTicket.paidPrice == 0, "new game begins at free Classico");
                Check(store.Load(2).State == SaveSlotState.Empty && store.Load(3).Data.economy.balance == 900, "isolation");
                Expect<InvalidOperationException>(() => store.CreateNew(1));
            });
            Case("Atomic purchase, resume and one-time settlement", "ticket", store =>
            {
                var ready = FinishFirst(store);
                var next = store.Load(1).Data;
                next.economy.balance -= 30;
                next.pendingTicket = ScratchSaveStore.NewTicket(SavedTicketKind.Dorato, 30, true);
                var paid = store.Commit(ready, next, SaveCheckpoint.TicketPurchase);
                string id = paid.Data.pendingTicket.id;
                var reloaded = store.Load(1);
                Check(reloaded.Data.economy.balance == 70 && reloaded.Data.pendingTicket.id == id &&
                    reloaded.Data.pendingTicket.guaranteedJolly, "receipt and balance saved together");
                string json = File.ReadAllText(Path.Combine(root, "ticket", "slot-1.json"));
                Check(!json.Contains("symbols") && !json.Contains("scratchedCells"), "no symbols or grattata persisted");
                var award = store.Load(1).Data;
                award.pendingTicket = null;
                award.economy.balance += 80;
                award.economy.totalEarned += 80;
                award.economy.doratoCompleted++;
                Expect<InvalidOperationException>(() => store.Commit(paid, award, SaveCheckpoint.TicketSettlement,
                    Guid.NewGuid().ToString("N")));
                var settled = store.Commit(paid, award, SaveCheckpoint.TicketSettlement, id);
                Expect<InvalidOperationException>(() => store.Commit(paid, award, SaveCheckpoint.TicketSettlement, id));
                Expect<InvalidOperationException>(() => store.Commit(settled, award, SaveCheckpoint.TicketSettlement, id));
                Check(store.Load(1).Data.economy.balance == 150 && store.Load(1).Data.economy.doratoCompleted == 1,
                    "settlement persisted once with no pending ticket");
            });
            Case("Skill, options-exit and completed finale checkpoints", "checkpoints", store =>
            {
                var ready = FinishFirst(store);
                var purchase = store.Load(1).Data;
                purchase.economy.balance -= 20;
                Expect<InvalidOperationException>(() => store.Commit(ready, purchase, SaveCheckpoint.SkillPurchase));
                Check(store.Load(1).Data.economy.balance == 100, "no partial debit");
                purchase.powers.skills.Add(new SavedSkill { id = "G08", level = 1 });
                purchase.powers.titanCharges = 1;
                purchase.finale.phase = SavedFinalePhase.InProgress;
                var bought = store.Commit(ready, purchase, SaveCheckpoint.SkillPurchase);
                Check(bought.Data.economy.balance == 80 && bought.Data.powers.titanCharges == 1 &&
                    bought.Data.powers.skills.Count == 1, "skill and wallet in one save");
                var optionSave = store.Commit(bought, bought.Data, SaveCheckpoint.OptionsExit);
                Check(optionSave.Revision == bought.Revision + 1, "explicit options exit");
                optionSave.Data.finale.phase = SavedFinalePhase.Completed;
                var finale = store.Commit(optionSave, optionSave.Data, SaveCheckpoint.Finale);
                Check(store.Load(1).Data.finale.phase == SavedFinalePhase.Completed, "finale survives reload");
                Expect<InvalidOperationException>(() => store.Commit(finale, finale.Data, SaveCheckpoint.Finale));
            });
            Case("Corrupt primary recovery, preserving backup and rejecting newer formats", "repair", store =>
            {
                FinishFirst(store);
                string folder = Path.Combine(root, "repair");
                string primary = Path.Combine(folder, "slot-1.json");
                string backup = Path.Combine(folder, "slot-1.bak");
                File.WriteAllText(primary, "{broken");
                var recovered = store.Load(1);
                Check(recovered.State == SaveSlotState.Recovered && recovered.Revision == 1, "fallback to backup");
                string originalBackup = File.ReadAllText(backup);
                store.Commit(recovered, recovered.Data, SaveCheckpoint.OptionsExit);
                Check(File.ReadAllText(backup) == originalBackup && store.Load(1).State == SaveSlotState.Occupied,
                    "repair does not destroy valid backup");
                File.WriteAllText(primary, "{\"version\":999}");
                Check(store.Load(1).State == SaveSlotState.NewerVersion, "do not fall back over a newer version");
                Expect<InvalidOperationException>(() => store.CreateNew(1));
                File.WriteAllText(primary, "{}");
                File.WriteAllText(backup, "{}");
                Check(store.Load(1).State == SaveSlotState.Damaged, "no silent reset when both copies fail");
            });
            Case("Delete does not resurrect backup and slot can be reused", "delete", store =>
            {
                var saved = FinishFirst(store);
                string folder = Path.Combine(root, "delete");
                string backupPath = Path.Combine(folder, "slot-1.bak");
                string staleBackup = File.ReadAllText(backupPath);
                store.DeleteConfirmed(saved);
                File.WriteAllText(backupPath, staleBackup); // Simulated interruption before cleanup.
                Check(store.Load(1).State == SaveSlotState.Empty, "deletion marker masks stale backup");
                var fresh = store.CreateNew(1);
                Check(fresh.RunId != saved.RunId && fresh.Data.economy.balance == 0, "explicit reuse");
                Expect<InvalidOperationException>(() => store.DeleteConfirmed(saved));
                Check(!File.Exists(backupPath), "no backup from previous run");
            });
            Case("Legacy projection and one-time import into the first free slot", "legacy", store =>
            {
                var values = new Dictionary<string, int> { ["STR_M5_Wallet"] = 64, ["STR_V2_Skill_0"] = 2,
                    ["STR_GDDV2_Skill_G08"] = 1, ["STR_GDDV2_TitanCharges"] = 1,
                    ["STR_GDDV2_FinalRuleVersion"] = 3, ["STR_GDDV2_DemoCapstoneActive"] = 1,
                    ["STR_GDDV2_DemoGoldTickets"] = 4 };
                var source = ScratchLegacySaveReader.Capture(
                    (k, fallback) => values.TryGetValue(k, out int result) ? result : fallback,
                    (k, fallback) => k == "STR_M5_TotalEarned" ? "400" : fallback,
                    new Dictionary<string, int> { ["G01"] = 3, ["G08"] = 1 });
                Check(source.powers.skills.Count == 2 && source.finale.goldCompleted == 4 &&
                    source.pendingTicket == null, "mapped existing format without inventing a pending ticket");
                Check(ScratchLegacySaveReader.Capture((_, f) => f, (_, f) => f,
                    new Dictionary<string, int>(), 100) == null, "fresh defaults do not masquerade as a save");
                store.CreateNew(1);
                Check(store.TryImportLegacy(source, out int number) && number == 2, "import into free slot");
                var imported = store.Load(2);
                Check(imported.Data.economy.totalEarned == 400 && imported.Data.economy.balance == 64,
                    "legacy wallet retained");
                File.Delete(Path.Combine(root, "legacy", "legacy-imported"));
                Check(!store.TryImportLegacy(source, out _), "recover interrupted import receipt");
                store.DeleteConfirmed(imported);
                Check(!store.TryImportLegacy(source, out _), "deleted imported save does not come back");
            });
            Case("Failed staged write preserves last committed state", "io", store =>
            {
                var ready = FinishFirst(store);
                string folder = Path.Combine(root, "io");
                string backup = Path.Combine(folder, "slot-1.bak");
                File.Delete(backup);
                Directory.CreateDirectory(backup); // Prevent atomic replacement from creating its backup.
                var next = store.Load(1).Data;
                next.economy.balance -= 10;
                next.pendingTicket = ScratchSaveStore.NewTicket(SavedTicketKind.Fortunato, 10, false);
                bool threw = false;
                try { store.Commit(ready, next, SaveCheckpoint.TicketPurchase); }
                catch (IOException) { threw = true; }
                catch (UnauthorizedAccessException) { threw = true; }
                Check(threw, "publish must fail");
                var previous = store.Load(1);
                Check(previous.Revision == ready.Revision && previous.Data.economy.balance == 100 &&
                    previous.Data.pendingTicket == null, "failed publish left the old state intact");
            });
            Debug.Log("ScratchSaveSystemQA PASS: " + passed + " scenarios.");
        }
        finally
        {
            // The path is freshly created by this method and never points to a game save.
            Directory.Delete(root, true);
        }

        void Case(string name, string folder, Action<ScratchSaveStore> run)
        {
            run(new ScratchSaveStore(Path.Combine(root, folder)));
            passed++;
            Debug.Log("ScratchSaveSystemQA OK: " + name);
        }
    }

    private static ScratchSaveSlot FinishFirst(ScratchSaveStore store)
    {
        var initial = store.CreateNew(1, 100);
        string id = initial.Data.pendingTicket.id;
        initial.Data.pendingTicket = null;
        initial.Data.economy.classicoCompleted++;
        return store.Commit(initial, initial.Data, SaveCheckpoint.TicketSettlement, id);
    }

    private static void Check(bool success, string label)
    {
        if (!success) throw new InvalidOperationException("ScratchSaveSystemQA: " + label);
    }

    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException("ScratchSaveSystemQA expected " + typeof(T).Name);
    }
}
