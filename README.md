# Scratchaholic!

Unity incremental scratch-ticket game. Development continues on `main`.

## Project layout

- Build scene order: MainMenuPrototype (CRT opening), then ScratchToRiches (game). ScratchTicketLab remains an Editor-only validation scene.
- `Assets/Scripts/Runtime/`: Game, Scratching, Tickets, Economy, Progression, Presentation, UI, Effects, Diagnostics.
- `Assets/Scripts/Editor/`: Autoplay, Recording, QA, Baking, TicketLab, Maintenance. All original script GUIDs are preserved.
- `Assets/Resources/Skills/`: 90 authoritative ScriptableObject definitions, including 25 demo abilities. Do not duplicate them as JSON.
- `Assets/Art/`: existing art families; approved skill artwork, ticket family and vintage design system retain their established paths.
- `Design/`: current design references; `Docs/SkillLocalization/`: approved copy; `Docs/History/` and `Docs/Milestones/`: historical material.
- `QA/`: static and C# domain regression, report validation, current Unity QA guides and baseline.

## Maintenance and QA

The game uses a scene-authored UI; never construct the production interface at runtime. Both production scenes are tracked. Keep the Editor lab and autoplay isolated from production builds.

1. Open `Assets/Scenes/ScratchToRiches.unity` in Edit Mode and save.
2. Run `Tools > Scratch to Riches > Maintenance > Audit unused legacy assets` or `Clean unused legacy assets`. The latter bakes Options V4 if needed, protects all saved scene/asset dependencies and literal/dynamic C# references, reports candidates and asks before deleting.
3. Run `Tools > Scratch to Riches > QA completo - multilingue e pulizia` for the combined localization, Options V4 and cleanup smoke test. Keep the full autoplay, independent CRT/skill-tree QA and manual recording for deeper regressions.
4. Commit the saved scene and verified asset removals.

Offline:
```bash
python QA/verify_demo_regression.py --static
python QA/test_pick_economy.py
dotnet run --project QA/DomainChecks/DomainChecks.csproj --configuration Release
```
For the full autoplay report validator, see [QA guide](QA/README.md). Historical design and implementation notes are in [DevelopmentLog](Docs/History/DevelopmentLog.md).

## Scope

Cleanup removes unreferenced assets, retired UI and dead code without changing gameplay, skill definitions, player saves, retained scene object IDs or CRT. The old S02 visual-only prototype and obsolete asset-generation workflows are removed from the current tree, recoverable in Git history. Do not remove locked full-game skills or currently authored dependencies merely because the demo cannot purchase them.
