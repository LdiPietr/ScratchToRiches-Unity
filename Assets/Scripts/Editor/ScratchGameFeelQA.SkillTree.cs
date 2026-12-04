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
    private static Vector2 HeaderTopLeft(RectTransform child, RectTransform parent)
    {
        Rect p = parent.rect;
        Rect r = child.rect;
        Vector2 anchor = Vector2.Lerp(child.anchorMin, child.anchorMax, .5f);
        Vector2 pivotPosition = p.min + Vector2.Scale(p.size, anchor) + child.anchoredPosition;
        return new Vector2(pivotPosition.x + r.xMin - p.xMin, p.yMax - (pivotPosition.y + r.yMax));
    }

    private static bool TextFits(TMP_Text t)
    {
        if (t == null || !t.gameObject.activeInHierarchy) return false;
        t.ForceMeshUpdate();
        return !t.isTextOverflowing && !string.IsNullOrWhiteSpace(t.text);
    }
    // Measure real corners, including the shackle children of the authored lock.
    private static bool WithinVerticalInset(RectTransform plate, RectTransform item, float inset)
    {
        if (plate == null || item == null) return false;
        var corners = new Vector3[4];
        item.GetWorldCorners(corners);
        foreach (var corner in corners)
        {
            float y = plate.InverseTransformPoint(corner).y;
            if (y < plate.rect.yMin + inset - .01f || y > plate.rect.yMax - inset + .01f)
                return false;
        }
        return true;
    }

    private static bool rewardShopPassed;
    private static bool scratchArtOk;
    private static IEnumerator TestRewardShopEntry()
    {
        rewardShopPassed = false;
        var button = Ref<Button>(new SerializedObject(flow), "resultUpgradesButton");
        var manager = game.GetComponent<ScratchCellManager>();
        bool started = button != null && manager != null && game.ChooseNextTicket(ScratchGameManager.TicketKind.Standard);
        if (!started) { TreeCheck("REWARD_SHOP_ENTRY", false, "ticket start failed"); yield break; }
        yield return Hold(1.2f);
        foreach (var cell in manager.ActiveCells)
        {
            if (!game.TicketActive) break;
            if (cell == null || cell.IsComplete) continue;
            var coat = cell.GetComponentInChildren<RawImage>(true);
            if (coat == null) continue;
            var canvas = coat.GetComponentInParent<Canvas>();
            if (canvas == null) continue;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var rt = coat.rectTransform;
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pointerId = -809 };
            pointer.position = RectTransformUtility.WorldToScreenPoint(camera, rt.TransformPoint(rt.rect.center));
            cell.OnPointerDown(pointer);
            for (int i = 0; i < 360 && !cell.IsComplete && game.TicketActive; i++)
            {
                int scan = i % 180, row = scan / 15, col = scan % 15;
                float u = .04f + (row % 2 == 0 ? col : 14 - col) * (.92f / 14f);
                float v = .07f + row * (.86f / 11f);
                pointer.position = RectTransformUtility.WorldToScreenPoint(camera, rt.TransformPoint(new Vector3(
                    Mathf.Lerp(rt.rect.xMin, rt.rect.xMax, u), Mathf.Lerp(rt.rect.yMin, rt.rect.yMax, v), 0)));
                cell.OnDrag(pointer);
                if (i % 15 == 0) yield return null;
            }
            cell.OnPointerUp(pointer);
        }
        float until = Time.realtimeSinceStartup + 15f;
        while (!flow.CanAcknowledgeResult && Time.realtimeSinceStartup < until) yield return null;
        bool ready = flow.ResultPopupVisible && flow.CanAcknowledgeResult && button.gameObject.activeInHierarchy && button.interactable;
        if (ready)
        {
            yield return TreeShot("09_reward_before_shop");
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            yield return Hold(2f);
            rewardShopPassed = flow.ShopContentVisible && !flow.ResultPopupVisible;
            yield return TreeShot("10_reward_shop");
            if (rewardShopPassed) { flow.ContinueAfterUpgrades(); yield return Hold(2f); }
            rewardShopPassed &= flow.CanShowTicketChoices && !flow.ShopOpen;
        }
        TreeCheck("REWARD_SHOP_ENTRY", rewardShopPassed, "real ticket, reward button, shop and return");
    }

    private static bool AuditPurchaseContent(Button button, TMP_Text label, int price)
    {
        if (button == null || label == null) return false;
        var coin = button.transform.Find("SkillBuyCoin")?.GetComponent<Image>();
        var amount = button.transform.Find("SkillBuyPrice")?.GetComponent<TMP_Text>();
        if (coin == null || amount == null || !coin.gameObject.activeInHierarchy ||
            coin.sprite == null || coin.raycastTarget || amount.raycastTarget ||
            !TextFits(label) || !TextFits(amount)) return false;
        var l = label.rectTransform;
        var c = coin.rectTransform;
        var a = amount.rectTransform;
        float left = l.anchoredPosition.x - l.rect.width * .5f;
        float right = a.anchoredPosition.x + a.rect.width * .5f;
        float leftGap = c.anchoredPosition.x - c.rect.width * .5f - (l.anchoredPosition.x + l.rect.width * .5f);
        float rightGap = a.anchoredPosition.x - a.rect.width * .5f - (c.anchoredPosition.x + c.rect.width * .5f);
        return label.text == "ACQUISTA" && amount.text == price.ToString("N0") &&
            AssetDatabase.GetAssetPath(coin.sprite) == "Assets/Art/UI/S02_Classic/Icons/Coin.png" &&
            button.transition == Selectable.Transition.SpriteSwap &&
            label.color.r < .3f && amount.color.r < .3f &&
            Mathf.Abs(left + right) < .5f && right <= ((RectTransform)button.transform).rect.width * .5f - 15f &&
            leftGap >= 15f && rightGap >= 5f &&
            Mathf.Abs(l.anchoredPosition.y) < .1f && Mathf.Abs(c.anchoredPosition.y) < .1f && Mathf.Abs(a.anchoredPosition.y) < .1f;
    }

    private static bool AuditCardStatus(ScratchSkillTreeUI ui, ScratchHoldToBuy node,
        ScratchSkillCatalogV2.Entry entry, TMP_Text title, TMP_Text detail, Button purchase)
    {
        var state = skills.GetPurchaseStatus(entry.id);
        string word;
        Color32 expected;
        switch (state)
        {
            case ScratchPurchaseStatus.Available:
                word = "ACQUISTABILE"; expected = new Color32(234,194,92,255); break;
            case ScratchPurchaseStatus.InsufficientCoins:
                word = "SALDO BASSO"; expected = new Color32(236,151,83,255); break;
            case ScratchPurchaseStatus.MaxLevel:
                word = "COMPLETATO"; expected = new Color32(142,212,157,255); break;
            case ScratchPurchaseStatus.FullGameOnly:
                word = "GIOCO COMPLETO"; expected = new Color32(135,151,142,255); break;
            default:
                word = "BLOCCATO"; expected = new Color32(135,151,142,255); break;
        }
        ui.HoverSkill(entry.id);
        Canvas.ForceUpdateCanvases();
        var border = node.transform.Find("StateBorder")?.GetComponent<Image>();
        var label = node.GetComponentInChildren<TMP_Text>(true);
        int level = skills.GetLevel(entry.id);
        bool ok = border != null && ((Color32)border.color).Equals(expected) &&
            label != null && TextFits(label) && (IsCompactDemoCard(entry) ? AuditCompactCard(node, entry, level, word) : label.text.Contains("<b>" + word)) &&
            detail != null && (string.IsNullOrWhiteSpace(detail.text) || TextFits(detail)) &&
            ((Color32)detail.color).Equals(state == ScratchPurchaseStatus.Available || state == ScratchPurchaseStatus.InsufficientCoins || state == ScratchPurchaseStatus.MaxLevel ? new Color32(177,216,168,255) : state == ScratchPurchaseStatus.PrerequisiteLocked || state == ScratchPurchaseStatus.MilestoneLocked ? new Color32(249,239,216,255) : expected) &&
            purchase != null && purchase.interactable == (state == ScratchPurchaseStatus.Available) &&
            purchase.gameObject.activeSelf == (state == ScratchPurchaseStatus.Available || state == ScratchPurchaseStatus.InsufficientCoins);
        if (!IsCompactDemoCard(entry) && (state == ScratchPurchaseStatus.Available || state == ScratchPurchaseStatus.InsufficientCoins))
            ok &= label != null && label.text.Contains(skills.GetPrice(entry.id).ToString("N0"));
        if (state == ScratchPurchaseStatus.Available)
        {
            var actionLabel = Ref<TMP_Text>(new SerializedObject(ui), "purchaseLabel");
            bool contentOk = AuditPurchaseContent(purchase, actionLabel, skills.GetPrice(entry.id));
            TreeCheck("PURCHASE_CONTENT_" + entry.id, contentOk, "centered authored action, coin and current price");
            ok &= contentOk;
        }
        if (state == ScratchPurchaseStatus.MaxLevel)
        {
            bool clean = label != null && !label.text.Contains(" requisito") && detail.text == "<b>Livello massimo raggiunto</b>";
            TreeCheck("COMPLETED_CARD_CLEAN_" + entry.id, clean, "no obsolete requirement count or repeated completion message");
            ok &= clean;
        }
        if (state == ScratchPurchaseStatus.InsufficientCoins)
        {
            var actionLabel = Ref<TMP_Text>(new SerializedObject(ui), "purchaseLabel");
            bool distinct = actionLabel != null && actionLabel.text == "SALDO BASSO" && TextFits(actionLabel) && purchase != null && !purchase.interactable && purchase.targetGraphic != null && ((Color32)purchase.targetGraphic.color).Equals(new Color32(85,101,93,255));
            var disabledCoin = purchase != null ? purchase.transform.Find("SkillBuyCoin") : null;
            var disabledPrice = purchase != null ? purchase.transform.Find("SkillBuyPrice") : null;
            distinct &= disabledCoin != null && !disabledCoin.gameObject.activeSelf &&
                disabledPrice != null && !disabledPrice.gameObject.activeSelf &&
                actionLabel != null && Mathf.Abs(actionLabel.rectTransform.anchoredPosition.x) < .1f;
            TreeCheck("FUNDS_ACTION_DISTINCT_" + entry.id, distinct, "centered disabled label; coin and price hidden");
            ok &= distinct;
        }
        var panel = detail.transform.parent;
        bool poor = state == ScratchPurchaseStatus.InsufficientCoins;
        bool showFunds = poor || state == ScratchPurchaseStatus.Available;
        bool locked = state == ScratchPurchaseStatus.MilestoneLocked || state == ScratchPurchaseStatus.PrerequisiteLocked;
        bool done = state == ScratchPurchaseStatus.MaxLevel;
        var funds = panel.Find("SkillFundsTrack");
        var fill = panel.Find("SkillFundsFill") as RectTransform;
        var openLock = panel.Find("SkillOpenLock");
        var check = panel.Find("SkillCompleteCheck");
        var cost = panel.Find("SkillCost")?.GetComponent<TMP_Text>();
        ok &= funds != null && funds.gameObject.activeSelf == showFunds && fill != null && fill.gameObject.activeSelf == showFunds &&
            openLock != null && openLock.gameObject.activeSelf == (locked || poor || state == ScratchPurchaseStatus.Available) && check != null && check.gameObject.activeSelf == done;
        if (showFunds)
        {
            bool aligned = cost != null && TextFits(cost) && cost.text == "Saldo: " + wallet.Coins.ToString("N0") + " / " + skills.GetPrice(entry.id).ToString("N0") &&
                fill != null && Mathf.Abs(fill.rect.width - 250f * Mathf.Clamp01((float)wallet.Coins / Mathf.Max(1, skills.GetPrice(entry.id)))) < 1f &&
                detail.text == "Requisiti soddisfatti" && openLock is RectTransform lockRect &&
                Mathf.Abs(lockRect.anchoredPosition.y + 8f - detail.rectTransform.anchoredPosition.y) < .1f &&
                Mathf.Abs(detail.rectTransform.anchoredPosition.y + 119f) < .1f &&
                cost.rectTransform.anchoredPosition.y < detail.rectTransform.anchoredPosition.y - 30f;
            TreeCheck("DETAIL_REQUIREMENTS_ALIGNED_" + entry.id, aligned, "same requirements and separate funds row in both purchase states");
            ok &= aligned;
        }
        else ok &= cost != null && string.IsNullOrEmpty(cost.text);
        if (locked) ok &= TextFits(detail);
        var description = Ref<TMP_Text>(new SerializedObject(ui), "selectedDescription");
        var effectPlate = panel.Find("DetailNextEffectPlate") as RectTransform;
        var statusPlate = panel.Find("DetailStatusPlate") as RectTransform;
        var side = panel.Find("SkillDetailsSidePanel") as RectTransform;
        bool hierarchy = description != null && TextFits(description) && description.fontSize >= 19f &&
            effectPlate != null && statusPlate != null && side != null &&
            title.rectTransform.anchoredPosition.y > effectPlate.anchoredPosition.y &&
            effectPlate.anchoredPosition.y - effectPlate.rect.height * .5f >= description.rectTransform.anchoredPosition.y + description.rectTransform.rect.height * .5f + 2f &&
            description.rectTransform.anchoredPosition.y - description.rectTransform.rect.height * .5f >= statusPlate.anchoredPosition.y + statusPlate.rect.height * .5f + 2f &&
            effectPlate.rect.width <= side.rect.width - 40f && statusPlate.rect.width <= side.rect.width - 40f;
        TreeCheck("DETAIL_GROUP_GEOMETRY_" + entry.id, hierarchy, "title, effect, description and status separated; internal margins");
        ok &= hierarchy;
        if (purchase != null && purchase.gameObject.activeSelf)
        {
            var actionRect = purchase.transform as RectTransform;
            bool grace = side != null && actionRect != null && statusPlate != null &&
                Mathf.Abs(actionRect.anchoredPosition.x - side.anchoredPosition.x) < .1f &&
                (side.rect.width - actionRect.rect.width) * .5f >= 40f &&
                actionRect.anchoredPosition.y - actionRect.rect.height * .5f -
                    (side.anchoredPosition.y - side.rect.height * .5f) >= 24f &&
                statusPlate.anchoredPosition.y - statusPlate.rect.height * .5f -
                    (actionRect.anchoredPosition.y + actionRect.rect.height * .5f) >= 16f &&
                statusPlate.anchoredPosition.y - statusPlate.rect.height * .5f -
                    (actionRect.anchoredPosition.y + actionRect.rect.height * .5f) <= 20f &&
                Mathf.Abs(statusPlate.anchoredPosition.y + 144f) < .1f && Mathf.Abs(statusPlate.rect.height - 100f) < .1f;
            TreeCheck("PURCHASE_BUTTON_GRACE_" + entry.id, grace, "40 px sides, 24 px bottom, fixed status and 16-20 px gap");
            ok &= grace;
            var accent = panel.Find("DetailBranchAccent") as RectTransform;
            var pip = panel.Find("SkillLevelPip0") as RectTransform;
            bool rhythm = accent != null && pip != null && effectPlate != null && description != null && side != null &&
                side.anchoredPosition.y + side.rect.height * .5f - (accent.anchoredPosition.y + accent.rect.height * .5f) >= 20f &&
                pip.anchoredPosition.y - pip.rect.height * .5f - (effectPlate.anchoredPosition.y + effectPlate.rect.height * .5f) >= 16f &&
                Mathf.Abs((effectPlate.anchoredPosition.y - effectPlate.rect.height * .5f - (description.rectTransform.anchoredPosition.y + description.rectTransform.rect.height * .5f)) - (description.rectTransform.anchoredPosition.y - description.rectTransform.rect.height * .5f - (statusPlate.anchoredPosition.y + statusPlate.rect.height * .5f))) <= 4f;
            TreeCheck("DETAIL_VERTICAL_RHYTHM_" + entry.id, rhythm, "accent, levels and balanced description gaps");
            ok &= rhythm;
            var buttonImage = purchase.targetGraphic as Image;
            bool sameShape = buttonImage != null && purchase.spriteState.disabledSprite == buttonImage.sprite;
            TreeCheck("PURCHASE_SHARED_SHAPE_" + entry.id, sameShape, "same base and disabled sprite silhouette");
            ok &= sameShape;
        }
        if (poor && fill != null && purchase != null)
        {
            var action = purchase.transform as RectTransform;
            var track = funds as RectTransform;
            bool gap = action != null && track != null && track.anchoredPosition.y - track.rect.height * .5f - (action.anchoredPosition.y + action.rect.height * .5f) >= 16f;
            TreeCheck("FUNDS_ACTION_GAP_" + entry.id, gap, "minimum 16 px");
            ok &= gap;
            bool lockInset = openLock != null && statusPlate != null && cost != null &&
                WithinVerticalInset(statusPlate, detail.rectTransform, 8f) &&
                detail.rectTransform.anchoredPosition.y - detail.rectTransform.rect.height * .5f -
                    (cost.rectTransform.anchoredPosition.y + cost.rectTransform.rect.height * .5f) >= 6f;
            if (openLock != null)
                foreach (var part in openLock.GetComponentsInChildren<Image>(false))
                    lockInset &= WithinVerticalInset(statusPlate, part.rectTransform, 8f);
            TreeCheck("FUNDS_LOCK_INSET_" + entry.id, lockInset, "visible lock and text inside status plate, clear of amount");
            ok &= lockInset;
        }
        var currentValue = panel.Find("DetailCurrentValue")?.GetComponent<TMP_Text>();
        var futureValue = panel.Find("DetailFutureValue")?.GetComponent<TMP_Text>();
        var effect = panel.Find("SkillNextLevel")?.GetComponent<TMP_Text>();
        ok &= currentValue != null && futureValue != null && effect != null && TextFits(effect);
        if (currentValue != null && futureValue != null && currentValue.gameObject.activeSelf)
        {
            var currentCaption = panel.Find("DetailCurrentCaption")?.GetComponent<TMP_Text>();
            var futureCaption = panel.Find("DetailFutureCaption")?.GetComponent<TMP_Text>();
            var divider = panel.Find("DetailComparisonDivider") as RectTransform;
            ok &= TextFits(currentCaption) && TextFits(futureCaption) && Mathf.Abs(currentCaption.fontSize - futureCaption.fontSize) < .1f && divider != null && Mathf.Abs(divider.anchoredPosition.y - currentValue.rectTransform.anchoredPosition.y) < .1f;
            bool inset = effectPlate != null && effect != null && effect.rectTransform.anchoredPosition.y - effect.rectTransform.rect.height * .5f - (effectPlate.anchoredPosition.y - effectPlate.rect.height * .5f) >= 8f && currentValue.rectTransform.anchoredPosition.y - currentValue.rectTransform.rect.height * .5f - (effect.rectTransform.anchoredPosition.y + effect.rectTransform.rect.height * .5f) >= 4f;
            TreeCheck("COMPARISON_UNIT_INSET_" + entry.id, inset, "unit separated from numbers and plate edge");
            ok &= inset;
            bool captionsInset = currentCaption != null && futureCaption != null && effectPlate != null &&
                WithinVerticalInset(effectPlate, currentCaption.rectTransform, 8f) &&
                WithinVerticalInset(effectPlate, futureCaption.rectTransform, 8f) &&
                currentCaption.rectTransform.anchoredPosition.y - currentCaption.rectTransform.rect.height * .5f -
                    (currentValue.rectTransform.anchoredPosition.y + currentValue.rectTransform.rect.height * .5f) >= 3f &&
                futureCaption.rectTransform.anchoredPosition.y - futureCaption.rectTransform.rect.height * .5f -
                    (futureValue.rectTransform.anchoredPosition.y + futureValue.rectTransform.rect.height * .5f) >= 3f;
            TreeCheck("COMPARISON_CAPTION_INSET_" + entry.id, captionsInset, "captions clear the top edge and values");
            ok &= captionsInset;
            ok &= TextFits(currentValue) && TextFits(futureValue) &&
                futureValue.fontSize >= currentValue.fontSize &&
                currentValue.rectTransform.anchoredPosition.x < futureValue.rectTransform.anchoredPosition.x &&
                Mathf.Abs(currentValue.rectTransform.anchoredPosition.y - futureValue.rectTransform.anchoredPosition.y) < .1f;
        }
        ok &= TextFits(title) && detail.fontSize >= 18f && title.fontSize >= 26f;
        if (IsCompactDemoCard(entry))
        {
            var cardIcon = node.transform.Find("Icon")?.GetComponent<Image>();
            var selectedIcon = panel.Find("SelectedSkillIcon")?.GetComponent<Image>();
            bool sameSprite = cardIcon != null && cardIcon.sprite != null && selectedIcon != null &&
                selectedIcon.isActiveAndEnabled && selectedIcon.sprite == cardIcon.sprite;
            // A square sprite in a square authored Image is not distorted even
            // when Preserve Aspect is unchecked. Validate geometry, not only a flag.
            Rect imageRect = selectedIcon != null ? selectedIcon.GetPixelAdjustedRect() : default;
            Rect spriteRect = sameSprite ? selectedIcon.sprite.rect : default;
            bool validSize = imageRect.width > 0 && imageRect.height > 0 &&
                spriteRect.width > 0 && spriteRect.height > 0;
            float relativeAspectError = validSize
                ? Mathf.Abs((imageRect.width / imageRect.height) / (spriteRect.width / spriteRect.height) - 1f)
                : float.PositiveInfinity;
            bool aspectOk = validSize && (selectedIcon.preserveAspect || relativeAspectError <= .01f);
            bool opticalTicketArt = entry.id == "C03" || entry.id == "C05" || entry.id == "C06";
            bool opticalLayout = selectedIcon != null && Vector2.Distance(selectedIcon.rectTransform.sizeDelta, Vector2.one * (opticalTicketArt || entry.id == "E01" || entry.id == "F01" || entry.id == "F02" || entry.id == "F03" ? 92f : 84f)) < .01f &&
                (!opticalTicketArt || (effect != null && Mathf.Abs(effect.fontSize - 34f) < .01f));
            bool sameArt = sameSprite && aspectOk && opticalLayout;
            TreeCheck((entry.id[0] == 'C' ? "DETAIL_TICKET_MASTERY_SPRITE_" : entry.id[0] == 'E' ? "DETAIL_CASH_FLOW_SPRITE_" : entry.id[0] == 'F' ? "DETAIL_LADY_LUCK_SPRITE_" : "DETAIL_GRATTATURA_SPRITE_") + entry.id, sameArt,
                "sameSprite=" + sameSprite + "|preserveAspect=" + (selectedIcon != null && selectedIcon.preserveAspect) +
                "|image=" + Num(imageRect.width) + "x" + Num(imageRect.height) +
                "|sprite=" + Num(spriteRect.width) + "x" + Num(spriteRect.height) +
                "|relativeAspectError=" + Num(relativeAspectError));
            if (entry.id[0] == 'C') ticketArtOk &= sameArt;
            else if (entry.id[0] == 'E') cashArtOk &= sameArt;
            else if (entry.id[0] == 'F') luckArtOk &= sameArt;
            else scratchArtOk &= sameArt;
        }
        if (entry.id == "G01")
        {
            var cells = game.GetComponent<ScratchCellManager>();
            int baseRadius = cells != null ? Mathf.Clamp(cells.BrushRadius, 1, 128) : 10;
            string Width(int lv) => (100.0 * Mathf.Clamp(baseRadius + 2 * Mathf.Clamp(lv, 0, 5), 1, 128) / baseRadius).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
            bool max = state == ScratchPurchaseStatus.MaxLevel;
            ok &= title.text.Contains("Mega Scratch") && effect != null && effect.text.Contains("Ampiezza della grattata") &&
                (max ? effect.text.Contains(Width(level)) : currentValue != null && futureValue != null && currentValue.text.Contains(Width(level)) && futureValue.text.Contains(Width(level + 1)));
        }
        if (entry.id == "G02")
        {
            var cells = game.GetComponent<ScratchCellManager>();
            int baseRadius = cells != null ? Mathf.Clamp(cells.BrushRadius, 1, 128) : 10;
            string Bonus(int lv) => "+" + (400.0 * Mathf.Clamp(lv, 0, 2) / baseRadius).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
            bool max = state == ScratchPurchaseStatus.MaxLevel;
            ok &= title.text.Contains("Power Start") && effect != null && effect.text.Contains("Bonus al primo tocco") &&
                (max ? effect.text.Contains(Bonus(level)) : currentValue != null && futureValue != null && currentValue.text.Contains(Bonus(level)) && futureValue.text.Contains(Bonus(level + 1)));
        }
        if (entry.id == "G03")
        {
            bool max = state == ScratchPurchaseStatus.MaxLevel;
            ok &= title.text.Contains("Double Scratch") && effect != null && effect.text.Contains("Grattate simultanee") &&
                (max ? effect.text.Contains((level + 1).ToString()) : currentValue != null && futureValue != null && currentValue.text.Contains((level + 1).ToString()) && futureValue.text.Contains((level + 2).ToString()));
        }
        if (entry.id == "G04")
        {
            bool max = state == ScratchPurchaseStatus.MaxLevel;
            ok &= title.text.Contains("Fan Scratch") && effect != null && effect.text.Contains("Grattatura a ventaglio") &&
                (max ? effect.text.Contains("ON") : currentValue != null && futureValue != null && currentValue.text.Contains("OFF") && futureValue.text.Contains("ON"));
        }
        if (entry.id == "G05")
        {
            bool max = state == ScratchPurchaseStatus.MaxLevel;
            var cells = UnityEngine.Object.FindAnyObjectByType<ScratchCellManager>();
            int radius = Mathf.Clamp(cells != null ? cells.BrushRadius : 10, 1, 128);
            string Bonus(int lv) => "+" + (300.0 * Mathf.Clamp(lv, 0, 2) / radius).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
            ok &= title.text.Contains("First Strike") && effect != null && effect.text.Contains("Bonus prima casella") &&
                (max ? effect.text.Contains(Bonus(level)) : currentValue != null && futureValue != null && currentValue.text.Contains(Bonus(level)) && futureValue.text.Contains(Bonus(level + 1)));
        }
        if (entry.id == "G06")
        {
            bool max = state == ScratchPurchaseStatus.MaxLevel;
            string Surface(int lv) => (85 - Mathf.Clamp(lv, 0, 2) * 5) + "%";
            ok &= title.text.Contains("Clean Scratch") && effect != null && effect.text.Contains("Superficie da grattare") &&
                (max ? effect.text.Contains(Surface(level)) : currentValue != null && futureValue != null && currentValue.text.Contains(Surface(level)) && futureValue.text.Contains(Surface(level + 1)));
        }
        if (entry.id == "G07")
        {
            bool max = state == ScratchPurchaseStatus.MaxLevel;
            ok &= title.text.Contains("Continuous Scratch") && effect != null && effect.text.Contains("Grattatura continua") &&
                (max ? effect.text.Contains("ON") : currentValue != null && futureValue != null && currentValue.text.Contains("OFF") && futureValue.text.Contains("ON"));
        }
        if (entry.id == "G08")
        {
            ok &= title.text.Contains("Titan Scratch") && effect != null && effect.text.Contains("2,5") && effect.text.Contains("+3 strisce extra");
        }
        if (entry.id[0] == 'C' && entry.demoEligible)
        {
            bool ticketCopyOk = false;
            if (title != null && description != null && effect != null)
            switch (entry.id)
            {
                case "C01": ticketCopyOk = title.text == "<b>Lucky Peek I</b>" && description.text == "Scopri un simbolo casuale prima ancora di grattare." && effect.text.Contains("Simboli in anteprima") && (state == ScratchPurchaseStatus.MaxLevel ? effect.text.Contains((1).ToString()) : currentValue != null && futureValue != null && currentValue.gameObject.activeSelf && currentValue.text.Contains((0).ToString()) && futureValue.text.Contains((1).ToString())); break;
                case "C02": ticketCopyOk = title.text == "<b>Lucky Peek II</b>" && description.text == "Scopri due simboli casuali prima ancora di grattare." && effect.text.Contains("Simboli in anteprima") && (state == ScratchPurchaseStatus.MaxLevel ? effect.text.Contains((2).ToString()) : currentValue != null && futureValue != null && currentValue.gameObject.activeSelf && currentValue.text.Contains((1).ToString()) && futureValue.text.Contains((2).ToString())); break;
                case "C03": ticketCopyOk = title.text == "<b>FORTUNATO</b>" && description.text == "Un nuovo biglietto, vincite ancora più ricche." && effect.text.Contains("ALZA LA POSTA!") && currentValue != null && !currentValue.gameObject.activeSelf && futureValue != null && !futureValue.gameObject.activeSelf; break;
                case "C04": ticketCopyOk = title.text == "<b>Lucky Peek III</b>" && description.text == "Scopri tre simboli casuali prima ancora di grattare." && effect.text.Contains("Simboli in anteprima") && (state == ScratchPurchaseStatus.MaxLevel ? effect.text.Contains((3).ToString()) : currentValue != null && futureValue != null && currentValue.gameObject.activeSelf && currentValue.text.Contains((2).ToString()) && futureValue.text.Contains((3).ToString())); break;
                case "C05": ticketCopyOk = title.text == "<b>DORATO</b>" && description.text == "Combinazioni più grandi, premi da capogiro." && effect.text.Contains("PUNTA IN GRANDE!") && currentValue != null && !currentValue.gameObject.activeSelf && futureValue != null && !futureValue.gameObject.activeSelf; break;
                case "C06": ticketCopyOk = title.text == "<b>Hawk Eye</b>" && description.text == "Scopri una casella a tua scelta senza grattarla. Una volta per biglietto.\nClic destro o CTRL + clic" && effect.text.Contains("UN'OCCHIATA GRATIS") && currentValue != null && !currentValue.gameObject.activeSelf && futureValue != null && !futureValue.gameObject.activeSelf; break;
                case "C11": ticketCopyOk = title.text == "<b>Extra Pick</b>" && description.text == "Gratta una casella in più." && effect.text.Contains("Caselle grattabili") && (state == ScratchPurchaseStatus.MaxLevel ? effect.text.Contains((3 + level).ToString()) : currentValue != null && futureValue != null && currentValue.gameObject.activeSelf && currentValue.text.Contains((3 + level).ToString()) && futureValue.text.Contains((4 + level).ToString())); break;
            }
            TreeCheck("TICKET_MASTERY_COPY_" + entry.id, ticketCopyOk, "approved name, description and benefit in actual UI");
            ok &= ticketCopyOk;
        }
        if (entry.id[0] == 'E' && entry.demoEligible)
        {
            string expectedTitle = null, expectedDescription = null, expectedEffect = null;
            switch (entry.id)
            {
                case "E01": expectedTitle = "Money Rain"; expectedDescription = "Ogni vincita vale di più."; expectedEffect = "Bonus premio base"; break;
                case "E02": expectedTitle = "Golden Coppia"; expectedDescription = "Una coppia che vale oro."; expectedEffect = "Bonus coppia"; break;
                case "E03": expectedTitle = "Golden Tris"; expectedDescription = "Tre is magic number"; expectedEffect = "Bonus tris"; break;
                case "E04": expectedTitle = "Jackpot"; expectedDescription = "Il banco piange."; expectedEffect = "Bonus poker e cinquina"; break;
                case "E05": expectedTitle = "Cash Back"; expectedDescription = "Non rimani mai a mani vuote."; expectedEffect = "Monete + quota del biglietto"; break;
                case "E06": expectedTitle = "Hot Streak"; expectedDescription = "Più vinci di fila, più incassi."; expectedEffect = "Per vincita consecutiva"; break;
            }
            if (entry.id == "E05") expectedDescription += "\n<size=85%>Rimborso se non vinci, a grattate concluse.</size>";
            if (entry.id == "E06") expectedDescription += "\n<size=85%>Il bonus si azzera alla prima perdita.</size>";
            bool cashCopyOk = expectedTitle != null && title.text == "<b>" + expectedTitle + "</b>" &&
                description != null && description.text == expectedDescription && effect != null && effect.text.Contains(expectedEffect);
            if (entry.id == "E05")
            {
                string Refund(int lv) => lv <= 0 ? "0" : (Mathf.Clamp(lv, 1, 2) * 3) + " + 20%";
                bool max = state == ScratchPurchaseStatus.MaxLevel;
                cashCopyOk &= max ? effect != null && effect.text.Contains(Refund(level)) :
                    currentValue != null && futureValue != null && currentValue.gameObject.activeSelf &&
                    currentValue.text.Contains(">" + Refund(level) + "</b>") &&
                    futureValue.text.Contains(">" + Refund(level + 1) + "</b>");
            }
            if (entry.id == "E06") cashCopyOk &= effect != null && effect.text.Contains("<b>+5%</b>") && effect.text.Contains("max +20%");
            TreeCheck("CASH_FLOW_COPY_" + entry.id, cashCopyOk, "approved name, description and benefit in actual UI");
            ok &= cashCopyOk;
        }
        if (entry.id[0] == 'F' && entry.demoEligible)
        {
            string expectedTitle = null, expectedDescription = null, before = null, after = null;
            switch (entry.id)
            {
                case "F01": expectedTitle = "Lucky Charm I"; expectedDescription = "Un piccolo aiutino.\n<size=85%>Un simbolo casuale è favorito a ogni biglietto.</size>"; before = "+0%"; after = "+15%"; break;
                case "F02": expectedTitle = "Lucky Charm II"; expectedDescription = "La fortuna ci ha preso gusto."; before = "+15%"; after = "+35%"; break;
                case "F03": expectedTitle = "Lucky Charm III"; expectedDescription = "Non c'è due senza tre.\n<size=85%>Non garantisce combinazioni.</size>"; before = "+35%"; after = "+60%"; break;
                case "F04": expectedTitle = "Jolly"; expectedDescription = "Un jolly nella manica.\n<size=85%>Anteprima gratuita nei primi 8 DORATO.\nPoi 10% di probabilità per biglietto.\nVale solo se grattato.</size>"; break;
            }
            bool luckCopyOk = expectedTitle != null && title != null && title.text == "<b>" + expectedTitle + "</b>" &&
                description != null && description.text == expectedDescription && effect != null;
            if (entry.id == "F04")
                luckCopyOk &= effect != null && effect.text.Contains("<b>8 DORATO</b>") && effect.text.Contains("\n<size=55%><color=#D3E0D5>Con jolly garantito");
            else
                luckCopyOk &= effect != null && effect.text.Contains("Peso del simbolo favorito") &&
                    (state == ScratchPurchaseStatus.MaxLevel ? effect.text.Contains("<b>" + after + "</b>") :
                    currentValue != null && futureValue != null && currentValue.gameObject.activeSelf && futureValue.gameObject.activeSelf &&
                    currentValue.text.Contains("<b>" + before + "</b>") && futureValue.text.Contains("<b>" + after + "</b>"));
            TreeCheck("LADY_LUCK_COPY_" + entry.id, luckCopyOk, "approved name, description and benefit in actual UI");
            ok &= luckCopyOk;
        }
        TreeCheck("DETAIL_READABILITY_" + entry.id, ok, "state=" + state + "|title=" + title.fontSize + "|status=" + detail.fontSize);
        if (openLock != null && openLock.gameObject.activeSelf)
        {
            var closed = openLock.Find("ShackleClosed");
            var opened = openLock.Find("ShackleRight");
            var lockImage = openLock.GetComponent<Image>();
            ok &= closed != null && closed.gameObject.activeSelf == locked && opened != null && opened.gameObject.activeSelf == !locked &&
                lockImage != null && ((Color32)lockImage.color).Equals(locked ? new Color32(234,194,92,255) : new Color32(177,216,168,255));
        }
        for (int i = 0; i < 5; i++)
        {
            var pip = panel.Find("SkillLevelPip" + i)?.GetComponent<Image>();
            ok &= pip != null && pip.gameObject.activeSelf == (i < entry.maxLevel);
            if (pip != null && i < entry.maxLevel) ok &= Mathf.Abs(pip.rectTransform.anchoredPosition.x - (675 + (i - (entry.maxLevel - 1) * .5f) * 23f)) < .1f;
            if (pip != null && i < level) ok &= ((Color32)pip.color).Equals(new Color32(234,194,92,255));
        }
        if (IsCompactDemoCard(entry))
            ok &= AuditCompactCard(node, entry, level, word);
        else if (level > 0)
            ok &= label != null && label.text.Contains("PRESO " + level + "/" + entry.maxLevel) &&
                title != null && title.text.Contains(entry.title) && !title.text.Contains(level + " / " + entry.maxLevel);
        else
            ok &= label != null && !label.text.Contains("PRESO ");
        return ok;
    }

    private static bool ticketArtOk;
    private static bool ticketPurchaseSweepPassed;
    private static bool cashArtOk;
    private static bool luckArtOk;
    private static bool luckPurchaseSweepPassed;
    private static bool cashPurchaseSweepPassed;
    private static bool IsCompactDemoCard(ScratchSkillCatalogV2.Entry entry) => entry.demoEligible && (entry.id[0] == 'G' || entry.id[0] == 'C' || entry.id[0] == 'E' || entry.id[0] == 'F');

    // The title is authored in the scene; this only describes the expected layout.
    private static string ExpectedCompactTitle(ScratchSkillCatalogV2.Entry entry)
    {
        switch (entry.id)
        {
            case "G01": case "G03": case "G04": case "G06": case "G07": case "G08":
            case "C01": case "C02": case "C04":
            case "E02": case "E03":
            case "F01": case "F02": case "F03":
                int separator = entry.title.IndexOf(' ');
                return separator < 0 ? entry.title : entry.title.Substring(0, separator) + "\n" + entry.title.Substring(separator + 1);
            default: return entry.title;
        }
    }

    private static bool AuditCompactCard(ScratchHoldToBuy node, ScratchSkillCatalogV2.Entry entry, int level, string word)
    {
        var label = node.GetComponentInChildren<TMP_Text>(true);
        var state = node.transform.Find("CompactState")?.GetComponent<TMP_Text>();
        var icon = node.transform.Find("Icon")?.GetComponent<Image>();
        bool opticalTicketArt = entry.id == "C03" || entry.id == "C05" || entry.id == "C06" || entry.id == "E01" || entry.id == "F01" || entry.id == "F02" || entry.id == "F03";
        string expectedTitle = ExpectedCompactTitle(entry);
        bool twoLines = expectedTitle.Contains("\n");
        bool ok = label != null && label.text == expectedTitle && TextFits(label) && label.textInfo.lineCount == (twoLines ? 2 : 1) && !label.enableAutoSizing && Mathf.Abs(label.fontSize - 17f) < .01f &&
            Vector2.Distance(label.rectTransform.anchoredPosition, new Vector2(93f, twoLines ? -3f : -11f)) < .01f &&
            Mathf.Abs(label.rectTransform.rect.width - 120f) < .01f && Mathf.Abs(label.rectTransform.rect.height - (twoLines ? 40f : 29f)) < .01f &&
            Mathf.Abs(label.lineSpacing - (twoLines ? -5f : 0f)) < .01f &&
            state != null && state.text == "<b>" + word + "</b>" && TextFits(state) && state.textInfo.lineCount == 1 && state.fontSize >= 12f &&
            icon != null && Vector2.Distance(icon.rectTransform.sizeDelta, Vector2.one * (opticalTicketArt ? 84f : 76f)) < .01f &&
            Vector2.Distance(icon.rectTransform.anchoredPosition, opticalTicketArt ? new Vector2(5f, -11f) : new Vector2(9f, -15f)) < .01f &&
            Vector2.Distance(state.rectTransform.anchoredPosition, new Vector2(93f, -65f)) < .01f;
        for (int i = 0; i < entry.maxLevel; i++)
        {
            var pip = node.transform.Find("CompactLevel" + i)?.GetComponent<Image>();
            ok &= pip != null && pip.gameObject.activeSelf && !pip.raycastTarget && pip.rectTransform.rect.height >= 14f &&
                Vector2.Distance(pip.rectTransform.anchoredPosition, new Vector2(93f + 23f * i, -45f)) < .01f &&
                ((Color32)pip.color).Equals(i < level ? new Color32(234,194,92,255) : new Color32(100,125,111,255));
        }
        ok &= node.transform.Find("CompactLevel" + entry.maxLevel) == null;
        if (label != null)
        {
            var cardRect = node.transform as RectTransform;
            label.ForceMeshUpdate();
            Vector3 right = cardRect.InverseTransformPoint(label.rectTransform.TransformPoint(label.textBounds.max));
            float rightMargin = cardRect.rect.xMax - right.x;
            bool grace = Vector3.Distance(label.rectTransform.localScale, Vector3.one) < .01f && rightMargin >= 8f;
            TreeCheck("COMPACT_TITLE_GRACE_" + entry.id, grace, "uncompressed text; right margin=" + rightMargin.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            ok &= grace;
        }
        TreeCheck((entry.id[0] == 'C' ? "COMPACT_TICKET_MASTERY_" : entry.id[0] == 'E' ? "COMPACT_CASH_FLOW_" : entry.id[0] == 'F' ? "COMPACT_LADY_LUCK_" : "COMPACT_GRATTATURA_") + entry.id, ok, "title, icon geometry, rectangular levels, state; no price or explanation");
        return ok;
    }

    // Late isolated diagnostic: use the real shop purchase path, not direct skill grants.
    // Seed only completed-ticket counters; the ordinary reward flow was already tested.
    private static bool scratchPurchaseSweepPassed;
    private static IEnumerator TestAllScratchPurchases(ScratchSkillTreeUI ui,
        Dictionary<string, ScratchHoldToBuy> nodes, TMP_Text title, TMP_Text status, Button purchase)
    {
        scratchPurchaseSweepPassed = false;
        ticketPurchaseSweepPassed = false;
        cashPurchaseSweepPassed = false;
        luckPurchaseSweepPassed = false;
        if (!ScratchGameFeelPrefs.Active || game.TicketActive || !flow.CanShowTicketChoices)
        { TreeCheck("GRATTATURA_PURCHASE_SWEEP", false, "isolated selection required"); yield break; }
        var countsField = typeof(ScratchGameManager).GetField("completedByTier",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var counts = countsField?.GetValue(game) as int[];
        if (counts == null || counts.Length != 4)
        { TreeCheck("GRATTATURA_PURCHASE_SWEEP", false, "ticket milestone fixture unavailable"); yield break; }

        counts[(int)ScratchGameManager.TicketKind.Standard] = Mathf.Max(3, counts[(int)ScratchGameManager.TicketKind.Standard]);
        counts[(int)ScratchGameManager.TicketKind.Fortunato] = 24;
        counts[(int)ScratchGameManager.TicketKind.Gold] = 17;
        rows.Add("GRATTATURA_FIXTURE;INFO;synthetic ticket counts 3/24/17; real shop purchases; no real save writes");
        wallet.CreditForAutoplayTest(100000);
        flow.OpenShop();
        yield return Hold(2f);
        if (!flow.ShopContentVisible)
        { TreeCheck("GRATTATURA_PURCHASE_SWEEP", false, "shop unavailable"); yield break; }
        bool ok = true;
        int coveredLevels = 0, ticketLevels = 0, cashLevels = 0, luckLevels = 0;
        bool luckOk = true;
        var counter = Ref<TMP_Text>(new SerializedObject(ui), "pageLabel");
        bool cashOk = true;
        bool ticketOk = true;
        // Purchase ticket prerequisites in dependency order, then Scratch Power.
        foreach (string id in new[] { "C01", "C03", "C02", "C11", "C04", "C05", "C06", "G01", "G02", "G03", "G04", "G05", "G06", "G07", "G08", "E01", "E02", "E03", "E04", "E05", "E06", "F01", "F02", "F03", "F04" })
        {
            var entry = ScratchSkillCatalogV2.Find(id);
            if (entry == null || !nodes.TryGetValue(id, out var card))
            { TreeCheck("SWEEP_" + id, false, "missing catalog or card"); ok = false; continue; }
            bool scratch = id.StartsWith("G", StringComparison.Ordinal);
            bool ticket = id.StartsWith("C", StringComparison.Ordinal);
            bool cash = id.StartsWith("E", StringComparison.Ordinal);
            bool luck = id.StartsWith("F", StringComparison.Ordinal);
            int start = skills.GetLevel(id);
            if (scratch && start == 0 && (id == "G07" || id == "G08"))
            {
                int tier = (int)(id == "G07" ? ScratchGameManager.TicketKind.Fortunato : ScratchGameManager.TicketKind.Gold);
                int savedCount = counts[tier];
                counts[tier] = id == "G07" ? 18 : 4;
                ui.Refresh(); ui.RevealSkill(id);
                int balance = wallet.Coins;
                bool gated = skills.GetPurchaseStatus(id) == ScratchPurchaseStatus.MilestoneLocked &&
                    !ui.QaClickSelectedPurchase() && !skills.TryPurchase(id) &&
                    wallet.Coins == balance && skills.GetLevel(id) == 0;
                TreeCheck("SWEEP_MILESTONE_" + id, gated, "one ticket below the required milestone; no debit or level gain");
                ok &= gated;
                counts[tier] = savedCount;
                ui.Refresh();
            }
            if (ticket && start == 0 && (id == "C04" || id == "C05" || id == "C06"))
            {
                int tier = (int)(id == "C06" ? ScratchGameManager.TicketKind.Gold : ScratchGameManager.TicketKind.Fortunato);
                int savedCount = counts[tier];
                counts[tier] = id == "C04" ? 21 : id == "C05" ? 23 : 10;
                ui.Refresh(); ui.RevealSkill(id);
                int balance = wallet.Coins;
                bool gated = skills.GetPurchaseStatus(id) == ScratchPurchaseStatus.MilestoneLocked &&
                    !ui.QaClickSelectedPurchase() && !skills.TryPurchase(id) && wallet.Coins == balance && skills.GetLevel(id) == 0;
                TreeCheck("TICKET_SWEEP_MILESTONE_" + id, gated, "one ticket below milestone; no debit or level gain");
                ticketOk &= gated;
                counts[tier] = savedCount;
                ui.Refresh();
            }
            if (cash && start == 0 && id == "E06")
            {
                int tier = (int)ScratchGameManager.TicketKind.Fortunato;
                int savedCount = counts[tier];
                counts[tier] = 15;
                ui.Refresh(); ui.RevealSkill(id);
                int balance = wallet.Coins;
                bool gated = skills.GetPurchaseStatus(id) == ScratchPurchaseStatus.MilestoneLocked &&
                    !ui.QaClickSelectedPurchase() && !skills.TryPurchase(id) &&
                    wallet.Coins == balance && skills.GetLevel(id) == 0;
                TreeCheck("CASH_SWEEP_MILESTONE_" + id, gated, "one ticket below milestone; no debit or level gain");
                cashOk &= gated;
                counts[tier] = savedCount;
                ui.Refresh();
            }
            if (luck && start == 0 && entry.requiredGold > 0)
            {
                int tier = (int)ScratchGameManager.TicketKind.Gold;
                int savedCount = counts[tier];
                counts[tier] = entry.requiredGold - 1;
                ui.Refresh(); ui.RevealSkill(id);
                int balance = wallet.Coins;
                bool gated = skills.GetPurchaseStatus(id) == ScratchPurchaseStatus.MilestoneLocked &&
                    !ui.QaClickSelectedPurchase() && !skills.TryPurchase(id) &&
                    wallet.Coins == balance && skills.GetLevel(id) == 0;
                TreeCheck("LUCK_SWEEP_MILESTONE_" + id, gated, "one ticket below milestone; no debit or level gain");
                luckOk &= gated;
                counts[tier] = savedCount;
                ui.Refresh();
            }
            if (scratch && start > 0) rows.Add("SWEEP_" + id + ";INFO;already owned from earlier purchase stage: " + start);
            for (int level = start; level < entry.maxLevel; level++)
            {
                ui.RevealSkill(id);
                Canvas.ForceUpdateCanvases();
                int coins = wallet.Coins;
                int price = skills.GetPrice(id);
                if ((scratch || ticket || cash || luck) && level == start && coins > 0)
                {
                    bool emptied = wallet.TrySpendCoins(coins);
                    ui.Refresh(); ui.RevealSkill(id);
                    bool denied = emptied && skills.GetPurchaseStatus(id) == ScratchPurchaseStatus.InsufficientCoins &&
                        !ui.QaClickSelectedPurchase() && !skills.TryPurchase(id) && wallet.Coins == 0 && skills.GetLevel(id) == level;
                    TreeCheck("SWEEP_LOW_BALANCE_" + id, denied, "no debit or level gain on insufficient funds");
                    if (ticket) ticketOk &= denied; else if (cash) cashOk &= denied; else if (luck) luckOk &= denied; else ok &= denied;
                    if (emptied) wallet.CreditForAutoplayTest(coins);
                    ui.Refresh(); ui.RevealSkill(id);
                    Canvas.ForceUpdateCanvases();
                }
                bool available = skills.GetPurchaseStatus(id) == ScratchPurchaseStatus.Available;
                if (id == "F04" && level == start)
                {
                    bool singularOk = skills.PurchasableCount == 1 && counter != null && counter.text == "1 POTENZIAMENTO ACQUISTABILE" && TextFits(counter);
                    TreeCheck("PURCHASABLE_COUNTER_SINGULAR", singularOk, counter != null ? counter.text : "missing");
                    luckOk &= singularOk;
                }
                bool beforeUi = AuditCardStatus(ui, card, entry, title, status, purchase);
                bool clicked = available && ui.QaClickSelectedPurchase();
                bool bought = clicked && skills.GetLevel(id) == level + 1 && wallet.Coins == coins - price &&
                    ScratchGameFeelPrefs.GetInt("STR_GDDV2_Skill_" + id) == level + 1;
                Canvas.ForceUpdateCanvases();
                bool afterUi = AuditCardStatus(ui, card, entry, title, status, purchase);
                TreeCheck("SWEEP_" + id + "_L" + (level + 1), bought && beforeUi && afterUi,
                    "available=" + available + "|purchase=" + bought + "|before UI=" + beforeUi + "|after UI=" + afterUi + "|price=" + price);
                if (ticket) ticketOk &= bought && beforeUi && afterUi;
                else if (cash) cashOk &= bought && beforeUi && afterUi;
                else if (luck) luckOk &= bought && beforeUi && afterUi;
                else ok &= bought && beforeUi && afterUi;
                if (!bought) break;
                if (level == entry.maxLevel - 1) yield return TreeShot("11_max_" + id);
            }
            ui.RevealSkill(id);
            Canvas.ForceUpdateCanvases();
            int finalCoins = wallet.Coins;
            int finalLevel = skills.GetLevel(id);
            bool max = finalLevel == entry.maxLevel && skills.GetPurchaseStatus(id) == ScratchPurchaseStatus.MaxLevel;
            bool refused = !ui.QaClickSelectedPurchase() && !skills.TryPurchase(id) &&
                wallet.Coins == finalCoins && skills.GetLevel(id) == finalLevel;
            TreeCheck("SWEEP_MAX_" + id, max && refused, "max level and duplicate purchase rejected");
            if (ticket) { ticketOk &= max && refused; ticketLevels += finalLevel; }
            else if (cash) { cashOk &= max && refused; cashLevels += finalLevel; }
            else if (luck) { luckOk &= max && refused; luckLevels += finalLevel; }
            else { ok &= max && refused; coveredLevels += finalLevel; }
        }
        var cells = game.GetComponent<ScratchCellManager>();
        bool effects = cells != null && cells.EffectiveBrushRadius == cells.BrushRadius + 10 &&
            cells.FirstStrokeBonus == 8 && cells.AdditionalScratchStripes == 2 &&
            cells.ScratchPercentage == 75 && cells.FanModeEnabled && cells.ContinuousDragEnabled &&
            cells.SkillValue(SkillStat.FirstCellRadius) == 6 && skills.TitanUnlocked && skills.TitanCharges == 1;
        TreeCheck("SWEEP_LIVE_EFFECTS", effects, "all purchased scratch modifiers and initial Titan charge");
        flow.ContinueAfterUpgrades();
        yield return Hold(2f);
        bool returned = flow.CanShowTicketChoices && !flow.ShopOpen;
        ticketPurchaseSweepPassed = ticketOk && ticketLevels == 8 && returned;
        TreeCheck("TICKET_MASTERY_PURCHASE_SWEEP", ticketPurchaseSweepPassed, "owned levels=" + ticketLevels + "/8|returned=" + returned);
        cashPurchaseSweepPassed = cashOk && cashLevels == 16 && returned;
        TreeCheck("CASH_FLOW_PURCHASE_SWEEP", cashPurchaseSweepPassed, "owned levels=" + cashLevels + "/16|returned=" + returned);
        luckPurchaseSweepPassed = luckOk && luckLevels == 4 && returned;
        TreeCheck("LADY_LUCK_PURCHASE_SWEEP", luckPurchaseSweepPassed, "owned levels=" + luckLevels + "/4|returned=" + returned);
        scratchPurchaseSweepPassed = ok && effects && coveredLevels == 16 && returned;
        TreeCheck("GRATTATURA_PURCHASE_SWEEP", scratchPurchaseSweepPassed,
            "owned levels=" + coveredLevels + "/16|returned=" + returned);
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
        // Audit exact art once per node; do not make a visual failure invalidate a purchase.
        scratchArtOk = true;
        var distinctSprites = new HashSet<Sprite>();
        int scratchSpriteCount = 0;
        foreach (var entry in ScratchSkillCatalogV2.All)
        {
            if (!entry.demoEligible || !entry.id.StartsWith("G", StringComparison.Ordinal)) continue;
            var icon = nodes.TryGetValue(entry.id, out var card) ? card.transform.Find("Icon")?.GetComponent<Image>() : null;
            string expected = "Assets/Art/PhysicalPrint/Upgrades/Grattata/" + entry.id + "_" + entry.title.Replace(" ", "") + ".png";
            string actual = icon != null && icon.sprite != null ? AssetDatabase.GetAssetPath(icon.sprite) : "(missing)";
            scratchSpriteCount++;
            var imported = AssetDatabase.LoadAssetAtPath<Sprite>(expected);
            var importer = AssetImporter.GetAtPath(expected) as TextureImporter;
            bool matches = actual == expected && imported != null && icon != null && icon.sprite == imported &&
                icon.enabled && icon.preserveAspect && distinctSprites.Add(imported);
            bool importOk = importer != null && importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single && importer.alphaSource == TextureImporterAlphaSource.FromInput && importer.alphaIsTransparency;
            TreeCheck("APPROVED_GRATTATURA_SPRITE_" + entry.id, matches, "expected=" + expected + "|actual=" + actual + "|unique, aspect preserved");
            TreeCheck("GRATTATURA_IMPORT_" + entry.id, importOk, "single sprite, source alpha, transparency");
            scratchArtOk &= matches && importOk;
        }
        bool allScratchSprites = scratchSpriteCount == 8 && distinctSprites.Count == 8;
        TreeCheck("GRATTATURA_SPRITE_COVERAGE", allScratchSprites, "eight distinct G01-G08 sprites");
        scratchArtOk &= allScratchSprites;
        ticketArtOk = true;
        var ticketSprites = new HashSet<Sprite>();
        int ticketCount = 0;
        foreach (var entry in ScratchSkillCatalogV2.All)
        {
            if (!entry.demoEligible || entry.id[0] != 'C') continue;
            ticketCount++;
            string file;
            switch (entry.id)
            {
                case "C01": case "C02": case "C04": file = entry.id + ".png"; break;
                case "C03": file = "FORTUNATO.png"; break;
                case "C05": file = "DORATO.png"; break;
                case "C06": file = "C06_HawkEye.png"; break;
                case "C11": file = "C11_ExtraPick.png"; break;
                default: TreeCheck("TICKET_UNKNOWN_" + entry.id, false, "unexpected demo entry"); ticketArtOk = false; continue;
            }
            string expected = "Assets/Art/PhysicalPrint/Upgrades/Biglietti/" + file;
            var icon = nodes.TryGetValue(entry.id, out var card) ? card.transform.Find("Icon")?.GetComponent<Image>() : null;
            var imported = AssetDatabase.LoadAssetAtPath<Sprite>(expected);
            var importer = AssetImporter.GetAtPath(expected) as TextureImporter;
            string actual = icon != null && icon.sprite != null ? AssetDatabase.GetAssetPath(icon.sprite) : "(missing)";
            bool matches = actual == expected && imported != null && icon != null && icon.sprite == imported && icon.enabled && icon.preserveAspect && ticketSprites.Add(imported);
            bool importOk = importer != null && importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single && importer.alphaSource == TextureImporterAlphaSource.FromInput && importer.alphaIsTransparency;
            TreeCheck("APPROVED_TICKET_MASTERY_SPRITE_" + entry.id, matches, "expected=" + expected + "|actual=" + actual);
            TreeCheck("TICKET_MASTERY_IMPORT_" + entry.id, importOk, "single sprite, source alpha, transparency");
            ticketArtOk &= matches && importOk;
        }
        ticketArtOk &= ticketCount == 7 && ticketSprites.Count == 7;
        TreeCheck("TICKET_MASTERY_SPRITE_COVERAGE", ticketArtOk, "seven distinct approved sprites");
        cashArtOk = true;
        var cashSprites = new HashSet<Sprite>();
        int cashCount = 0;
        foreach (var entry in ScratchSkillCatalogV2.All)
        {
            if (!entry.demoEligible || entry.id[0] != 'E') continue;
            cashCount++;
            string expected = "Assets/Art/PhysicalPrint/Economy/" + entry.id + "_" + entry.title.Replace(" ", "") + ".png";
            var icon = nodes.TryGetValue(entry.id, out var cashCard) ? cashCard.transform.Find("Icon")?.GetComponent<Image>() : null;
            var imported = AssetDatabase.LoadAssetAtPath<Sprite>(expected);
            var importer = AssetImporter.GetAtPath(expected) as TextureImporter;
            bool matches = imported != null && icon != null && icon.sprite == imported && icon.enabled &&
                icon.preserveAspect && cashSprites.Add(imported);
            bool importOk = importer != null && importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single && importer.alphaSource == TextureImporterAlphaSource.FromInput && importer.alphaIsTransparency;
            TreeCheck("APPROVED_CASH_FLOW_SPRITE_" + entry.id, matches, expected);
            TreeCheck("CASH_FLOW_IMPORT_" + entry.id, importOk, "single sprite, source alpha, transparency");
            cashArtOk &= matches && importOk;
        }
        cashArtOk &= cashCount == 6 && cashSprites.Count == 6;
        TreeCheck("CASH_FLOW_SPRITE_COVERAGE", cashArtOk, "six distinct approved sprites");
        luckArtOk = true;
        var luckSprites = new HashSet<Sprite>();
        int luckCount = 0;
        foreach (var entry in ScratchSkillCatalogV2.All)
        {
            if (!entry.demoEligible || entry.id[0] != 'F') continue;
            luckCount++;
            string expected = "Assets/Art/PhysicalPrint/Upgrades/Lucky/" + entry.id + "_" + entry.title.Replace(" ", "") + ".png";
            var icon = nodes.TryGetValue(entry.id, out var luckCard) ? luckCard.transform.Find("Icon")?.GetComponent<Image>() : null;
            var imported = AssetDatabase.LoadAssetAtPath<Sprite>(expected);
            var importer = AssetImporter.GetAtPath(expected) as TextureImporter;
            bool matches = imported != null && icon != null && icon.sprite == imported && icon.enabled &&
                icon.preserveAspect && luckSprites.Add(imported);
            bool importOk = importer != null && importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single && importer.alphaSource == TextureImporterAlphaSource.FromInput && importer.alphaIsTransparency;
            TreeCheck("APPROVED_LADY_LUCK_SPRITE_" + entry.id, matches, expected);
            TreeCheck("LADY_LUCK_IMPORT_" + entry.id, importOk, "single sprite, source alpha, transparency");
            luckArtOk &= matches && importOk;
        }
        luckArtOk &= luckCount == 4 && luckSprites.Count == 4;
        TreeCheck("LADY_LUCK_SPRITE_COVERAGE", luckArtOk, "four distinct approved sprites");
        // Direct diagnostic entry; not a claim that the reward popup path works.
        flow.OpenShop();
        yield return Hold(2f);
        bool opened = flow.ShopContentVisible;
        TreeStage("OPEN_DIAGNOSTIC", opened);
        if (!opened) { Finish("Apertura diagnostica fallita"); yield break; }
        rows.Add("ENTRY;INFO;direct OpenShop diagnostic; reward-popup tested after return");
        rows.Add("VIEW;INFO;screen=" + Screen.width + "x" + Screen.height + "|viewport=" +
            Num(viewport.rect.width) + "x" + Num(viewport.rect.height) + "|zoom=" + Num(nav.Zoom));
        yield return TreeShot("00_initial");
        var overviewPanel = title.transform.parent;
        bool overviewOk = overviewPanel.Find("SkillOverviewHint")?.gameObject.activeInHierarchy == true &&
            overviewPanel.Find("SkillBuyButton")?.gameObject.activeInHierarchy == false &&
            overviewPanel.Find("DetailBranchAccent")?.gameObject.activeInHierarchy == false &&
            overviewPanel.Find("DetailOverviewPlate")?.gameObject.activeInHierarchy == true &&
            overviewPanel.Find("DetailGoalCaption")?.gameObject.activeInHierarchy == true &&
            overviewPanel.parent.Find("CurtainInstructions")?.gameObject.activeInHierarchy == false;
        TreeCheck("OVERVIEW_VISUAL_HIERARCHY", overviewOk, "no demo count, no fake purchase, overview hint visible");

        bool catalog = duplicates == 0 && nodes.Count == 90 && ScratchSkillCatalogV2.All.Count == 90 &&
            !links.raycastTarget && viewport.GetComponent<RectMask2D>() != null;
        int demo = 0, edges = 0, overlaps = 0, misaligned = 0;
        int visible = 0; bool allFits = true;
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
            bool valid = rt != null && node.gameObject.activeInHierarchy == entry.demoEligible && icon != null &&
                label != null && fill != null && !fill.raycastTarget &&
                (!entry.demoEligible || (rt.rect.width > 0 && rt.rect.height > 0));
            if (rt == null) { catalog = false; continue; }
            Vector2 local = entry.demoEligible ? rt.anchoredPosition : (Vector2)content.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
            float error = entry.demoEligible ? Vector2.Distance(local, ScratchRadialLinks.PositionOf(entry.id)) : 0f;
            if (entry.demoEligible && error > 2f) misaligned++;
            if (entry.demoEligible && node.gameObject.activeInHierarchy) visible++;
            var corners = new Vector3[4]; rt.GetWorldCorners(corners);
            Vector2 lo = local - rt.rect.size * .5f;
            Vector2 hi = local + rt.rect.size * .5f;
            Rect bounds = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            if (entry.demoEligible) foreach (var old in geometry)
                if (old.Key[0] == entry.id[0] && bounds.Overlaps(old.Value))
                { overlaps++; rows.Add("OVERLAP;WARN;" + old.Key + "|" + entry.id); }
            if (entry.demoEligible) geometry.Add(new KeyValuePair<string, Rect>(entry.id, bounds));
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
            bool referencesOk = true;
            if (entry.demoEligible)
            {
                var requiredIds = new HashSet<string>();
                // The exact authored title may contain a deliberate word break.
                bool titleMatches = label != null && (IsCompactDemoCard(entry)
                    ? label.text == ExpectedCompactTitle(entry) : label.text.Contains(entry.title));
                referencesOk = titleMatches;
                foreach (string raw in (entry.prerequisites ?? "").Split(';'))
                {
                    if (string.IsNullOrEmpty(raw)) continue;
                    string sourceId = raw.Split(':')[0];
                    requiredIds.Add(sourceId);
                    var source = ScratchSkillCatalogV2.Find(sourceId);
                    referencesOk &= source != null && (skills.GetPurchaseStatus(entry.id) != ScratchPurchaseStatus.PrerequisiteLocked || status.text.Contains(source.title));
                }
                if (requiredIds.Count > 0 && !IsCompactDemoCard(entry))
                {
                    string count = requiredIds.Count + (requiredIds.Count == 1 ? " requisito" : " requisiti");
                    referencesOk &= label != null && (skills.GetPurchaseStatus(entry.id) == ScratchPurchaseStatus.MaxLevel ? !label.text.Contains(count) : label.text.Contains(count));
                }
                foreach (var pair in nodes)
                {
                    bool expected = pair.Key == entry.id || requiredIds.Contains(pair.Key);
                    var ring = pair.Value.transform.Find("SelectionBorder");
                    var face = pair.Value.transform.Find("SelectionFace");
                    var candidate = ScratchSkillCatalogV2.Find(pair.Key);
                    if (candidate == null) { referencesOk = false; continue; }
                    // Hidden full-game controls deliberately have no V3 visual plates.
                    // Still reject a visible or highlighted hidden entry.
                    if (!candidate.demoEligible)
                    {
                        referencesOk &= !expected && !pair.Value.gameObject.activeInHierarchy &&
                            (ring == null || !ring.gameObject.activeSelf) &&
                            (face == null || !face.gameObject.activeSelf);
                        continue;
                    }
                    referencesOk &= ring != null && face != null && ring.gameObject.activeSelf == expected &&
                        face.gameObject.activeSelf == expected;
                    if (expected && face != null)
                    {
                        var actual = face.GetComponent<Image>();
                        var original = pair.Value.transform.Find("CardFace")?.GetComponent<Image>();
                        referencesOk &= actual != null && original != null &&
                            actual.color == original.color;
                    }
                }
                TreeCheck("DEPENDENCY_REFERENCE_" + entry.id, referencesOk, "title=" + titleMatches + "|required=" + string.Join(",", requiredIds) + "|exact required names, counts, outlines and preserved card faces");
            }
            bool fits = !entry.demoEligible || (referencesOk && TextFits(title) && TextFits(desc) && (string.IsNullOrWhiteSpace(status.text) || TextFits(status)) && TextFits(label));
            allFits &= fits;
            if (!fits) rows.Add("HOVER_" + entry.id + ";WARN;references=" + referencesOk + "|title=" + TextFits(title) + "|desc=" + TextFits(desc) + "|status=" + TextFits(status) + "|card=" + TextFits(label));
            TreeCheck("NODE_" + entry.id, valid && (!entry.demoEligible || error <= 2f),
                entry.demoEligible ? "position_error=" + Num(error) : "hidden full-game node; geometry not applicable");
            catalog &= valid && (entry.demoEligible || !skills.CanPurchase(entry.id));
            manifest.Add(string.Join(";", new[] { entry.id, Safe(entry.branch), Safe(entry.title),
                entry.demoEligible.ToString(), ScratchRadialProgression.ChapterOf(entry.id).ToString(),
                skills.GetLevel(entry.id).ToString(), entry.maxLevel.ToString(), skills.GetPrice(entry.id).ToString(),
                skills.GetPurchaseStatus(entry.id).ToString(), Safe(entry.prerequisites), Num(local.x), Num(local.y),
                Num(rt.rect.width), Num(rt.rect.height), entry.demoEligible ? Num(error) : "N/A", icon != null && icon.sprite != null ? icon.sprite.name : "",
                Safe(entry.description), fits.ToString() }));
            yield return null;
        }
        File.WriteAllLines(Path.Combine(directory, "skill_tree_nodes.csv"), manifest);
        rows.Add("GEOMETRY;INFO;nodes=" + nodes.Count + "|demo=" + demo + "|edges=" + edges +
            "|overlaps=" + overlaps + "|misaligned=" + misaligned);
        TreeStage("CATALOG_AND_WIRING", catalog && demo == 25 && visible == 25);
        ui.OpenOverview();
        nav.SetZoom(1f, Vector2.zero);
        yield return TreeShot("01_columns");
        bool layoutOk = Mathf.Abs(nav.Zoom - 1f) < .01f && overlaps == 0 && misaligned == 0 && allFits && overviewOk;
        var parent = viewport.transform.parent;
        for (int b = 0; b < 5; b++)
        {
            var header = content.Find("BranchHeader_" + b);
            var footer = content.Find("BranchFooter_" + b);
            var panel = content.Find("BranchPanel_" + b);
            bool present = header != null && footer != null && panel != null &&
                header.gameObject.activeInHierarchy && footer.gameObject.activeInHierarchy && panel.gameObject.activeInHierarchy;
            present &= string.IsNullOrWhiteSpace(footer?.GetComponent<TMP_Text>()?.text);
            TreeCheck("COLUMN_" + b, present, "authored header and panel; no repeated full-game count");
            var plate = content.Find("BranchHeaderPlate_" + b) as RectTransform;
            var body = panel as RectTransform;
            bool separated = plate != null && body != null && plate.anchoredPosition.y - plate.rect.height * .5f - (body.anchoredPosition.y + body.rect.height * .5f) >= 12f;
            TreeCheck("HEADER_SEPARATION_" + b, separated, "fixed header separated from branch body");
            string[] branchNames = { "Grattatura", "Biglietti", "Economia", "Fortuna", "Automazione" };
            var branchIcon = content.Find("BranchIcon_" + b)?.GetComponent<Image>();
            bool iconOk = branchIcon != null && branchIcon.gameObject.activeInHierarchy && !branchIcon.raycastTarget && branchIcon.preserveAspect && branchIcon.sprite != null &&
                AssetDatabase.GetAssetPath(branchIcon.sprite) == (b == 2 ? "Assets/Art/PhysicalPrint/Economy/03_Economia.png" : "Assets/Art/PhysicalPrint/Upgrades/BranchIcons/0" + (b + 1) + "_" + branchNames[b] + ".png");
            if (b == 2)
                iconOk &= branchIcon != null && Vector2.Distance(branchIcon.rectTransform.sizeDelta, Vector2.one * 76f) < .01f &&
                    Vector2.Distance(branchIcon.rectTransform.anchoredPosition, new Vector2(0f, 309f)) < .01f;
            bool headerOk = header != null && TextFits(header.GetComponent<TMP_Text>()) && header.GetComponent<TMP_Text>().text == (b == 0 ? "SCRATCH POWER" : b == 1 ? "TICKET MASTERY" : b == 2 ? "CASH FLOW" : b == 3 ? "LADY LUCK" : branchNames[b].ToUpperInvariant()) &&
                (b > 2 || header.GetComponent<TMP_Text>().textInfo.lineCount == 1) &&
                plate != null && Mathf.Abs(plate.rect.height - 128f) < .1f && body != null && Mathf.Abs(body.anchoredPosition.y - body.rect.height * .5f + 348f) < .1f;
            bool slotsOk = true;
            if (b < 4)
            {
                int total = 0, ownedCount = 0;
                foreach (var e in ScratchSkillCatalogV2.All)
                    if (e.demoEligible && e.id[0] == "GCEF"[b]) { total++; if (skills.GetLevel(e.id) > 0) ownedCount++; }
                for (int i = 0; i < total; i++)
                {
                    var pip = content.Find("BranchPip_" + b + "_" + i)?.GetComponent<Image>();
                    Color32 expected = i < ownedCount ? new Color32(234,194,92,255) : new Color32(77,110,94,255);
                    slotsOk &= pip != null && pip.gameObject.activeInHierarchy && !pip.raycastTarget && ((Color32)pip.color).Equals(expected);
                }
                slotsOk &= content.Find("BranchPip_" + b + "_" + total) == null &&
                    !content.Find("BranchProgress_" + b).gameObject.activeSelf && !content.Find("BranchProgressTrack_" + b).gameObject.activeSelf;
            }
            else slotsOk = content.Find("BranchPip_4_0") == null && content.Find("BranchFullGameCaption")?.GetComponent<TMP_Text>()?.text == "Gioco completo";
            TreeCheck("BRANCH_ICON_" + b, iconOk, "approved scene-authored sprite");
            TreeCheck("BRANCH_HEADER_" + b, headerOk, "enlarged fixed header, unchanged lower boundary");
            TreeCheck("BRANCH_SLOTS_" + b, slotsOk, "one slot per demo skill; full game caption for automation");
            layoutOk &= present && separated && iconOk && headerOk && slotsOk;
        }
        var automationCopy = content.Find("FullGameAutomation")?.GetComponent<TMP_Text>();
        bool automationClear = automationCopy != null && TextFits(automationCopy) &&
            automationCopy.text.Contains("GIOCO COMPLETO") &&
            automationCopy.text.Contains("Mantieni il controllo manuale") &&
            !automationCopy.text.Contains("La tua prossima evoluzione");
        TreeCheck("AUTOMATION_COPY", automationClear, "full-game scope and manual control, no filler copy");
        layoutOk &= automationClear;
        var detailPanel = title.transform.parent;
        var detailIcon = detailPanel.Find("SelectedSkillIcon")?.GetComponent<Image>();
        var detailNext = detailPanel.Find("SkillNextLevel")?.GetComponent<TMP_Text>();
        var detailCost = detailPanel.Find("SkillCost")?.GetComponent<TMP_Text>();
        ui.RevealSkill("G01");
        Canvas.ForceUpdateCanvases();
        bool detailOk = detailIcon != null && detailIcon.enabled && (string.IsNullOrEmpty(detailNext.text) || TextFits(detailNext)) && detailCost != null && (string.IsNullOrEmpty(detailCost.text) || TextFits(detailCost));
        TreeCheck("DETAIL_FIELDS", detailOk, "selected icon, next level, cost");
        layoutOk &= detailOk;
        bool detailPlates = !detailPanel.Find("DetailTitlePlate").gameObject.activeSelf && detailPanel.Find("DetailNextEffectPlate").gameObject.activeSelf && detailPanel.Find("DetailStatusPlate").gameObject.activeSelf && detailPanel.Find("DetailBranchAccent").gameObject.activeSelf && !detailPanel.Find("DetailDivider_-103").gameObject.activeSelf && !detailPanel.Find("DetailDivider_-224").gameObject.activeSelf && detailPanel.Find("SkillOpenLock") != null && detailPanel.Find("SkillLevelPip0") != null;
        TreeCheck("DETAIL_SECTIONS", detailPlates, "authored visual hierarchy");
        layoutOk &= detailPlates;
        var detailSideImage = detailPanel.Find("SkillDetailsSidePanel")?.GetComponent<Image>();
        var detailStatusImage = detailPanel.Find("DetailStatusPlate")?.GetComponent<Image>();
        var detailEffectImage = detailPanel.Find("DetailNextEffectPlate")?.GetComponent<Image>();
        var detailOverviewImage = detailPanel.Find("DetailOverviewPlate")?.GetComponent<Image>();
        var branchSurface = content.Find("BranchPanel_0")?.GetComponent<Image>();
        bool rewardMaterial = detailSideImage != null && detailSideImage.sprite != null &&
            AssetDatabase.GetAssetPath(detailSideImage.sprite) == "Assets/Art/UI/S02_Classic/Panels/SkillDetailsNeutralFrame.png" &&
            detailSideImage.type == Image.Type.Sliced && detailSideImage.color == Color.white &&
            Mathf.Abs(detailSideImage.pixelsPerUnitMultiplier - 1f) < .01f;
        TreeCheck("DETAIL_NEUTRAL_FRAME", rewardMaterial, "neutral petrol reward-frame variant, untinted and nine-sliced");
        bool innerMaterial = detailStatusImage != null && detailEffectImage != null && detailOverviewImage != null &&
            branchSurface != null && branchSurface.sprite != null && detailStatusImage.sprite == branchSurface.sprite &&
            detailEffectImage.sprite == branchSurface.sprite && detailOverviewImage.sprite == branchSurface.sprite &&
            detailStatusImage.type == Image.Type.Sliced && detailEffectImage.type == Image.Type.Sliced &&
            detailOverviewImage.type == Image.Type.Sliced &&
            ((Color32)detailStatusImage.color).Equals(new Color32(36,63,52,255)) &&
            ((Color32)detailEffectImage.color).Equals(new Color32(41,74,61,255)) &&
            ((Color32)detailOverviewImage.color).Equals(new Color32(41,74,61,255));
        TreeCheck("DETAIL_INNER_PETROL_PALETTE", innerMaterial, "shared branch material, muted status and brighter benefit");
        layoutOk &= rewardMaterial && innerMaterial;
        bool roundedCards = true;
        foreach (var pair in nodes)
        {
            var entry = ScratchSkillCatalogV2.Find(pair.Key);
            if (entry == null || !entry.demoEligible) continue;
            foreach (string layer in new[] { "StateBorder", "CardFace", "SelectionBorder", "SelectionFace" })
            {
                var image = pair.Value.transform.Find(layer)?.GetComponent<Image>();
                roundedCards &= image != null && image.sprite != null && image.type == Image.Type.Sliced && image.sprite.border.sqrMagnitude > 0f;
            }
        }
        TreeCheck("AUTHORED_ROUNDED_CARDS", roundedCards, "all 25 visible cards, four authored nine-sliced layers");
        layoutOk &= roundedCards;
        var shopHeader = title.transform.parent.parent as RectTransform;
        var referenceHeader = shopHeader != null ? shopHeader.parent.Find("VintageHeader") as RectTransform : null;
        bool sharedHeader = referenceHeader != null;
        var headerDiagnostics = new List<string>();
        if (sharedHeader)
        {
            var pairs = new[] { "SkillShopLogo|Logo", "SkillShopCoin|WalletCoin", "SkillChapter|Chapter", "ShopWallet|VintageWalletValue", "ShopWalletLabel|VintageWalletLabel", "SkillShopHeaderStrip|TopBar" };
            foreach (string pairName in pairs)
            {
                var names = pairName.Split('|');
                var actual = shopHeader.Find(names[0]) as RectTransform;
                var reference = referenceHeader.Find(names[1]) as RectTransform;
                if (actual == null || reference == null)
                {
                    sharedHeader = false;
                    headerDiagnostics.Add(names[0] + ":missing");
                    continue;
                }
                var actualImage = actual.GetComponent<Image>();
                var referenceImage = reference.GetComponent<Image>();
                bool art = actualImage == null && referenceImage == null ||
                    actualImage != null && referenceImage != null && actualImage.sprite == referenceImage.sprite;
                var actualText = actual.GetComponent<TMP_Text>();
                var referenceText = reference.GetComponent<TMP_Text>();
                bool type = actualText == null && referenceText == null ||
                    actualText != null && referenceText != null &&
                    actualText.font == referenceText.font &&
                    Mathf.Abs(actualText.fontSizeMax - referenceText.fontSizeMax) < .01f &&
                    actualText.fontStyle == referenceText.fontStyle &&
                    actualText.alignment == referenceText.alignment &&
                    TextFits(actualText);
                // Compare authored top-left offsets in each header's own rectangle.
                // Unlike world-space corners this is independent of curtain animation or inactive HUD transforms.
                Vector2 aTop = HeaderTopLeft(actual, shopHeader);
                Vector2 rTop = HeaderTopLeft(reference, referenceHeader);
                bool headerGeometry = Vector2.Distance(aTop, rTop) < 1.5f &&
                    Mathf.Abs(actual.rect.height - reference.rect.height) < 1.5f &&
                    (names[0] == "SkillChapter" || Mathf.Abs(actual.rect.width - reference.rect.width) < 1.5f);
                sharedHeader &= art && type && headerGeometry;
                headerDiagnostics.Add(names[0] + ":art=" + art + "|type=" + type + "|geometry=" + headerGeometry +
                    "|actual=" + aTop + "|reference=" + rTop);
            }
            var legacyWallet = shopHeader.parent.Find("WalletPanel");
            bool noDuplicate = legacyWallet != null;
            if (legacyWallet != null)
                foreach (var legacyText in legacyWallet.GetComponentsInChildren<TMP_Text>(true))
                    noDuplicate &= !legacyText.isActiveAndEnabled;
            sharedHeader &= noDuplicate;
            headerDiagnostics.Add("legacyWalletHidden=" + noDuplicate);
        }
        TreeCheck("SHARED_GAME_HEADER", sharedHeader, string.Join(" / ", headerDiagnostics));
        layoutOk &= sharedHeader;
        layoutOk &= parent.Find("SkillDetailsSidePanel") != null;
        var scrolls = content.GetComponentsInChildren<ScrollRect>(true);
        layoutOk &= scrolls.Length == 4;
        foreach (var scroll in scrolls)
        {
            layoutOk &= scroll.vertical && !scroll.horizontal && scroll.viewport != null &&
                scroll.viewport.GetComponent<RectMask2D>() != null && scroll.content != null;
            var track = scroll.transform.Find("ScrollTrack");
            var thumb = scroll.transform.Find("ScrollThumb");
            bool noFakeBar = (track == null || !track.gameObject.activeInHierarchy) &&
                (thumb == null || !thumb.gameObject.activeInHierarchy);
            TreeCheck("NO_FAKE_SCROLLBAR_" + scroll.name, noFakeBar, "no noninteractive track or thumb visible");
            layoutOk &= noFakeBar;
            int branchNumber = int.Parse(scroll.name.Substring(scroll.name.LastIndexOf('_') + 1));
            var bodyRect = content.Find("BranchPanel_" + branchNumber) as RectTransform;
            bool viewportPreserved = Mathf.Abs(scroll.viewport.rect.height - 534f) < 1f && Mathf.Abs(scroll.viewport.rect.width - 247f) < 1f && bodyRect != null &&
                Mathf.Abs(scroll.viewport.anchoredPosition.y - scroll.viewport.rect.height * .5f - (bodyRect.anchoredPosition.y - bodyRect.rect.height * .5f) - 12f) < 1f;
            bool fadesAuthored = scroll.transform.Find("EdgeFadeTop0")?.GetComponent<Image>()?.raycastTarget == false && scroll.transform.Find("EdgeFadeBottom0")?.GetComponent<Image>()?.raycastTarget == false;
            TreeCheck("BRANCH_VIEWPORT_" + scroll.name, viewportPreserved && fadesAuthored, "original viewport and passive authored fades");
            layoutOk &= viewportPreserved && fadesAuthored;
        }
        foreach (var item in geometry)
        {
            var rt = nodes[item.Key].GetComponent<RectTransform>();
            var scroll = rt.GetComponentInParent<ScrollRect>();
            ui.RevealSkill(item.Key);
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            bool inside = scroll != null;
            if (inside)
            {
                Rect view = scroll.viewport.rect;
                view.xMin -= 1; view.xMax += 1; view.yMin -= 1; view.yMax += 1;
                foreach (var corner in corners)
                    inside &= view.Contains((Vector2)scroll.viewport.InverseTransformPoint(corner));
            }
            TreeCheck("SCROLL_REVEAL_" + item.Key, inside, "node fully inside its branch viewport");
            layoutOk &= inside && rt.rect.height >= 100 && rt.rect.width >= 210;
        }
        ui.OpenOverview();
        Canvas.ForceUpdateCanvases();
        var first = content.Find("BranchScroll_0")?.GetComponent<ScrollRect>();
        var second = content.Find("BranchScroll_1")?.GetComponent<ScrollRect>();
        bool independent = first != null && second != null;
        if (independent)
        {
            float before = second.verticalNormalizedPosition;
            first.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0,-3) });
            Canvas.ForceUpdateCanvases();
            independent &= first.verticalNormalizedPosition < .99f &&
                Mathf.Abs(second.verticalNormalizedPosition - before) < .01f;
        }
        TreeCheck("INDEPENDENT_WHEEL", independent, "wheel on first branch leaves second unchanged");
        layoutOk &= independent;
        yield return TreeShot("02_scroll_independent");
        ui.RevealSkill("G08");
        yield return TreeShot("02_bottom_G08");
        ui.OpenOverview();
        ui.RevealSkill("C11");
        yield return TreeShot("02_branch_C11");
        TreeStage("COLUMNS_AND_GEOMETRY", layoutOk);

        int oldCoins = wallet.Coins;
        if (oldCoins > 0) wallet.TrySpendCoins(oldCoins);
        ui.Refresh();
        bool statesOk = skills.PurchasableCount == 0 && !jump.interactable;
        bool zeroCounterOk = banner.text == "0 POTENZIAMENTI ACQUISTABILI" && TextFits(banner);
        TreeCheck("PURCHASABLE_COUNTER_ZERO", zeroCounterOk, banner.text);
        statesOk &= zeroCounterOk;
        var purchase = Ref<Button>(so, "purchaseButton");
        var covered = new HashSet<ScratchPurchaseStatus>();
        string poorId = null;
        foreach (var e in ScratchSkillCatalogV2.All)
        {
            if (!e.demoEligible) continue;
            var state = skills.GetPurchaseStatus(e.id);
            covered.Add(state);
            bool ok = nodes.TryGetValue(e.id, out var card) && AuditCardStatus(ui, card, e, title, status, purchase);
            TreeCheck("ZERO_BALANCE_STATE_" + e.id, ok, state.ToString());
            statesOk &= ok;
            if (poorId == null && state == ScratchPurchaseStatus.InsufficientCoins) poorId = e.id;
        }
        if (poorId != null) ui.RevealSkill(poorId);
        yield return TreeShot("03_zero_coins");
        wallet.CreditForAutoplayTest(100000);
        ui.Refresh();
        statesOk &= skills.PurchasableCount > 0 && jump.interactable;
        int fundedCount = skills.PurchasableCount;
        bool fundedCounterOk = banner.text == (fundedCount == 1 ? "1 POTENZIAMENTO ACQUISTABILE" : fundedCount + " POTENZIAMENTI ACQUISTABILI") && TextFits(banner);
        TreeCheck("PURCHASABLE_COUNTER_FUNDED", fundedCounterOk, banner.text);
        statesOk &= fundedCounterOk;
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
            var border = node.transform.Find("StateBorder")?.GetComponent<Image>();
            bool bright = border != null && ((Color32)border.color).Equals(new Color32(234,194,92,255));
            statesOk &= bright == buy && (e.demoEligible || !buy) && (!e.demoEligible || border != null);
            if (e.demoEligible)
            {
                covered.Add(st);
                bool ok = AuditCardStatus(ui, node, e, title, status, purchase);
                TreeCheck("FUNDED_STATE_" + e.id, ok, st.ToString());
                statesOk &= ok;
            }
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
        TreeCheck("NO_RUNTIME_OUTLINES", currentOutlines == initialOutlines, "before=" + initialOutlines + "|after=" + currentOutlines);
        statesOk &= currentOutlines == initialOutlines;
        bool coverage = covered.Contains(ScratchPurchaseStatus.Available) &&
            covered.Contains(ScratchPurchaseStatus.InsufficientCoins) &&
            covered.Contains(ScratchPurchaseStatus.MaxLevel) &&
            (covered.Contains(ScratchPurchaseStatus.MilestoneLocked) ||
             covered.Contains(ScratchPurchaseStatus.PrerequisiteLocked));
        TreeCheck("FOUR_STATE_COVERAGE", coverage, "available, insufficient coins, locked, completed");
        TreeStage("PURCHASE_STATES", statesOk && coverage);

        bool clickOk = target != null && nodes.ContainsKey(target);
        var buyLabel = Ref<TMP_Text>(so, "purchaseLabel");
        if (clickOk)
        {
            var node = nodes[target];
            ui.RevealSkill(target);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            int level = skills.GetLevel(target), coins = wallet.Coins, price = skills.GetPrice(target);
            node.OnPointerClick(pointer);
            yield return TreeShot("06_selected");
            bool purchaseTextOk = AuditPurchaseContent(purchase, buyLabel, price);
            TreeCheck("PURCHASE_LABEL", purchaseTextOk, "ACQUISTA, original wallet coin and exact dynamic price centered as one group");
            clickOk &= purchaseTextOk;
            clickOk &= skills.GetLevel(target) == level && wallet.Coins == coins;
            var selection = node.transform.Find("SelectionBorder");
            bool selected = selection != null && selection.gameObject.activeInHierarchy;
            TreeCheck("SELECTION_BORDER", selected, target);
            clickOk &= selected;
            clickOk &= ui.QaClickSelectedPurchase();
            clickOk &= skills.GetLevel(target) == level + 1 && wallet.Coins == coins - price;
            var acquired = ScratchSkillCatalogV2.Find(target);
            bool ownedOk = AuditCardStatus(ui, node, acquired, title, status, purchase);
            TreeCheck("OWNED_STATE_AFTER_PURCHASE", ownedOk, "owned level and next purchase state agree");
            clickOk &= ownedOk;
            yield return TreeShot("07_purchased");
            if (skills.GetLevel(target) < acquired.maxLevel)
            {
                int remaining = wallet.Coins;
                if (remaining > 0) wallet.TrySpendCoins(remaining);
                ui.Refresh();
                bool partialOk = skills.GetPurchaseStatus(target) == ScratchPurchaseStatus.InsufficientCoins &&
                    AuditCardStatus(ui, node, acquired, title, status, purchase);
                TreeCheck("OWNED_INSUFFICIENT_COINS", partialOk, "owned level visible while next purchase is too expensive");
                clickOk &= partialOk;
                yield return TreeShot("07_owned_low_balance");
                if (remaining > 0) wallet.CreditForAutoplayTest(remaining);
                ui.Refresh();
            }
            if (byStatus.TryGetValue(ScratchPurchaseStatus.FullGameOnly, out string blocked) &&
                nodes.TryGetValue(blocked, out var blockedNode))
            {
                int balance = wallet.Coins, before = skills.GetLevel(blocked);
                ui.RevealSkill(blocked);
                clickOk &= !ui.QaClickSelectedPurchase();
                clickOk &= balance == wallet.Coins && before == skills.GetLevel(blocked);
            }
        }
        TreeStage("CLICK_PURCHASE", clickOk);
        // Reset independent scrolling and flush layout before measuring the fixed column stack.
        nav.ResetColumns();
        Canvas.ForceUpdateCanvases();
        yield return null;
        var back = Ref<Button>(new SerializedObject(flow), "continueButton");
        bool backClickable = back != null && back.gameObject.activeInHierarchy && back.interactable;
        bool backReady = backClickable &&
            purchase != null && Mathf.Abs(((RectTransform)back.transform).rect.width - ((RectTransform)purchase.transform).rect.width) < 1f &&
            Mathf.Abs(((RectTransform)back.transform).rect.height - ((RectTransform)purchase.transform).rect.height) < 1f &&
            Mathf.Abs(((RectTransform)back.transform).anchoredPosition.x - 675f) < 1f &&
            Mathf.Abs(((RectTransform)back.transform).anchoredPosition.y + 398f) < 1f &&
            Mathf.Abs(((RectTransform)back.transform).rect.width - 390f) < 1f &&
            Mathf.Abs(((RectTransform)back.transform).rect.height - 48f) < 1f &&
            TextFits(back.GetComponentInChildren<TMP_Text>(true));
        var stackSide = purchase != null ? purchase.transform.parent.Find("SkillDetailsSidePanel") as RectTransform : null;
        var stackHeader = content.Find("BranchHeaderPlate_4") as RectTransform;
        var stackBody = content.Find("BranchPanel_4") as RectTransform;
        var stackBack = back != null ? back.transform as RectTransform : null;
        bool stackSymmetric = stackSide != null && stackHeader != null && stackBody != null && stackBack != null;
        string stackDiagnostic = "missing references: side=" + (stackSide != null) + " header=" + (stackHeader != null) + " body=" + (stackBody != null) + " back=" + (stackBack != null);
        if (stackSymmetric)
        {
            // Compare in the same authored canvas space, including different parents.
            var stackSpace = stackBack.parent;
            float topSide = stackSpace.InverseTransformPoint(stackSide.TransformPoint(new Vector3(0, stackSide.rect.yMax, 0))).y;
            float topHeader = stackSpace.InverseTransformPoint(stackHeader.TransformPoint(new Vector3(0, stackHeader.rect.yMax, 0))).y;
            float bottomBack = stackSpace.InverseTransformPoint(stackBack.TransformPoint(new Vector3(0, stackBack.rect.yMin, 0))).y;
            float bottomBody = stackSpace.InverseTransformPoint(stackBody.TransformPoint(new Vector3(0, stackBody.rect.yMin, 0))).y;
            float centerSide = stackSpace.InverseTransformPoint(stackSide.TransformPoint(stackSide.rect.center)).x;
            float centerBack = stackSpace.InverseTransformPoint(stackBack.TransformPoint(stackBack.rect.center)).x;
            stackDiagnostic = "topDelta=" + Num(topSide - topHeader) + "|bottomDelta=" + Num(bottomBack - bottomBody) + "|centerDelta=" + Num(centerSide - centerBack) + "|inset=" + Num((stackSide.rect.width - stackBack.rect.width) * .5f);
            stackSymmetric = Mathf.Abs(topSide - topHeader) < .5f && Mathf.Abs(bottomBack - bottomBody) < .5f &&
                Mathf.Abs(centerSide - centerBack) < .5f && Mathf.Abs((stackSide.rect.width - stackBack.rect.width) * .5f - 40f) < .5f;
        }
        TreeCheck("SIDE_STACK_SYMMETRY", stackSymmetric, "shared center, equal 40 px lateral insets, top and bottom aligned to columns|" + stackDiagnostic);
        TreeCheck("SIDE_RETURN_BUTTON", backReady && stackSymmetric, "authored button below details, interactable");
        var shopRoot = back != null ? back.transform.parent : null;
        var backdrop = shopRoot != null ? shopRoot.GetComponent<Image>() : null;
        var headerArt = shopRoot != null ? shopRoot.Find("SkillShopHeaderStrip")?.GetComponent<Image>() : null;
        var legend = shopRoot != null ? shopRoot.Find("SkillShopLegend")?.GetComponent<TMP_Text>() : null;
        bool authoredTheme = backdrop != null && backdrop.sprite != null && headerArt != null && headerArt.sprite != null && legend != null && TextFits(legend) && legend.text.Contains("Altre abilità ti aspettano nel gioco completo.") && !legend.text.Contains("ACQUISTABILE");
        TreeCheck("AUTHORED_SHOP_THEME", authoredTheme, "game background, header art and single full-game message");
        // A geometry failure must not suppress the real click or mask the reward path.
        if (backClickable)
            ExecuteEvents.Execute(back.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        yield return Hold(2f);
        bool returned = backClickable && flow.CanShowTicketChoices && !flow.ShopOpen;
        TreeCheck("RETURN_TO_SELECTION", returned, "shop closed");
        yield return TreeShot("08_return");
        if (returned) yield return TestRewardShopEntry();
        else { rewardShopPassed = false; TreeCheck("REWARD_SHOP_ENTRY", false, "blocked by failed return to selection"); }
        TreeStage("CLOSE_AND_RETURN", backReady && stackSymmetric && returned && flow.CanShowTicketChoices && !flow.ShopOpen && rewardShopPassed && authoredTheme);
        yield return TestAllScratchPurchases(ui, nodes, title, status, purchase);
        File.WriteAllLines(Path.Combine(directory, "skill_tree_plan.txt"), new[] {
            "SCRATCHAHOLIC - FIVE COLUMN QA",
            "25 visible demo cards; 65 full-game entries retained but hidden.",
            "Geometry: overlaps=" + overlaps + "; alignment errors=" + misaligned,
            "Coverage: direct and reward-popup shop entry, isolated profile, synthetic balance, single-click purchase, return.",
            "G01-G08: exact distinct sprites, importer, detail sprite, purchase sweep and live combined effects.",
            "Ticket Mastery C01-C06/C11: exact distinct sprites, importer, detail sprite, compact state/level layout, eight purchase levels and milestone/low-balance/max-level rejection.",
            "Cash Flow E01-E06: exact distinct sprites, import, compact state/level layout, 16 purchase levels and milestone/low-balance/max-level rejection.",
            "Lady Luck F01-F04: exact distinct sprites, import, compact state/level layout, four purchase levels and milestone/low-balance/max-level rejection.",
            "Synthetic ticket milestones are not an end-to-end progression test; visual fidelity requires comparing screenshots with the approved mockup."
        });
        Finish(passed != ExpectedCases ? "Uno o piu stadi non conformi" : !scratchArtOk ? "Sprite Grattatura non conformi: vedi controlli dedicati" : !scratchPurchaseSweepPassed ? "Acquisti Grattatura non conformi: vedi SWEEP" : !ticketArtOk ? "Sprite Ticket Mastery non conformi: vedi controlli dedicati" : !ticketPurchaseSweepPassed ? "Acquisti Ticket Mastery non conformi: vedi SWEEP" : !cashArtOk ? "Sprite Cash Flow non conformi" : !cashPurchaseSweepPassed ? "Acquisti Cash Flow non conformi: vedi SWEEP" : !luckArtOk ? "Sprite Lady Luck non conformi" : !luckPurchaseSweepPassed ? "Acquisti Lady Luck non conformi: vedi SWEEP" : "");
    }
}
#endif
