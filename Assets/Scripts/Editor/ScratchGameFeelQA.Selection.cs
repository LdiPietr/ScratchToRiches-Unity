#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static partial class ScratchGameFeelQA
{
    private static IEnumerator Hold(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        do { yield return new WaitForEndOfFrame(); frameCount++; }
        while (running && Time.realtimeSinceStartup < until);
    }

    private static IEnumerator RunSelection()
    {
        var chooser = game.GetComponent<ScratchTicketChoiceUI>();
        if (chooser == null) { Finish("Chooser mancante"); yield break; }
        var so = new SerializedObject(chooser);
        var buttons = so.FindProperty("ticketButtons");
        var panel = so.FindProperty("choicePanel").objectReferenceValue as GameObject;
        var levels = typeof(ScratchSkillTree).GetField("stableLevels",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.GetValue(skills) as Dictionary<string,int>;
        if (panel == null || buttons == null || buttons.arraySize != 4 || levels == null)
        { Finish("Riferimenti selezione mancanti"); yield break; }
        var cards = new Button[4];
        for (int i = 0; i < 4; i++) cards[i] = buttons.GetArrayElementAtIndex(i).objectReferenceValue as Button;
        if (Array.Exists(cards, b => b == null)) { Finish("Card mancante"); yield break; }
        var previews = so.FindProperty("previewRoots");
        if (previews == null || previews.arraySize != 4)
        { Finish("Anteprime non cablate"); yield break; }
        var previewRoots = new RectTransform[4];
        for (int i = 0; i < 4; i++)
        {
            previewRoots[i] = previews.GetArrayElementAtIndex(i).objectReferenceValue as RectTransform;
            if (previewRoots[i] == null || !previewRoots[i].IsChildOf(cards[i].transform))
            { Finish("Anteprima mancante o fuori card"); yield break; }
        }
        var walletParts = so.FindProperty("walletParts");
        var upgrade = so.FindProperty("selectionUpgradeGroup").objectReferenceValue as RectTransform;
        if (walletParts == null || walletParts.arraySize != 3 || upgrade == null)
        { Finish("Header non cablato"); yield break; }
        var parts = new RectTransform[3];
        var home = new Vector2[3];
        var sizes = new Vector2[3];
        for (int i = 0; i < 3; i++)
        {
            parts[i] = walletParts.GetArrayElementAtIndex(i).objectReferenceValue as RectTransform;
            if (parts[i] == null) { Finish("Saldo non cablato"); yield break; }
            home[i] = parts[i].anchoredPosition;
            sizes[i] = parts[i].sizeDelta;
        }
        int count = panel.GetComponentsInChildren<Transform>(true).Length;
        string[] names = {"INITIAL","FORTUNATO","DORATO","LOW_BALANCE","EXACT_BALANCE","PURCHASE"};
        int[] balances = {0,500,500,9,10,10};
        for (int state = 0; state < names.Length; state++)
        {
            if (!running) yield break;
            levels["C03"] = state >= 1 ? 1 : 0;
            levels["C05"] = state >= 2 ? 1 : 0;
            levels["C07"] = 0;
            int delta = balances[state] - wallet.Coins;
            if (delta > 0) wallet.CreditForAutoplayTest(delta);
            if (delta < 0) wallet.TrySpendCoins(-delta);
            chooser.Refresh();
            yield return Hold(1.5f);
            bool ok = flow.CanShowTicketChoices && chooser.ChoicePanelVisible &&
                wallet.Coins == balances[state] && panel.GetComponentsInChildren<Transform>(true).Length == count;
            for (int i = 0; i < 4; i++)
            {
                var kind = (ScratchGameManager.TicketKind)i;
                bool allowed = game.IsTicketUnlocked(kind) && wallet.Coins >= ScratchGameManager.TicketPrice(kind);
                var label = cards[i].transform.Find("SelectHint")?.GetComponent<TMP_Text>();
                var lockObject = cards[i].transform.Find("ChoiceLock");
                ok &= cards[i].gameObject.activeInHierarchy && cards[i].interactable == allowed &&
                    label != null && lockObject != null &&
                    lockObject.gameObject.activeInHierarchy == !game.IsTicketUnlocked(kind);
                if (label != null)
                {
                    label.ForceMeshUpdate();
                    ok &= !label.isTextOverflowing;
                    ok &= allowed ? label.text == "SCEGLI" : !string.IsNullOrEmpty(label.text);
                }
                bool unlocked = game.IsTicketUnlocked(kind);
                var unlock = ScratchSkillCatalogV2.Find(new[] { "", "C03", "C05", "C07" }[i]);
                bool fullGameOnly = ScratchSkillTree.DemoEdition && unlock != null && !unlock.demoEligible;
                float expected = !unlocked ? (fullGameOnly ? .20f : .55f) : allowed ? 1f : .8f;
                var images = previewRoots[i].GetComponentsInChildren<Image>(true);
                bool previewOk = images.Length > 1;
                foreach (var image in images)
                {
                    Color color = image.color;
                    previewOk &= Mathf.Abs(color.r - expected) < .01f && Mathf.Abs(color.g - expected) < .01f &&
                        Mathf.Abs(color.b - expected) < .01f && Mathf.Abs(color.a - 1f) < .01f;
                }
                var cardImage = cards[i].GetComponent<Image>();
                previewOk &= cardImage != null && cardImage.color.r > .95f && cardImage.color.a > .95f;
                rows.Add(names[state]+"_PREVIEW"+i+";"+(previewOk?"PASS":"FAIL")+";brightness="+expected+"|images="+images.Length);
                ok &= previewOk;
                var rect = cards[i].transform as RectTransform;
                if (rect == null) { ok = false; continue; }
                rows.Add(names[state]+"_CARD"+i+";INFO;enabled="+cards[i].interactable+
                    "|x="+rect.anchoredPosition.x+"|y="+rect.anchoredPosition.y+
                    "|width="+rect.rect.width+"|height="+rect.rect.height);
            }
            if (state == 0 || state == 3)
            {
                int before = wallet.Coins, number = game.TicketNumber;
                cards[1].onClick.Invoke();
                ok &= wallet.Coins == before && game.TicketNumber == number && !game.TicketActive;
            }
            if (state == 5 && ok)
            {
                int number = game.TicketNumber;
                var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
                ExecuteEvents.Execute(cards[1].gameObject,pointer,ExecuteEvents.pointerClickHandler);
                ExecuteEvents.Execute(cards[1].gameObject,pointer,ExecuteEvents.pointerClickHandler);
                yield return Hold(1.5f);
                ok &= game.TicketActive && flow.CanScratch && game.TicketNumber == number+1 &&
                    game.CurrentTicketKind == ScratchGameManager.TicketKind.Fortunato &&
                    wallet.Coins == 0 && !chooser.ChoicePanelVisible;
            }
            bool headerOk = !upgrade.gameObject.activeInHierarchy && !upgrade.gameObject.activeSelf;
            for (int i = 0; i < 3; i++)
                headerOk &= Vector2.Distance(parts[i].anchoredPosition, home[i]) < .01f &&
                    Vector2.Distance(parts[i].sizeDelta, sizes[i]) < .01f;
            rows.Add(names[state]+"_HEADER;"+(headerOk?"PASS":"FAIL")+";wallet fixed|redundant header upgrade hidden");
            ok &= headerOk;
            rows.Add(names[state]+";"+(ok?"PASS":"FAIL")+";wallet="+wallet.Coins+"|children="+count);
            ScreenCapture.CaptureScreenshot(Path.Combine(directory,"selection_"+state.ToString("D2")+".png"));
            yield return Hold(.4f);
            Save();
            if (!ok) { Finish(names[state]+" non conforme"); yield break; }
            passed++;
        }
        Finish("");
    }
}
#endif
