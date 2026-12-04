# QA and regression

The current catalog lives in `Assets/Resources/Skills/*.asset` (90 included definitions, 25 demo abilities). External tests read the actual assets and find relocated C# partials by unique filename. Historical baseline figures must not be mistaken for current demo requirements.

## Current tests to keep

- Combined smoke/integration QA: `Tools > Scratch to Riches > QA completo - multilingue e pulizia`. Includes prior Options V4 checks (approved 63/63), cleanup integrity, Italian/English scene text, all 90 skill detail views and a real scratch/settlement. See [OPTIONS_QA.md](OPTIONS_QA.md).
- CRT: [CRT_QA.md](CRT_QA.md), approved V9.
- Scratch gameplay: [GRATTATURA.md](GRATTATURA.md).
- Unity selection and skill tree QA, current scene/HUD/ticket audits, modular and branch regression; autoplay and manual recording remain available.
- Ticket lab and geometry checks: `python QA/Visual/test_vintage_family.py` (Pillow and NumPy required).
- Static catalog and scene: `python QA/verify_demo_regression.py --static`.
- Probability/economy model: `python QA/test_pick_economy.py`.
- Production C# policies: `dotnet run --project QA/DomainChecks/DomainChecks.csproj --configuration Release`.

The old S02 art generator, mutating visual polish, geometry print-only inspector and hard-coded YAML HUD audit were retired; the active static audit checks stable scene IDs and references without hard-coding every individual object ID. Unity rendering still needs the actual editor.

## Full gameplay

In Unity use the full demo progression autoplay at 1x with a new seed, no QA credit, and no manual intervention. Preserve all four reports and validate with:

```bash
python QA/verify_demo_regression.py --summary summary.txt --checks checks.csv --tickets tickets.csv --progression progression.csv
```

The current validator expects 28 purchases / 25 skills, natural tickets, zero failed checks, finale goals and target 20–25 minutes. The historical 23 November baseline (21:21.52, 24 abilities, 26 purchases) remains [here](Baselines/DemoV3_2026-11-23.json), not as a demand that all seeds produce the same results.

## Maintenance

Run the Editor Maintenance asset audit/cleanup after the approved options scene is saved. The report lists each candidate, dependency-protected asset and deletion. Keep active art and locked full-game content. Confirm the full project still imports and run relevant Unity QA before shipping.
