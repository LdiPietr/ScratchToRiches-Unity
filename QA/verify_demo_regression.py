#!/usr/bin/env python3
"""Scratch to Riches: static and Unity-report regression checks (standard library only).

Static: python QA/verify_demo_regression.py --static
Unity:  python QA/verify_demo_regression.py --summary summary.txt \
           --checks checks.csv --tickets tickets.csv --progression progression.csv

The baseline is an observed run, NOT an expectation of identical RNG or timestamps.
"""
import argparse
import csv
import json
import re
import sys
from pathlib import Path
from project_source import read_script, load_skills

ROOT = Path(__file__).resolve().parents[1]
BASELINE = ROOT / "QA" / "Baselines" / "DemoV3_2026-11-23.json"
errors = []


def check(condition, message):
    if not condition:
        errors.append(message)


def read_csv(path):
    with Path(path).open(encoding="utf-8-sig", newline="") as handle:
        return list(csv.DictReader(handle, delimiter=";"))


def check_static():
    skills = load_skills()
    by_id = {skill["id"]: skill for skill in skills}
    check(len(skills) == 90 and len(by_id) == 90, "Catalog must have 90 unique included ScriptableObjects")
    demo = {s["id"] for s in skills if s["demoEligible"]}
    check(len(demo) == 25, "25 demo abilities required")
    check(set(by_id) == {f"{b}{n:02}" for b in "GCEF" for n in range(1,21)} |
          {f"A{n:02}" for n in range(1,11)}, "Catalog identity/branch coverage changed")
    state = {}
    def visit(sid):
        if state.get(sid) == 1:
            check(False, "Circular skill dependency: " + sid)
            return
        if state.get(sid) == 2:
            return
        state[sid] = 1
        item = by_id[sid]
        check(item["maxLevel"] > 0 and item["initialPrice"] > 0 and 1 <= item["chapter"] <= 8,
              "Invalid skill values: " + sid)
        for rule in filter(None, item["prerequisites"].split(";")):
            parent, level = rule.split(":")
            check(parent in by_id, "Unknown prerequisite " + rule + " for " + sid)
            if parent in by_id:
                check(0 < int(level) <= by_id[parent]["maxLevel"], "Invalid prerequisite level: " + rule)
                visit(parent)
        state[sid] = 2
    for sid in by_id:
        visit(sid)
    required = {"C01":"", "C03":"C01:1", "C02":"C03:1", "C04":"C02:1",
                "C05":"C04:1", "C06":"C05:1", "C11":"C01:1", "G08":"G07:1;G05:1;C05:1"}
    for sid, prereq in required.items():
        check(sid in by_id and by_id[sid]["prerequisites"] == prereq,
              "Changed demo prerequisite: " + sid)
    for field, gates in [("requiredFortunato", {"E06":16,"G07":19,"C04":22,"C05":24}),
                         ("requiredGold", {"G08":5,"F02":8,"C06":11,"F03":14,"F04":17})]:
        for sid, target in gates.items():
            check(by_id[sid][field] == target, "Changed earned-ticket gate: " + sid)
    check(by_id["C11"]["maxLevel"] == 2 and "C11" in demo, "C11 must remain a two-level demo perk")
    code = read_script("ScratchAutoplayWindow.cs")
    match = re.search(r"FullDemoPlan\s*=\s*\{(.*?)\};", code, re.S)
    plan = [m[0]+m[1:].zfill(2) for m in re.findall(r"ScratchSkillTree\.SkillId\.([GCEF]\d+)", match[1] if match else "")]
    check(len(plan) == 28 and set(plan) == demo, "Autoplay must purchase all 25 demo abilities in 28 steps")
    owned = {}
    for sid in plan:
        if sid not in by_id:
            check(False, "Unknown autoplay ability: " + sid)
            continue
        skill = by_id[sid]
        for rule in filter(None, skill["prerequisites"].split(";")):
            parent, level = rule.split(":")
            check(owned.get(parent, 0) >= int(level), "Autoplay buys " + sid + " before " + rule)
        owned[sid] = owned.get(sid, 0) + 1
        check(owned[sid] <= skill["maxLevel"], "Autoplay exceeds maximum level: " + sid)
    for source, tokens in {
        "ScratchGameManager.cs": ["FinalGoldPayoutTarget = 15000", "FinalGoldMinTickets = 8",
                                  "PickLimitFromPerk(", "TryInspectCell(ScratchCell cell)"],
        "ScratchSkillTree.cs": ["ScratchPurchasePolicy.Evaluate(", "SkillEffectEngine.Evaluate("],
        "ScratchEconomyManager.cs": ["ScratchRewardPolicy.Calculate("],
        "ScratchSymbolManager.cs": ["ScratchMatchEvaluator.Evaluate("],
        "ScratchSkillCatalogV2.cs": ['Resources.LoadAll<ScratchSkillDefinition>("Skills")'],
        "ScratchOptionsMenuBaker.cs": ["TryBake()", "ValidateAuthored(", "OptionsV4_Logo"],
        "ScratchOptionsMenuQA.cs": ["V4_CENTER_EN", "V4_CENTER_IT", "HAMBURGER_ART_MATCH"],
        "ScratchCRTQA.cs": ["V9_FINE_DETAIL_CONFIG"],
        "ScratchGameFeelQA.cs": ["StartSkillTree()", "STR.OptionsQA.Pending"],
    }.items():
        text = read_script(source)
        check(all(token in text for token in tokens), "Missing active production or QA wiring: " + source)
    for name in ("ScratchToRiches", "ScratchTicketLab"):
        scene = (ROOT / "Assets/Scenes" / (name + ".unity")).read_text(encoding="utf-8-sig")
        ids = re.findall(r"^--- !u!\d+ &(-?\d+)", scene, re.M)
        id_set = set(ids)
        check(len(ids) == len(id_set), "Duplicate serialized object ID in " + name)
        for field in ("component", "m_GameObject", "m_Father"):
            refs = re.findall(r"^ *-?\s*" + field + r": \{fileID: (-?\d+)\}", scene, re.M)
            check(all(ref == "0" or ref in id_set for ref in refs), "Broken local " + field + " in " + name)
        check(len(re.findall(r"^  m_Name: Cell_\d+$", scene, re.M)) == 25, name + " must keep 25 authored cells")
        if name == "ScratchToRiches":
            nodes = re.findall(r"^  m_Name: MapSkillNode_([GCEFA]\d{2})$", scene, re.M)
            check(len(nodes) == 90 and set(nodes) == set(by_id), "Main scene catalog nodes do not match definitions")
            if "OptionsV4_Logo" not in scene:
                print("WARNING: Options V4 scene is not yet committed. Run the editor baker before shipping.")
            else:
                check("m_Name: OptionsOverlay" in scene and "m_Name: CloseOptions" in scene,
                      "Incomplete authored Options V4 scene")
    build = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8-sig")
    check("path: Assets/Scenes/ScratchToRiches.unity" in build, "Main build scene missing")
    check("S02_VintageLottery.unity" not in build, "Retired prototype entered build")
    scripts = ROOT / "Assets/Scripts"
    for script in scripts.rglob("*.cs"):
        check(script.with_suffix(".cs.meta").is_file(), "Missing script meta: " + str(script))
    guids = {}
    for meta in (ROOT / "Assets").rglob("*.meta"):
        m = re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(encoding="utf-8-sig"), re.M)
        if m:
            check(m[1] not in guids, "Duplicate GUID: " + str(meta) + " / " + str(guids.get(m[1])))
            guids[m[1]] = meta
    print(f"Checked {len(skills)} definitions, {len(demo)} demo skills, {len(plan)} autoplay steps, {len(guids)} asset GUIDs.")


def check_unity_logs(summary_path, checks_path, tickets_path, progression_path, base):
    text = Path(summary_path).read_text(encoding="utf-8-sig")
    fields = dict(line.split(": ", 1) for line in text.splitlines() if ": " in line)
    def field(name):
        return fields.get(name, "").strip()
    def number(name):
        return float(field(name).split("/")[0].strip())

    check(field("Stato").startswith("COMPLETATO"), "Unity test did not finish")
    check(field("Modalita'") == "ProgressioneDemoCompleta", "Wrong test mode")
    check(field("DemoFinished reale") == "True", "DemoFinished is false")
    check(field("Credito QA incluso") == "False", "QA coins were enabled")
    check(field("Durata non accelerata artificialmente") == "True", "Speed changed")
    check(field("Acquisti completati") == "28/28", "Not all 28 purchases")
    check(field("Skill demo possedute") == "25/25", "Not all 25 skills")
    check(number("Biglietti con combinazione forzata") == 0, "Forced outcomes detected")
    check(number("Biglietti con combinazione NON forzata") ==
          number("Biglietti giocati totali"), "Not every ticket was natural")
    check(number("Check KO") == 0, "Unity reported failed assertions")
    check(number("Check OK") > 0, "Unity assertions missing")
    check(20 * 60 <= number("Durata reale (s)") <= 25 * 60,
          "Duration outside 20-25 minute demo target")
    check(number("Dorati finali") >= 8, "Insufficient final Gold tickets")
    check(number("Incassi Dorati finali") >= 15000, "Final earnings below 15000")
    check(field("Potere finale attivato") == "True", "Final power not activated")
    check(number("Ispezioni C06") > 0, "C06 was not exercised")
    check(number("Gestualita' Titanico G08") > 0, "G08 was not exercised")
    check(number("Jolly grattati") > 0, "No real joker scratched")

    checks = read_csv(checks_path)
    check(bool(checks) and all(row["result"] == "PASS" for row in checks),
          "checks.csv contains failures or is empty")
    check(len(checks) == int(number("Check OK")), "check count and summary disagree")

    history = read_csv(progression_path)
    purchases = [row for row in history if row["event"] == "SKILL_PURCHASED"]
    settled = [row for row in history if row["event"] == "TICKET_SETTLED"]
    check(len(purchases) == 28 and len(set(row["skill_id"] for row in purchases)) == 25,
          "Progression CSV purchase count mismatch")
    check(len(settled) == int(number("Biglietti giocati totali")),
          "Settled ticket count mismatch")
    check(any(row["event"] == "DEMO_FINISHED" for row in history), "End event missing")
    # These are earned-ticket milestones, not timers. Validate at purchase time,
    # not only against the final totals (which could conceal an early purchase).
    required_fortunato = {"E06": 16, "G07": 19, "C04": 22, "C05": 24}
    required_gold = {"G08": 5, "F02": 8, "C06": 11, "F03": 14, "F04": 17}
    completed = {"Fortunato": 0, "Gold": 0}
    for row in history:
        if row["event"] == "TICKET_SETTLED" and row["kind"] in completed:
            completed[row["kind"]] += 1
        if row["event"] != "SKILL_PURCHASED":
            continue
        sid = row["skill_id"]
        if sid in required_fortunato:
            check(completed["Fortunato"] >= required_fortunato[sid],
                  sid + " bought before Fortunato goal")
        if sid in required_gold:
            check(completed["Gold"] >= required_gold[sid],
                  sid + " bought before Gold goal")
    check(completed["Fortunato"] >= 24, "Fewer than 24 Fortunato tickets")
    check(completed["Gold"] >= 25, "Fewer than 25 total Gold tickets")
    milestones = {row["skill_id"]: float(row["elapsed_s"]) for row in purchases}
    sequence = ["C01", "C03", "C02", "G07", "C04", "C05", "G08", "C06", "F04"]
    check(all(x in milestones for x in sequence) and
          all(milestones[a] < milestones[b] for a, b in zip(sequence, sequence[1:])),
          "Unity milestone order changed")

    events = read_csv(tickets_path)
    finished = [row for row in events if row["event"] in ("TICKET_END", "FARM_TICKET_END")]
    check(len(finished) == len(settled), "tickets.csv settlement count mismatch")
    check(all(row.get("pattern") == "Random" for row in finished),
          "Nonrandom ticket pattern in tickets.csv")
    print("Current: %.2f minutes, %d tickets, %d checks" %
          (number("Durata reale (s)") / 60, len(settled), len(checks)))
    print("Baseline: %.2f minutes, %d tickets, %d checks" %
          (base["duration_seconds"] / 60, base["tickets"]["total"],
           base["checked_assertions"]["passed"]))
    print("Time changes between seeds are NOT themselves regressions.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--static", action="store_true", help="Check source catalog and QA wiring")
    for name in ("summary", "checks", "tickets", "progression"):
        parser.add_argument("--" + name, type=Path)
    args = parser.parse_args()
    base = json.loads(BASELINE.read_text(encoding="utf-8"))
    paths = [args.summary, args.checks, args.tickets, args.progression]
    if args.static or not any(paths):
        check_static()
    if any(paths):
        if not all(paths):
            parser.error("Specify all four Unity report paths together")
        check_unity_logs(*paths, base)
    if errors:
        print("DEMO REGRESSION FAIL:")
        for item in errors:
            print("  - " + item)
        return 1
    print("DEMO REGRESSION PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
