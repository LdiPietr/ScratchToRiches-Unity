# Scratchaholic: isolated save module

The runtime classes under `Assets/Scripts/Runtime/SaveSystem` are opt-in. No scene,
menu, gameplay component, settings path, or legacy preference is modified by
adding or importing these scripts. No persistent files are written until an
explicit create, commit, import or delete call. Design target for this module:
desktop single-player, one writer, three slots.

## Integration contract for later

- Read `ListSlots` for Continue and New Game. Continue loads only occupied or
  recovered slots; show recovery/damage rather than silently resetting. Compute
  the displayed ticket unlock from the same progression rules as gameplay;
  `grantedTickets` stores only independent grants. Keep game options global.
- New Game requires an empty slot and creates a free pending Classico immediately.
  UI confirms deletion separately before calling `DeleteConfirmed`; then the
  chosen slot can be reused. A deletion marker prevents recovery of an old backup.
- Restore wallet, counters, stable skill IDs, powers and finale from the slot.
  If there is a pending ticket, launch it directly with the stored kind, price
  and guarantee; always generate new symbols and never charge it again. Otherwise
  go to ticket selection. Do not persist scratched cells, symbols, or a seed.
- Calculate each new state through gameplay rules, then commit the complete state
  before publishing the result to the UI (or restore the old state on I/O failure).
  Use the returned slot token for the next commit. Purchases, settled tickets
  (identified by their pending ticket ID), finale completion, and all exits from
  Options are explicit checkpoints. No timer or first-scratch writes.
- Complete the finale in the same commit as the winning ticket or through the
  explicit finale checkpoint if there is no pending ticket. Then offer continuing
  with ticket selection, returning to main menu, or exiting, without replaying
  or paying the finale twice.
- If enabling legacy import, call `ScratchLegacySaveReader.Capture` with the
  existing preference readers, catalog IDs/ranks and starting balance, then
  `TryImportLegacy`. It never rewrites preferences, never replaces an occupied
  slot and does not invent a pending ticket. Leave the source available.
- Future narrative and automation data should be added via an explicit format
  migration when these systems exist. Cloud and WebGL storage are not enabled.

## Validation

Editor: **Tools > Scratch to Riches > QA > Verify isolated save system**.
Batch: `-batchmode -nographics -executeMethod ScratchSaveSystemQA.Run -quit`.
Tests use freshly created temporary locations outside the player's save folder.
