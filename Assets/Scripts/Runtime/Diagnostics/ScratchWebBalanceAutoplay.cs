
#if UNITY_WEBGL && !UNITY_EDITOR && SCRATCH_BALANCE_V3_TEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Compiled only in the private balance test, attached from the real New Game action.
internal sealed class ScratchWebBalanceAutoplay : MonoBehaviour
{
    [DllImport("__Internal")] private static extern void ScratchBalancePublish(string snapshot);
    private static ScratchWebBalanceAutoplay active;
    private static readonly string[] Plan =
    {
        "E01","G01","C01","E01","G01","E05","G02","C11","E02","G03","C03","C11",
        "G05","G04","E03","F01","C02","G06","E04","E06","G07","C04","C05","G08",
        "F02","C06","F03","F04"
    };
    [Serializable] private sealed class RunRecord
    {
        public int seed, tickets, fortunato, dorato, coins, purchases;
        public double seconds;
        public bool completed;
        public string error;
    }
    [Serializable] private sealed class Suite
    {
        public string profile = "balance-v3";
        public string cadence;
        public int requested, count, successes;
        public double meanTickets, meanSeconds;
        public bool done;
        public List<RunRecord> runs = new List<RunRecord>();
    }
    private ScratchGameManager game;
    private ScratchSkillTree skills;
    private ScratchCellManager cells;
    private ScratchFlowPresentation flow;
    private ScratchEconomyManager economy;
    private Suite suite;
    private bool paced;
    private int seedBase;
    private int hiddenOrStalledFrames;

    public static bool ArmFromTitle(ScratchGameManager game)
    {
        if (game == null || active != null || !TryOptions(Application.absoluteURL, out int seed,
            out int count, out bool paced)) return false;
        var runner = new GameObject("Scratchaholic WebGL balance test").AddComponent<ScratchWebBalanceAutoplay>();
        active = runner;
        runner.game = game;
        runner.seedBase = seed;
        runner.paced = paced;
        runner.suite = new Suite { cadence = paced ? "paced-autoplay" : "accelerated", requested = count };
        UnityEngine.Random.InitState(seed);
        return true;
    }

    public static void BeginAfterLaunch(bool launched)
    {
        if (active == null) return;
        if (!launched) { Destroy(active.gameObject); active = null; return; }
        active.StartCoroutine(active.Execute());
    }

    private static bool TryOptions(string url, out int seed, out int count, out bool paced)
    {
        seed = 94000; count = 50; paced = true;
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri)) return false;
        bool enable = false;
        foreach (string pair in uri.Query.TrimStart('?').Split('&'))
        {
            string[] kv = pair.Split('=');
            if (kv.Length != 2) continue;
            if (kv[0] == "balanceQa") enable = kv[1] == "1";
            if (kv[0] == "seed" && int.TryParse(kv[1], out int a)) seed = Mathf.Clamp(a, 1, int.MaxValue - 50);
            if (kv[0] == "count" && int.TryParse(kv[1], out int b)) count = Mathf.Clamp(b, 1, 50);
            if (kv[0] == "cadence") paced = kv[1] != "fast";
        }
        return enable;
    }

    private IEnumerator Execute()
    {
        skills = game.GetComponent<ScratchSkillTree>();
        cells = game.GetComponent<ScratchCellManager>();
        flow = game.GetComponent<ScratchFlowPresentation>();
        economy = game.GetComponent<ScratchEconomyManager>();
        // Allow the title channel handoff to finish before the first scratch.
        AudioListener.pause = true;
        Push(false);
        for (int i = 0; i < suite.requested; i++)
        {
            var run = new RunRecord { seed = seedBase + i };
            var rnd = new System.Random(run.seed ^ 701);
            hiddenOrStalledFrames = 0;
            double begin = Time.realtimeSinceStartupAsDouble;
            if (game.UsesSaveSlots || skills == null || cells == null || flow == null || economy == null)
                run.error = "Missing dependencies or saves enabled: QA must run without saves.";
            else if (i > 0)
            {
                UnityEngine.Random.InitState(run.seed);
                if (!game.StartClassicoFromTitle(true)) run.error = "Failed fresh run reset.";
            }
            if (string.IsNullOrEmpty(run.error)) yield return Play(run, rnd);
            run.seconds = Time.realtimeSinceStartupAsDouble - begin;
            if (paced && hiddenOrStalledFrames > 25)
                run.error = (run.error == null ? "" : run.error + " ") + "Timing invalid: suspended or stalled tab.";
            run.coins = economy == null ? 0 : economy.Coins;
            run.tickets = game.TicketNumber;
            run.completed = game.DemoFinished && run.error == null && run.purchases == Plan.Length;
            if (!run.completed && run.error == null) run.error = "Finale or purchase plan incomplete.";
            suite.runs.Add(run);
            Push(false);
            if (!run.completed && game.TicketActive)
            {
                // A failed live ticket is never settled or counted as a new run.
                break;
            }
        }
        Push(true);
        AudioListener.pause = false;
    }

    private void Update()
    {
        if (suite != null && !suite.done && (!Application.isFocused || Time.unscaledDeltaTime > .4f))
            hiddenOrStalledFrames++;
    }

    private IEnumerator Play(RunRecord run, System.Random rng)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + (paced ? 50 * 60 : 16 * 60);
        bool inspected = false;
        int previousTicket = 0;
        while (!game.DemoFinished)
        {
            if (Time.realtimeSinceStartupAsDouble > deadline || game.TicketNumber > 250)
            { run.error = "Run limit reached before finale."; yield break; }
            if (game.TicketActive && flow.CanScratch && !ScratchOptionsMenu.IsOpen)
            {
                if (game.TicketNumber != previousTicket)
                {
                    previousTicket = game.TicketNumber;
                    inspected = false;
                    if (run.fortunato == 0 && game.CurrentTicketKind == ScratchGameManager.TicketKind.Fortunato) run.fortunato = previousTicket;
                    if (run.dorato == 0 && game.CurrentTicketKind == ScratchGameManager.TicketKind.Gold) run.dorato = previousTicket;
                }
                List<ScratchCell> available = new List<ScratchCell>();
                var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (ScratchCell c in cells.ActiveCells)
                {
                    if (c == null) continue;
                    if (!c.IsComplete) available.Add(c);
                    else if (c.TryGetVisibleSymbol(out string label))
                        counts[label] = counts.TryGetValue(label, out int m) ? m + 1 : 1;
                }
                if (available.Count == 0)
                { run.error = "No scratchable cells left in live ticket."; yield break; }
                if (!inspected && game.InspectionUnlocked)
                {
                    var covered = available.FindAll(c => !c.IsPreviewVisible);
                    if (covered.Count > 0) game.TryInspectCell(covered[rng.Next(covered.Count)]);
                    inspected = true;
                }
                var unknown = available.FindAll(c => !c.IsPreviewVisible);
                ScratchCell next = unknown.Count > 0 ? unknown[rng.Next(unknown.Count)] : available[rng.Next(available.Count)];
                int best = 0;
                foreach (ScratchCell c in available)
                    if (c.TryGetVisibleSymbol(out string label))
                    {
                        int score = label.Equals("JOLLY", StringComparison.OrdinalIgnoreCase) ? 100 :
                            (counts.TryGetValue(label, out int m) ? m * 10 : 0) + (counts.Count == 0 ? 1 : 0);
                        if (score > best) { best = score; next = c; }
                    }
                yield return Scratch(next, rng, run, deadline);
                if (run.error != null) yield break;
                if (paced && game.TicketActive) yield return new WaitForSecondsRealtime(.22f + (float)rng.NextDouble() * .45f);
            }
            else if (!game.TicketActive && flow.CanAcknowledgeResult)
            {
                if (paced) yield return new WaitForSecondsRealtime(2.5f);
                flow.ContinueAfterResult();
            }
            else if (!game.TicketActive && flow.ShopVisible)
            {
                if (run.purchases >= Plan.Length || !skills.TryPurchase(Plan[run.purchases]))
                { run.error = "Purchase refused in shop."; yield break; }
                run.purchases++;
                if (paced) yield return new WaitForSecondsRealtime(.35f);
                flow.ContinueAfterUpgrades();
            }
            else if (!game.TicketActive && flow.CanShowTicketChoices)
            {
                if (run.purchases < Plan.Length && skills.CanPurchase(Plan[run.purchases]) && flow.CanOpenShop)
                    flow.OpenShop();
                else
                {
                    var kind = game.CanChooseTicket(ScratchGameManager.TicketKind.Gold) ? ScratchGameManager.TicketKind.Gold :
                        game.CanChooseTicket(ScratchGameManager.TicketKind.Fortunato) ? ScratchGameManager.TicketKind.Fortunato :
                        ScratchGameManager.TicketKind.Standard;
                    if (!game.ChooseNextTicket(kind))
                    { run.error = "Ticket choice refused."; yield break; }
                }
            }
            yield return null;
        }
    }

    private IEnumerator Scratch(ScratchCell cell, System.Random rng, RunRecord run, double deadline)
    {
        RawImage coat = cell.GetComponentInChildren<RawImage>(true);
        Canvas canvas = cell.GetComponentInParent<Canvas>();
        if (coat == null || canvas == null || EventSystem.current == null)
        { run.error = "Missing authored foil or pointer context."; yield break; }
        RectTransform rt = coat.rectTransform;
        Rect rect = rt.rect;
        GraphicRaycaster raycaster = coat.GetComponentInParent<GraphicRaycaster>();
        if (raycaster == null)
        { run.error = "Missing the authored canvas raycaster."; yield break; }
        // Both UV projection and pressEventCamera must use the same event camera.
        // Screen Space - Camera canvases do not accept an overlay-space pointer.
        Camera camera = raycaster.eventCamera;
        Vector2 At(float x, float y) => RectTransformUtility.WorldToScreenPoint(camera,
            rt.TransformPoint(new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, x),
                Mathf.Lerp(rect.yMin, rect.yMax, y), 0)));
        var evt = new PointerEventData(EventSystem.current) {
            pointerId = -809, button = PointerEventData.InputButton.Left, position = At(.5f, .5f),
            pointerPressRaycast = new RaycastResult { module = raycaster, gameObject = coat.gameObject } };
        cell.OnPointerDown(evt);
        for (int n = 0; !cell.IsComplete && n < 480 && Time.realtimeSinceStartupAsDouble < deadline; n++)
        {
            int row = (n % 180) / 15, col = n % 15;
            evt.position = At(.04f + (row % 2 == 0 ? col : 14 - col) * (.92f / 14f),
                Mathf.Clamp(.07f + row * (.86f / 11f) + ((float)rng.NextDouble() - .5f) * .014f, .04f, .96f));
            cell.OnDrag(evt);
            if (paced) yield return new WaitForSecondsRealtime(.013f + (float)rng.NextDouble() * .012f);
            else if (n % 6 == 5) yield return null;
        }
        cell.OnPointerUp(evt);
        if (!cell.IsComplete) run.error = "Scratch incomplete on " + cell.name + " (" + cell.RevealedPercentage.ToString("F1", CultureInfo.InvariantCulture) + "% foil cleared).";
    }

    private void Push(bool done)
    {
        suite.count = suite.runs.Count;
        suite.done = done;
        int successes = 0; double tickets = 0, seconds = 0;
        foreach (RunRecord run in suite.runs)
            if (run.completed) { successes++; tickets += run.tickets; seconds += run.seconds; }
        suite.successes = successes;
        suite.meanSeconds = successes == 0 ? 0 : seconds / successes;
        suite.meanTickets = successes == 0 ? 0 : tickets / successes;
        string json = JsonUtility.ToJson(suite);
        ScratchBalancePublish(json);
        Debug.Log("SCRATCH_BALANCE_QA " + json);
    }
}
#endif
