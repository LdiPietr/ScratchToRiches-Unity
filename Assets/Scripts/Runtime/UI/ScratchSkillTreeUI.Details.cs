using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Details responsibility of ScratchSkillTreeUI.
public sealed partial class ScratchSkillTreeUI
{
    [SerializeField] private Image purchaseCoin;
    [SerializeField] private TMP_Text purchasePrice;

    private void DrawDetails()
    {
        if (skills == null || economy == null || game == null ||
            selectedTitle == null || selectedDescription == null || statusLabel == null)
            return;
        ScratchSkillCatalogV2.Entry entry = ScratchSkillCatalogV2.Find(hoveredId);
        if (entry == null)
        {
            int chapter = ScratchRadialProgression.UnlockedChapter(game, skills);
            string chapterName = ScratchRadialProgression.ChapterNames[chapter - 1];
            ScratchLocalization.Set(selectedTitle, "<b>" + chapterName.Substring(0, 1) + chapterName.Substring(1).ToLowerInvariant() + "</b>");
            ScratchLocalization.Set(selectedDescription, FormatGoal(ScratchRadialProgression.NextGoal(game, skills)));
            if (purchasableIds.Count > 0)
            {
                ScratchLocalization.Set(statusLabel, "<b>Investi nei tuoi potenziamenti</b>\n<size=75%>Scegli come far crescere la tua partita</size>");
                statusLabel.color = new Color32(177,216,168,255);
            }
            else
            {
                ScratchLocalization.Set(statusLabel, "<color=#B9C9BF>Prosegui verso il prossimo traguardo</color>");
                statusLabel.color = new Color(1f, 0.79f, 0.38f);
            }
        }
        else
        {
            int level = skills.GetLevel(entry.id);
            ScratchLocalization.Set(selectedTitle, "<b>" + entry.title + "</b>");
            ScratchLocalization.Set(selectedDescription, CompactDescription(entry));
            var state = skills.GetPurchaseStatus(entry.id);
            ScratchLocalization.Set(statusLabel, state == ScratchPurchaseStatus.PrerequisiteLocked ? AllPrerequisites(entry) :
                state == ScratchPurchaseStatus.MilestoneLocked ? FormatGoal(ScratchRadialProgression.SkillGoal(entry.id, game, skills)) :
                state == ScratchPurchaseStatus.FullGameOnly ? "Nel gioco completo" :
                state == ScratchPurchaseStatus.NotImplemented ? "In arrivo" : "");
        }
        statusLabel.fontStyle = FontStyles.Normal;
        if (entry != null)
        {
            var status = skills.GetPurchaseStatus(entry.id);
            statusLabel.color = ScratchSkillMapNodeView.StatusColor(status);
        }
        var panel = selectedTitle.transform.parent;
        var skillIcon = panel.Find("SelectedSkillIcon")?.GetComponent<Image>();
        var nextLevel = panel.Find("SkillNextLevel")?.GetComponent<TMP_Text>();
        var cost = panel.Find("SkillCost")?.GetComponent<TMP_Text>();
        bool opticalTicketArt = entry != null && (entry.id == "C03" || entry.id == "C05" || entry.id == "C06");
        bool moneyRainArt = entry != null && entry.id == "E01";
        bool luckyCharmArt = entry != null && (entry.id == "F01" || entry.id == "F02" || entry.id == "F03");
        if (skillIcon != null)
        {
            skillIcon.rectTransform.sizeDelta = Vector2.one * (opticalTicketArt || moneyRainArt || luckyCharmArt ? 92f : 84f);
            skillIcon.enabled = entry != null;
            if (entry != null && byId.TryGetValue(entry.id, out var selectedNode))
                skillIcon.sprite = selectedNode.transform.Find("Icon")?.GetComponent<Image>()?.sprite;
        }
        var heading = panel.Find("DetailsHeading")?.GetComponent<TMP_Text>();
        if (heading != null)
        {
            ScratchLocalization.Set(heading, entry == null ? "CAPITOLO " + ScratchRadialProgression.UnlockedChapter(game, skills) : "");
            heading.color = new Color32(166,191,177,255);
        }
        var stateForVisuals = entry == null ? ScratchPurchaseStatus.Missing : skills.GetPurchaseStatus(entry.id);
        int owned = entry == null ? 0 : skills.GetLevel(entry.id);
        int price = entry == null ? 0 : skills.GetPrice(entry.id);
        bool poor = stateForVisuals == ScratchPurchaseStatus.InsufficientCoins;
        bool showFunds = poor || stateForVisuals == ScratchPurchaseStatus.Available;
        bool locked = stateForVisuals == ScratchPurchaseStatus.PrerequisiteLocked || stateForVisuals == ScratchPurchaseStatus.MilestoneLocked;
        bool done = stateForVisuals == ScratchPurchaseStatus.MaxLevel;
        bool overview = entry == null;
        bool full = stateForVisuals == ScratchPurchaseStatus.FullGameOnly;
        var current = panel.Find("DetailCurrentValue")?.GetComponent<TMP_Text>();
        var future = panel.Find("DetailFutureValue")?.GetComponent<TMP_Text>();
        var comparison = panel.Find("DetailComparisonDivider")?.GetComponent<TMP_Text>();
        bool cashRefund = !overview && !full && entry.id == "E05";
        bool hotStreak = !overview && !full && entry.id == "E06";
        string effect = overview ? "" : full ? CompactDescription(entry) : NextEffect(entry.id, done ? Mathf.Max(0, owned - 1) : owned);
        var values = System.Text.RegularExpressions.Regex.Match(effect,
            @"^(.*?)([+\-]?\d+(?:[,.]\d+)?%?)\s*>\s*([+\-]?\d+(?:[,.]\d+)?%?)(.*)$");
        bool fanToggle = !overview && !full && (entry.id == "G04" || entry.id == "G07");
        bool compare = !done && !full && (values.Success || fanToggle) && current != null && future != null && comparison != null;
        SetDetailVisible(panel, "DetailCurrentValue", compare);
        SetDetailVisible(panel, "DetailFutureValue", compare);
        SetDetailVisible(panel, "DetailComparisonDivider", compare);
        SetDetailVisible(panel, "DetailCurrentCaption", compare);
        SetDetailVisible(panel, "DetailFutureCaption", compare);
        var currentCaption = panel.Find("DetailCurrentCaption")?.GetComponent<TMP_Text>();
        var futureCaption = panel.Find("DetailFutureCaption")?.GetComponent<TMP_Text>();
        if (currentCaption != null) ScratchLocalization.Set(currentCaption, "<color=#C4D3C9>ATTUALE</color>");
        if (futureCaption != null) ScratchLocalization.Set(futureCaption, "<color=#E9C879>SUCCESSIVO</color>");
        string unit = values.Success ? (values.Groups[1].Value + values.Groups[4].Value).Trim() : "";
        if (fanToggle) unit = entry.id == "G07" ? "Grattatura continua" : "Grattatura a ventaglio";
        if (unit == "px raggio") unit = "Raggio della grattata (px)";
        else if (unit == "px iniziali") unit = "Raggio iniziale (px)";
        else if (unit == "px prima casella") unit = "Prima casella (px)";
        // The refund includes a fixed ticket-price share starting at level one.
        if (current != null) { current.fontSizeMin = cashRefund ? 28 : 32; current.fontSizeMax = cashRefund ? 28 : 36; }
        if (future != null) { future.fontSizeMin = cashRefund ? 28 : 38; future.fontSizeMax = cashRefund ? 28 : 44; }
        if (compare)
        {
            ScratchLocalization.Set(current, "<color=#D1DED3><b>" + (cashRefund ? RefundDisplay(owned) : fanToggle ? "OFF" : values.Groups[2].Value) + "</b></color>");
            ScratchLocalization.Set(future, "<color=#E9C879><b>" + (cashRefund ? RefundDisplay(owned + 1) : fanToggle ? "ON" : values.Groups[3].Value) + "</b></color>");
            ScratchLocalization.Set(comparison, "<color=#E9C879>></color>");
        }
        if (nextLevel != null)
        {
            nextLevel.rectTransform.anchoredPosition = new Vector2(675, full ? 18 : compare ? 29 : 65);
            nextLevel.rectTransform.sizeDelta = new Vector2(398, full ? 168 : compare ? 24 : 96);
            // Keep the three approved ticket slogans at one typographic weight.
            nextLevel.fontSizeMin = opticalTicketArt ? 34 : compare ? 18 : 20;
            nextLevel.fontSizeMax = opticalTicketArt ? 34 : full ? 26 : compare ? 20 : 44;
            if (compare)
                ScratchLocalization.Set(nextLevel, "<color=#D3E0D5>" + unit + "</color>");
            else if (done && fanToggle)
                ScratchLocalization.Set(nextLevel, "<color=#E9C879><b>ON</b></color>\n<size=55%><color=#D3E0D5>" + unit + "</color></size>");
            else if (done && values.Success)
                ScratchLocalization.Set(nextLevel, "<color=#E9C879><b>" + (cashRefund ? RefundDisplay(owned) : values.Groups[3].Value) + "</b></color>\n<size=55%><color=#D3E0D5>" + unit + "</color></size>");
            else if (!overview && !full && entry.id == "F04")
                ScratchLocalization.Set(nextLevel, "<color=#E9C879><b>8 DORATO</b></color>\n<size=55%><color=#D3E0D5>Con jolly garantito</color></size>");
            else if (hotStreak)
                ScratchLocalization.Set(nextLevel, "<color=#E9C879><b>+5%</b></color>\n<size=55%><color=#D3E0D5>Per vincita consecutiva · max +20%</color></size>");
            else
                ScratchLocalization.Set(nextLevel, overview ? "" : "<color=#E9C879><b>" + (done && effect.StartsWith("Sblocca ", StringComparison.Ordinal) ? effect.Substring(8) : effect) + "</b></color>");
        }
        SetDetailVisible(panel, "DetailOverviewPlate", overview);
        SetDetailVisible(panel, "DetailGoalCaption", overview);
        var goalCaption = panel.Find("DetailGoalCaption")?.GetComponent<TMP_Text>();
        if (goalCaption != null) ScratchLocalization.Set(goalCaption, "PROSSIMO TRAGUARDO");
        selectedDescription.enabled = !full;
        if (!overview && !full && entry.id == "F01") ScratchLocalization.Append(selectedDescription, "\n<size=85%>Un simbolo casuale è favorito a ogni biglietto.</size>");
        if (!overview && !full && entry.id == "F03") ScratchLocalization.Append(selectedDescription, "\n<size=85%>Non garantisce combinazioni.</size>");
        if (!overview && !full && entry.id == "F04") ScratchLocalization.Append(selectedDescription, "\n<size=85%>Anteprima gratuita nei primi 8 DORATO.\nPoi 10% di probabilità per biglietto.\nVale solo se grattato.</size>");
        if (cashRefund) ScratchLocalization.Append(selectedDescription, "\n<size=85%>Rimborso se non vinci, a grattate concluse.</size>");
        if (hotStreak) ScratchLocalization.Append(selectedDescription, "\n<size=85%>Il bonus si azzera alla prima perdita.</size>");
        selectedDescription.rectTransform.anchoredPosition = new Vector2(675, overview ? 48 : -42);
        selectedDescription.rectTransform.sizeDelta = new Vector2(410, overview ? 92 : 78);
        selectedDescription.fontSizeMin = overview ? 20 : 19;
        selectedDescription.fontSizeMax = overview ? 34 : 24;
        if (cost != null)
            ScratchLocalization.Set(cost, showFunds ? "Saldo: " + economy.Coins.ToString("N0") + " / " + price.ToString("N0") : "");
        for (int i = 0; i < 5; i++)
        {
            var pip = panel.Find("SkillLevelPip" + i)?.GetComponent<Image>();
            if (pip == null) continue;
            bool show = entry != null && i < entry.maxLevel;
            pip.gameObject.SetActive(show);
            if (show) pip.rectTransform.anchoredPosition = new Vector2(675 + (i - (entry.maxLevel - 1) * .5f) * 23f, 146);
            pip.color = i < owned ? new Color32(234,194,92,255) :
                i == owned && stateForVisuals == ScratchPurchaseStatus.Available ? new Color32(126,159,134,255) : new Color32(64,99,82,255);
        }
        SetDetailVisible(panel, "SkillFundsTrack", showFunds);
        SetDetailVisible(panel, "SkillFundsFill", showFunds);
        var fill = panel.Find("SkillFundsFill") as RectTransform;
        if (fill != null && showFunds)
        {
            float width = 250f * Mathf.Clamp01((float)economy.Coins / Mathf.Max(1, price));
            fill.sizeDelta = new Vector2(width, 8);
            fill.anchoredPosition = new Vector2(550 + width * .5f, -180);
        }
        SetDetailVisible(panel, "DetailBranchAccent", entry != null);
        var accent = panel.Find("DetailBranchAccent")?.GetComponent<Image>();
        if (accent != null && entry != null) accent.color = BranchColors[BranchOf(entry.id)];
        SetDetailVisible(panel, "DetailNextEffectPlate", entry != null);
        var effectPlate = panel.Find("DetailNextEffectPlate") as RectTransform;
        if (effectPlate != null)
        {
            effectPlate.anchoredPosition = new Vector2(675, full ? 18 : compare ? 67 : 65);
            effectPlate.sizeDelta = new Vector2(422, full ? 206 : compare ? 116 : 112);
        }
        SetDetailVisible(panel, "DetailStatusPlate", true);
        SetDetailVisible(panel, "SkillOverviewHint", entry == null);
        var statusPlate = panel.Find("DetailStatusPlate") as RectTransform;
        if (statusPlate != null)
        {
            statusPlate.anchoredPosition = new Vector2(675, done ? -183 : locked ? -177 : overview ? -137 : full ? -169 : -144);
            statusPlate.sizeDelta = new Vector2(422, done ? 148 : locked ? 156 : overview ? 100 : full ? 140 : 100);
        }
        var statusCaption = panel.Find("DetailStatusCaption")?.GetComponent<TMP_Text>();
        SetDetailVisible(panel, "DetailStatusCaption", locked);
        if (statusCaption != null) ScratchLocalization.Set(statusCaption, stateForVisuals == ScratchPurchaseStatus.PrerequisiteLocked ? "ABILITA' RICHIESTA" : "TRAGUARDO DI SBLOCCO");
        statusLabel.rectTransform.anchoredPosition = new Vector2(675, done ? -202 : locked ? -169 : showFunds ? -119 : overview ? -137 : full ? -169 : -144);
        statusLabel.rectTransform.sizeDelta = new Vector2(350, locked ? 76 : showFunds ? 28 : 64);
        statusLabel.fontSizeMin = 18;
        statusLabel.fontSizeMax = done ? 30 : overview ? 26 : 24;
        var goal = System.Text.RegularExpressions.Regex.Match(overview ? ScratchRadialProgression.NextGoal(game, skills) :
            stateForVisuals == ScratchPurchaseStatus.MilestoneLocked ? ScratchRadialProgression.SkillGoal(entry.id, game, skills) : "", @"\((\d+)\s*/\s*(\d+)\)");
        bool goalVisible = goal.Success;
        SetDetailVisible(panel, "SkillGoalTrack", goalVisible);
        SetDetailVisible(panel, "SkillGoalFill", goalVisible);
        var goalFill = panel.Find("SkillGoalFill") as RectTransform;
        if (goalVisible && goalFill != null && int.TryParse(goal.Groups[1].Value, out int goalDone) && int.TryParse(goal.Groups[2].Value, out int goalTotal))
        {
            float width = 320f * Mathf.Clamp01((float)goalDone / Mathf.Max(1, goalTotal));
            goalFill.sizeDelta = new Vector2(width, 8);
            goalFill.anchoredPosition = new Vector2(515 + width * .5f, overview ? -24 : -235);
            var goalTrack = panel.Find("SkillGoalTrack") as RectTransform;
            if (goalTrack != null) goalTrack.anchoredPosition = new Vector2(675, overview ? -24 : -235);
        }
        bool showLock = locked || poor || stateForVisuals == ScratchPurchaseStatus.Available;
        SetDetailVisible(panel, "SkillOpenLock", showLock);
        var lockRoot = panel.Find("SkillOpenLock");
        if (showLock && lockRoot != null)
        {
            SetDetailVisible(lockRoot, "ShackleRight", !locked);
            SetDetailVisible(lockRoot, "ShackleClosed", locked);
            foreach (var graphic in lockRoot.GetComponentsInChildren<Image>(true))
                graphic.color = locked ? new Color32(234,194,92,255) : new Color32(177,216,168,255);
        }
        if (entry != null)
        {
            if (locked) { ScratchLocalization.Set(statusLabel, "<color=#E9C879>" + ScratchLocalization.Source(statusLabel) + "</color>"); statusLabel.color = new Color32(249,239,216,255); }
            else if (done) { ScratchLocalization.Set(statusLabel, "<b>Livello massimo raggiunto</b>"); statusLabel.color = new Color32(177,216,168,255); }
            else if (showFunds) { ScratchLocalization.Set(statusLabel, "Requisiti soddisfatti"); statusLabel.color = new Color32(177,216,168,255); }
        }
        SetDetailVisible(panel, "SkillCompleteCheck", done);
        if (showLock && lockRoot is RectTransform lockRect)
        {
            float textWidth = Mathf.Min(350f, statusLabel.GetPreferredValues(statusLabel.text, 350f, 90f).x);
            float iconX = Mathf.Max(477f, (locked ? 667f : 670f) - textWidth * .5f);
            // The authored shackle extends above the root; offset the root so the visible lock is centered.
            lockRect.anchoredPosition = new Vector2(iconX, locked ? -166 : -127);
            statusLabel.rectTransform.anchoredPosition += new Vector2(locked ? 12f : 15f, 0f);
        }
        var completeCheck = panel.Find("SkillCompleteCheck") as RectTransform;
        if (completeCheck != null && done) completeCheck.anchoredPosition = new Vector2(675, -143);
        var requirementIcon = panel.Find("SkillRequirementIcon")?.GetComponent<Image>();
        if (requirementIcon != null)
        {
            requirementIcon.gameObject.SetActive(false);
            if (entry != null && stateForVisuals == ScratchPurchaseStatus.PrerequisiteLocked)
                foreach (string raw in (entry.prerequisites ?? "").Split(';'))
                {
                    var p = raw.Split(':');
                    if (p.Length != 2 || !int.TryParse(p[1], out int required) || skills.GetLevel(p[0]) >= required) continue;
                    if (byId.TryGetValue(p[0], out var sourceNode))
                    {
                        requirementIcon.sprite = sourceNode.transform.Find("Icon")?.GetComponent<Image>()?.sprite;
                        requirementIcon.gameObject.SetActive(false);
                    }
                    break;
                }
        }
        if (authoredMapNodes != null)
            foreach (var node in authoredMapNodes)
            {
                bool selected = entry != null && node.StableSkillId == entry.id;
                var ring = node.transform.Find("SelectionBorder");
                var face = node.transform.Find("SelectionFace");
                if (ring != null)
                {
                    bool prerequisite = entry != null && IsPrerequisite(entry, node.StableSkillId);
                    ring.gameObject.SetActive(selected || prerequisite);
                    var image = ring.GetComponent<Image>();
                    if (image != null) image.color = prerequisite ? new Color32(124,203,225,255) : new Color32(249,239,216,255);
                }
                if (face != null)
                {
                    bool prerequisite = entry != null && IsPrerequisite(entry, node.StableSkillId);
                    face.gameObject.SetActive(selected || prerequisite);
                    var image = face.GetComponent<Image>();
                    var original = node.transform.Find("CardFace")?.GetComponent<Image>();
                    if (image != null && original != null) image.color = original.color;
                }
            }
        bool buy = entry != null && skills.CanPurchase(entry.id);
        if (purchaseButton != null)
        {
            purchaseButton.gameObject.SetActive(entry != null && !done && !locked && stateForVisuals != ScratchPurchaseStatus.FullGameOnly && stateForVisuals != ScratchPurchaseStatus.NotImplemented);
            purchaseButton.interactable = buy;
            if (purchaseButton.targetGraphic != null)
                purchaseButton.targetGraphic.color = buy ? Color.white : new Color32(85,101,93,255); // Same authored button shape; subdued disabled tint.
        }
        if (purchaseLabel != null)
        {
            ScratchLocalization.Set(purchaseLabel, entry == null ? "" : buy ? "ACQUISTA" : poor ? "SALDO BASSO" :
                done ? "COMPLETATO" : locked ? "DA SBLOCCARE" : ScratchSkillMapNodeView.StatusText(stateForVisuals));
            purchaseLabel.color = buy ? new Color32(46,34,20,255) : poor ? new Color32(249,239,216,255) : new Color32(249,239,216,255);
            LayoutPurchaseContent(buy, price);
        }
    }

    // All three elements already exist in the scene. Only text, visibility and
    // the measured horizontal placement change when the selected price changes.
    private void LayoutPurchaseContent(bool buy, int price)
    {
        if (purchaseButton == null || purchaseLabel == null) return;
        // The scene owns these graphics. Explicit references avoid depending on a name lookup.
        if (purchaseCoin == null) purchaseCoin = purchaseButton.transform.Find("SkillBuyCoin")?.GetComponent<Image>();
        if (purchasePrice == null) purchasePrice = purchaseButton.transform.Find("SkillBuyPrice")?.GetComponent<TMP_Text>();
        if (purchaseCoin == null || purchasePrice == null)
        {
            Debug.LogError("Missing authored purchase coin or price. Check SkillBuyButton scene references.", this);
            return;
        }
        var coin = purchaseCoin.rectTransform;
        var amount = purchasePrice;
        coin.gameObject.SetActive(buy);
        amount.gameObject.SetActive(buy);
        var labelRect = purchaseLabel.rectTransform;
        if (!buy)
        {
            purchaseLabel.enableAutoSizing = true;
            labelRect.sizeDelta = new Vector2(Mathf.Max(0f, ((RectTransform)purchaseButton.transform).rect.width - 24f), 44f);
            labelRect.anchoredPosition = Vector2.zero;
            ScratchLocalization.Set(amount, "");
            return;
        }

        ScratchLocalization.Set(amount, price.ToString("N0"));
        amount.color = purchaseLabel.color;
        purchaseCoin.color = Color.white;
        purchaseCoin.raycastTarget = false;
        amount.raycastTarget = false;
        purchaseLabel.enableAutoSizing = false;
        amount.enableAutoSizing = false;
        const float coinSize = 30f, firstGap = 16f, secondGap = 6f;
        float maxWidth = ((RectTransform)purchaseButton.transform).rect.width - 32f;
        float labelWidth = 0f, amountWidth = 0f, groupWidth = 0f;
        for (int fontSize = 25; fontSize >= 19; fontSize--)
        {
            purchaseLabel.fontSize = fontSize;
            amount.fontSize = fontSize;
            labelWidth = Mathf.Ceil(purchaseLabel.GetPreferredValues(purchaseLabel.text).x) + 6f;
            amountWidth = Mathf.Ceil(amount.GetPreferredValues(amount.text).x) + 6f;
            groupWidth = labelWidth + firstGap + coinSize + secondGap + amountWidth;
            if (groupWidth <= maxWidth) break;
        }
        float x = -groupWidth * .5f;
        labelRect.sizeDelta = new Vector2(labelWidth, 44f);
        labelRect.anchoredPosition = new Vector2(x + labelWidth * .5f, 0f);
        x += labelWidth + firstGap;
        coin.sizeDelta = new Vector2(coinSize, coinSize);
        coin.anchoredPosition = new Vector2(x + coinSize * .5f, 0f);
        x += coinSize + secondGap;
        amount.rectTransform.sizeDelta = new Vector2(amountWidth, 44f);
        amount.rectTransform.anchoredPosition = new Vector2(x + amountWidth * .5f, 0f);
        purchaseLabel.ForceMeshUpdate();
        amount.ForceMeshUpdate();
    }
    private static string FormatGoal(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        var named = System.Text.RegularExpressions.Regex.Match(raw, @"^PER ([A-Z]\d+): (.*)$");
        string prefix = "";
        if (named.Success)
        {
            var skill = ScratchSkillCatalogV2.Find(named.Groups[1].Value);
            if (skill != null) prefix = "<size=65%>" + skill.title + "</size>\n";
            raw = named.Groups[2].Value;
        }
        var goal = System.Text.RegularExpressions.Regex.Match(raw, @"^COMPLETA (\d+) (CLASSICI|FORTUNATI|DORATI|DIAMANTI) \((\d+)/(\d+)\)$");
        if (goal.Success)
        {
            string tier = goal.Groups[2].Value.ToLowerInvariant();
            return prefix + "<b>" + goal.Groups[1].Value + " biglietti " + tier + "</b>\n<size=75%>" +
                goal.Groups[3].Value + " di " + goal.Groups[4].Value + " completati</size>";
        }
        return prefix + raw.Replace("NUCLEO CAPITOLO ", "Raggiungi il capitolo ").Replace("ACQUISTA FORTUNATO (C03)", "Sblocca il biglietto Fortunato").Replace("PRONTO PER L'ACQUISTO", "Pronto per l'acquisto");
    }

    private static void SetDetailVisible(Transform panel, string name, bool visible)
    {
        var child = panel.Find(name);
        if (child != null) child.gameObject.SetActive(visible);
    }

    private static bool IsPrerequisite(ScratchSkillCatalogV2.Entry entry, string id)
    {
        foreach (string raw in (entry.prerequisites ?? "").Split(';'))
            if (raw.Split(':')[0] == id) return true;
        return false;
    }

    private string AllPrerequisites(ScratchSkillCatalogV2.Entry entry)
    {
        var lines = new List<string>();
        foreach (string raw in (entry.prerequisites ?? "").Split(';'))
        {
            var parts = raw.Split(':');
            if (parts.Length != 2) continue;
            var source = ScratchSkillCatalogV2.Find(parts[0]);
            if (source != null && int.TryParse(parts[1], out int required))
            {
                int owned = skills.GetLevel(source.id);
                bool met = owned >= required;
                string color = met ? "#B1D8A8" : "#F9EFD8";
                lines.Add("<color=" + color + ">" + source.title + " · " + owned + "/" + required + " livelli" + "</color>");
            }
        }
        return string.Join("\n", lines);
    }

    // Presentation-only summaries. The catalog remains the purchase authority.
    private static string CompactDescription(ScratchSkillCatalogV2.Entry entry)
    {
        switch (entry.id)
        {
            case "G01": return entry.description;
            case "G02": return entry.description;
            case "G03": return entry.description;
            case "G05": return entry.description;
            case "G06": return entry.description;
            case "C01": return entry.description;
            case "C02": return entry.description;
            case "C04": return entry.description;
            case "E01": return entry.description;
            case "E02": return entry.description;
            case "E03": return entry.description;
            case "E04": return entry.description;
            case "F01": return entry.description;
            case "F02": return entry.description;
            case "F03": return entry.description;
            case "G04": return entry.description + " Attivabile e disattivabile (F).";
            case "G07": return entry.description;
            case "G08": return entry.description;
            case "C03": return entry.description;
            case "C05": return entry.description;
            case "C06": return entry.description;
            case "C11": return entry.description;
            case "E05": return entry.description;
            case "F04": return entry.description;
            default: return entry.description;
        }
    }

    // Relative width of the normal manual stroke; other skills have separate effects.
    private string MegaScratchWidth(int level)
    {
        var cells = game != null ? game.GetComponent<ScratchCellManager>() : null;
        int baseRadius = Mathf.Clamp(cells != null ? cells.BrushRadius : 10, 1, 128);
        int radius = Mathf.Clamp(baseRadius + 2 * Mathf.Clamp(level, 0, 5), 1, 128);
        return (100.0 * radius / baseRadius).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
    }

    // Bonus relative to the unmodified base stroke, not to MegaScratch width.
    private string PowerStartBonus(int level)
    {
        var cells = game != null ? game.GetComponent<ScratchCellManager>() : null;
        int baseRadius = Mathf.Clamp(cells != null ? cells.BrushRadius : 10, 1, 128);
        return "+" + (400.0 * Mathf.Clamp(level, 0, 2) / baseRadius).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
    }

    private string FirstStrikeBonus(int level)
    {
        var cells = game != null ? game.GetComponent<ScratchCellManager>() : null;
        int baseRadius = Mathf.Clamp(cells != null ? cells.BrushRadius : 10, 1, 128);
        return "+" + (300.0 * Mathf.Clamp(level, 0, 2) / baseRadius).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
    }

    private static string RefundDisplay(int level) => level <= 0 ? "0" : (Mathf.Clamp(level, 1, 2) * 3) + " + 20%";

    private string NextEffect(string id, int lv)
    {
        switch (id)
        {
            case "G01": return MegaScratchWidth(lv) + " > " + MegaScratchWidth(lv + 1) + " Ampiezza della grattata";
            case "G02": return PowerStartBonus(lv) + " > " + PowerStartBonus(lv + 1) + " Bonus al primo tocco";
            case "G03": return (lv + 1) + " > " + (lv + 2) + " Grattate simultanee";
            case "G04": return "Grattatura a ventaglio OFF > ON";
            case "G05": return FirstStrikeBonus(lv) + " > " + FirstStrikeBonus(lv + 1) + " Bonus prima casella";
            case "G06": return (85 - lv * 5) + "% > " + (80 - lv * 5) + "% Superficie da grattare";
            case "G07": return "Grattatura continua OFF > ON";
            case "G08": return "Raggio ×2,5\n+3 strisce extra";
            case "C01": return "0 > 1 Simboli in anteprima";
            case "C02": return "1 > 2 Simboli in anteprima";
            case "C03": return "ALZA LA POSTA!";
            case "C04": return "2 > 3 Simboli in anteprima";
            case "C05": return "PUNTA IN GRANDE!";
            case "C06": return "UN'OCCHIATA GRATIS";
            case "C11": return (3 + lv) + " > " + (4 + lv) + " Caselle grattabili";
            case "E01": return "+" + (lv * 2) + " > +" + ((lv + 1) * 2) + " Bonus premio base";
            case "E02": return "+" + (lv * 10) + "% > +" + ((lv + 1) * 10) + "% Bonus coppia";
            case "E03": return "+" + (lv * 15) + "% > +" + ((lv + 1) * 15) + "% Bonus tris";
            case "E04": return "+" + (lv * 20) + "% > +" + ((lv + 1) * 20) + "% Bonus poker e cinquina";
            case "E05": return "+" + (lv * 3) + " > +" + ((lv + 1) * 3) + " Monete + quota del biglietto";
            case "E06": return "+5% per vincita consecutiva";
            case "F01": return "+0% > +15% Peso del simbolo favorito";
            case "F02": return "+15% > +35% Peso del simbolo favorito";
            case "F03": return "+35% > +60% Peso del simbolo favorito";
            case "F04": return "8 DORATO con jolly garantito";
            default: return "Disponibile nel gioco completo";
        }
    }
}
