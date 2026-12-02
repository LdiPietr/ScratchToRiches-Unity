# Grattatura – QA operativo

1. In Edit Mode: Tools > Scratch to Riches > QA Grattatura - funzionale.
   Component-level checks on the actual skill tree and cell manager; isolated in-memory save.
   CSV: persistentDataPath/GrattaturaQA/<run>/grattatura_checks.csv.
2. Open and save ScratchToRiches.unity; Tools > Scratch to Riches > Audit albero potenziamenti (video + report).
   Existing visual test covers the four states, compact G cards, details and acquisition. Keep it.
3. For real gestures and game feel use the existing Autoplay and its video capture, and manual checks.
   The component QA does not assert pixel trajectories, keyboard toggling, first-cell/first-touch timing,
   continuous-drag routing or actual threshold crossing. Do not treat its PASS as a Play Mode acceptance.
4. Keep Test regressione MODULAR and all autoplay/recording helpers unchanged.
   Keep the current ticket/HUD/scene audits; they exercise separate systems.

Removed only the legacy S02 prototype visual audit (its scene is not the shipping scene).
No UI generation, no bake, no gameplay changes.
