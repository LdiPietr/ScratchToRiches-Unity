#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static partial class ScratchGameFeelQA
{
    private static string Safe(string s) => (s ?? "").Replace(";", ",").Replace("\r", " ").Replace("\n", " ");
    private static string Num(float x) => x.ToString("F2", CultureInfo.InvariantCulture);
    private static T Ref<T>(SerializedObject so, string field) where T : UnityEngine.Object =>
        so.FindProperty(field)?.objectReferenceValue as T;
    private static void TreeCheck(string name, bool ok, string detail)
    {
        rows.Add(name + ";" + (ok ? "PASS" : "FAIL") + ";" + Safe(detail));
    }
    private static void TreeStage(string name, bool ok)
    {
        TreeCheck(name, ok, "stage");
        if (ok) passed++;
        Save();
    }
    private static IEnumerator TreeShot(string name)
    {
        yield return Hold(.6f);
        ScreenCapture.CaptureScreenshot(Path.Combine(directory, name + ".png"));
        yield return Hold(.5f);
    }
    private static bool TextFits(TMP_Text t)
    {
        if (t == null || !t.gameObject.activeInHierarchy) return false;
        t.ForceMeshUpdate();
        return !t.isTextOverflowing && !string.IsNullOrWhiteSpace(t.text);
    }
    private static IEnumerator RunSkillTree()
    {
        var ui = game.GetComponent<ScratchSkillTreeUI>();
        if (ui == null || !flow.CanOpenShop) { Finish("Mappa non disponibile"); yield break; }
        var so = new SerializedObject(ui);
        var nav = Ref<ScratchRadialMapNavigation>(so, "navigation");
        var links = Ref<ScratchRadialLinks>(so, "radialLinks");
        var title = Ref<TMP_Text>(so, "selectedTitle");
        var desc = Ref<TMP_Text>(so, "selectedDescription");
        var status = Ref<TMP_Text>(so, "statusLabel");
        var banner = Ref<TMP_Text>(so, "pageLabel");
        var nucleus = Ref<TMP_Text>(so, "nucleusLabel");
        var jump = Ref<Button>(so, "availableJumpButton");
        var core = Ref<Button>(so, "nucleusButton");
        if (nav == null || links == null || title == null || desc == null || status == null ||
            banner == null || nucleus == null || jump == null || core == null)
        { Finish("Riferimenti mappa mancanti"); yield break; }
        var ns = new SerializedObject(nav);
        var content = Ref<RectTransform>(ns, "content");
        var viewport = Ref<RectTransform>(ns, "viewport");
        var plus = Ref<Button>(ns, "zoomInButton");
        var minus = Ref<Button>(ns, "zoomOutButton");
        if (content == null || viewport == null || plus == null || minus == null)
        { Finish("Riferimenti navigazione mancanti"); yield break; }
        var nodes = new Dictionary<string, ScratchHoldToBuy>();
        int duplicates = 0, initialOutlines = nav.GetComponentsInChildren<Outline>(true).Length;
        foreach (var hold in nav.GetComponentsInChildren<ScratchHoldToBuy>(true))
        {
            if (string.IsNullOrEmpty(hold.StableSkillId)) continue;
            if (nodes.ContainsKey(hold.StableSkillId)) duplicates++;
            else nodes.Add(hold.StableSkillId, hold);
        }
        // Direct diagnostic entry; not a claim that the reward popup path works.
        flow.OpenShop();
        yield return Hold(2f);
        bool opened = flow.ShopContentVisible;
        TreeStage("OPEN_DIAGNOSTIC", opened);
        if (!opened) { Finish("Apertura diagnostica fallita"); yield break; }
        rows.Add("ENTRY;INFO;direct OpenShop diagnostic; reward-popup entry not tested");
        rows.Add("VIEW;INFO;screen=" + Screen.width + "x" + Screen.height + "|viewport=" +
            Num(viewport.rect.width) + "x" + Num(viewport.rect.height) + "|zoom=" + Num(nav.Zoom));
        yield return TreeShot("00_initial");

        bool catalog = duplicates == 0 && nodes.Count == 90 && ScratchSkillCatalogV2.All.Count == 90 &&
            !links.raycastTarget && viewport.GetComponent<RectMask2D>() != null;
        int demo = 0, edges = 0, overlaps = 0, misaligned = 0;
        var geometry = new List<KeyValuePair<string, Rect>>();
        var manifest = new List<string> {
            "id;branch;title;demo;chapter;level;max_level;price;status;prerequisites;x;y;width;height;position_error;icon;description;hover_fits"
        };
        foreach (var entry in ScratchSkillCatalogV2.All)
        {
            if (entry.demoEligible) demo++;
            if (!nodes.TryGetValue(entry.id, out var node))
            { catalog = false; TreeCheck("NODE_" + entry.id, false, "missing"); continue; }
            var rt = node.GetComponent<RectTransform>();
            var icon = node.transform.Find("Icon")?.GetComponent<Image>();
            var label = node.GetComponentInChildren<TMP_Text>(true);
            var hold = new SerializedObject(node);
            var fill = Ref<Image>(hold, "progressFill");
            bool valid = rt != null && node.gameObject.activeInHierarchy && icon != null &&
                icon.sprite != null && label != null && fill != null && !fill.raycastTarget &&
                Mathf.Abs(rt.rect.width - rt.rect.height) < .1f;
            if (rt == null) { catalog = false; continue; }
            Vector2 local = content.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
            float error = Vector2.Distance(local, ScratchRadialLinks.PositionOf(entry.id));
            if (error > 2f) misaligned++;
            var corners = new Vector3[4]; rt.GetWorldCorners(corners);
            Vector2 lo = content.InverseTransformPoint(corners[0]);
            Vector2 hi = content.InverseTransformPoint(corners[2]);
            Rect bounds = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            foreach (var old in geometry)
                if (bounds.Overlaps(old.Value))
                { overlaps++; rows.Add("OVERLAP;WARN;" + old.Key + "|" + entry.id); }
            geometry.Add(new KeyValuePair<string, Rect>(entry.id, bounds));
            foreach (string raw in (entry.prerequisites ?? "").Split(';'))
            {
                if (string.IsNullOrEmpty(raw)) continue;
                edges++;
                string[] parts = raw.Split(':');
                bool edge = parts.Length == 2 && nodes.ContainsKey(parts[0]) &&
                    parts[0] != entry.id && int.TryParse(parts[1], out int needed) &&
                    needed > 0 && needed <= ScratchSkillCatalogV2.Find(parts[0]).maxLevel;
                if (!edge) { catalog = false; TreeCheck("EDGE_" + entry.id, false, raw); }
            }
            ui.HoverSkill(entry.id);
            Canvas.ForceUpdateCanvases();
            bool fits = TextFits(title) && TextFits(desc) && TextFits(status);
            if (!fits) rows.Add("HOVER_" + entry.id + ";WARN;possible text overflow");
            TreeCheck("NODE_" + entry.id, valid, "position_error=" + Num(error));
            catalog &= valid && (entry.demoEligible || !skills.CanPurchase(entry.id));
            manifest.Add(string.Join(";", new[] { entry.id, Safe(entry.branch), Safe(entry.title),
                entry.demoEligible.ToString(), ScratchRadialProgression.ChapterOf(entry.id).ToString(),
                skills.GetLevel(entry.id).ToString(), entry.maxLevel.ToString(), skills.GetPrice(entry.id).ToString(),
                skills.GetPurchaseStatus(entry.id).ToString(), Safe(entry.prerequisites), Num(local.x), Num(local.y),
                Num(rt.rect.width), Num(rt.rect.height), Num(error), icon != null && icon.sprite != null ? icon.sprite.name : "",
                Safe(entry.description), fits.ToString() }));
            yield return null;
        }
        File.WriteAllLines(Path.Combine(directory, "skill_tree_nodes.csv"), manifest);
        rows.Add("GEOMETRY;INFO;nodes=" + nodes.Count + "|demo=" + demo + "|edges=" + edges +
            "|overlaps=" + overlaps + "|misaligned=" + misaligned);
        TreeStage("CATALOG_AND_WIRING", catalog && demo == 25);
        nav.SetZoom(.01f, Vector2.zero); core.onClick.Invoke();
        yield return TreeShot("01_overview");
        bool navOk = nav.Zoom > 0 && nav.Zoom < .5f;
        float min = nav.Zoom;
        plus.onClick.Invoke(); navOk &= nav.Zoom > min;
        minus.onClick.Invoke(); navOk &= Mathf.Abs(nav.Zoom - min) < .01f;
        nav.SetZoom(10f, Vector2.zero); navOk &= nav.Zoom <= 2f && nav.Zoom > min;
        foreach (string prefix in new[] { "G", "C", "E", "F", "A" })
        {
            ScratchSkillCatalogV2.Entry entry = null;
            foreach (var e in ScratchSkillCatalogV2.All) if (e.id.StartsWith(prefix)) { entry = e; break; }
            if (entry == null) { navOk = false; continue; }
            nav.SetZoom(.95f, Vector2.zero);
            ui.RevealSkill(entry.id);
            yield return TreeShot("02_branch_" + prefix);
            if (nodes.TryGetValue(entry.id, out var node))
            {
                Vector2 center = viewport.InverseTransformPoint(node.transform.position);
                navOk &= viewport.rect.Contains(center);
            }
            else navOk = false;
        }
        // Exercise actual pan callbacks with a synthetic pointer gesture.
        nav.SetZoom(1f, Vector2.zero); core.onClick.Invoke();
        Vector2 home = content.anchoredPosition;
        var canvas = viewport.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, viewport.TransformPoint(viewport.rect.center));
        var drag = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = screen };
        // Screen-space overlay is the production map; for other canvases record limitation.
        if (cam == null)
        {
            nav.OnBeginDrag(drag); drag.position += new Vector2(80, 30); nav.OnDrag(drag); nav.OnEndDrag(drag);
            navOk &= Vector2.Distance(home, content.anchoredPosition) > 1f;
        }
        else rows.Add("PAN;WARN;non-overlay canvas requires manual gesture");
        core.onClick.Invoke(); navOk &= content.anchoredPosition.sqrMagnitude < 1f;
        TreeStage("NAVIGATION", navOk);

        int oldCoins = wallet.Coins;
        if (oldCoins > 0) wallet.TrySpendCoins(oldCoins);
        ui.Refresh();
        bool statesOk = skills.PurchasableCount == 0 && !jump.interactable;
        yield return TreeShot("03_zero_coins");
        wallet.CreditForAutoplayTest(100000);
        ui.Refresh();
        statesOk &= skills.PurchasableCount > 0 && jump.interactable;
        jump.onClick.Invoke();
        yield return TreeShot("04_available_finder");
        string target = null;
        var byStatus = new Dictionary<ScratchPurchaseStatus, string>();
        var stateRows = new List<string> { "id;chapter;level;price;status;can_buy;outline;label" };
        foreach (var e in ScratchSkillCatalogV2.All)
        {
            var st = skills.GetPurchaseStatus(e.id);
            bool buy = skills.CanPurchase(e.id);
            if (!byStatus.ContainsKey(st)) byStatus.Add(st, e.id);
            if (target == null && buy) target = e.id;
            if (!nodes.TryGetValue(e.id, out var node)) { statesOk = false; continue; }
            var outline = node.GetComponent<Outline>();
            bool bright = outline != null && outline.enabled;
            statesOk &= bright == buy && (e.demoEligible || !buy);
            var small = node.GetComponentInChildren<TMP_Text>(true);
            stateRows.Add(e.id + ";" + ScratchRadialProgression.ChapterOf(e.id) + ";" + skills.GetLevel(e.id) +
                ";" + skills.GetPrice(e.id) + ";" + st + ";" + buy + ";" + bright + ";" + Safe(small != null ? small.text : ""));
        }
        File.WriteAllLines(Path.Combine(directory, "skill_tree_states.csv"), stateRows);
        foreach (var pair in byStatus)
        {
            ui.RevealSkill(pair.Value);
            yield return TreeShot("05_state_" + pair.Key);
        }
        int currentOutlines = nav.GetComponentsInChildren<Outline>(true).Length;
        rows.Add("RUNTIME_OUTLINES;WARN;before=" + initialOutlines + "|after=" + currentOutlines +
            "|renderer can add Outline at runtime; author in scene in next pass");
        TreeStage("PURCHASE_STATES", statesOk);

        bool holdOk = target != null && nodes.ContainsKey(target);
        if (holdOk)
        {
            var node = nodes[target];
            ui.RevealSkill(target);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            int level = skills.GetLevel(target), coins = wallet.Coins, price = skills.GetPrice(target);
            holdOk &= node.QaBeginHold(pointer);
            node.QaTick(node.QaDuration * .45f);
            yield return TreeShot("06_hold_progress");
            node.QaReleaseHold();
            holdOk &= skills.GetLevel(target) == level && wallet.Coins == coins;
            holdOk &= node.QaBeginHold(pointer);
            node.QaTick(node.QaDuration * .45f); node.CancelForMapPan();
            node.QaTick(node.QaDuration); node.QaReleaseHold();
            holdOk &= skills.GetLevel(target) == level && wallet.Coins == coins;
            holdOk &= node.QaBeginHold(pointer);
            node.QaTick(node.QaDuration + .02f);
            node.QaTick(node.QaDuration + .02f); node.QaReleaseHold();
            holdOk &= skills.GetLevel(target) == level + 1 && wallet.Coins == coins - price;
            yield return TreeShot("07_purchased");
            if (byStatus.TryGetValue(ScratchPurchaseStatus.FullGameOnly, out string blocked) &&
                nodes.TryGetValue(blocked, out var blockedNode))
            {
                int balance = wallet.Coins, before = skills.GetLevel(blocked);
                ui.RevealSkill(blocked);
                holdOk &= !blockedNode.QaBeginHold(pointer);
                blockedNode.QaTick(2f); blockedNode.QaReleaseHold();
                holdOk &= balance == wallet.Coins && before == skills.GetLevel(blocked);
            }
        }
        TreeStage("HOLD_PURCHASE", holdOk);
        flow.ContinueAfterUpgrades();
        yield return Hold(2f);
        TreeStage("CLOSE_AND_RETURN", flow.CanShowTicketChoices && !flow.ShopOpen);
        yield return TreeShot("08_return");
        File.WriteAllLines(Path.Combine(directory, "skill_tree_plan.txt"), new[] {
            "SCRATCHAHOLIC - BASELINE AUDIT (not a visual score)",
            "P0: any FAIL in checks; inspect purchase/navigation and missing wiring first.",
            "P1: inspect node overlaps (" + overlaps + "), link-position errors (" + misaligned + "), hover overflow warnings, runtime Outline.",
            "P2: compare overview and five branch captures for spacing, visual hierarchy, branch identity and demo-only contrast.",
            "P3: refine details, finder, hold progress and purchase feedback using video.",
            "Coverage: early isolated profile plus synthetic balance; no full progression, no real reward-popup entry, no audio.",
            "Do not change economic balance or autoplay based on this fixture alone."
        });
        Finish(passed == ExpectedCases ? "" : "Uno o piu stadi non conformi");
    }
}
#endif
