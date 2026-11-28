#if UNITY_EDITOR
using System;
using System.Collections;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static partial class ScratchGameFeelQA
{
    private static IEnumerator RunAbilityHud()
    {
        var so = new SerializedObject(hud);
        Image[] icons = Images(so.FindProperty("abilityIcons"));
        var statuses = so.FindProperty("abilityStatuses");
        var counters = so.FindProperty("abilityCounters");
        var title = so.FindProperty("abilityTitle").objectReferenceValue as TMP_Text;
        if (icons.Length != 4 || statuses == null || statuses.arraySize != 4 || title == null)
        { Finish("HUD abilita non cablato"); yield break; }
        var labels = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
            labels[i] = statuses.GetArrayElementAtIndex(i).objectReferenceValue as TMP_Text;
        if (Array.Exists(icons, x => x == null) || Array.Exists(labels, x => x == null))
        { Finish("Slot HUD mancanti"); yield break; }
        var left = (so.FindProperty("gameplayLeft").objectReferenceValue as GameObject).GetComponent<RectTransform>();
        var right = (so.FindProperty("gameplayRight").objectReferenceValue as GameObject).GetComponent<RectTransform>();
        var ticket = so.FindProperty("ticket").objectReferenceValue as RectTransform;
        int childCount = left.GetComponentsInChildren<Transform>(true).Length;
        skills.ConfigureGameFeelQA(0,false,false,0,0,false,false);
        var symbolSO = new SerializedObject(symbols);
        symbolSO.FindProperty("editorTestPattern").intValue = (int)ScratchSymbolManager.TestPattern.Pair;
        symbolSO.ApplyModifiedPropertiesWithoutUndo();
        if (!game.ChooseNextTicket(ScratchGameManager.TicketKind.Fortunato))
        { Finish("Acquisto QA fallito"); yield break; }
        yield return Observe(1.2f);
        if (!flow.CanScratch) { Finish("Biglietto non pronto"); yield break; }
        // Modify only the isolated profile; no purchases, scene construction or real saves.
        var skillSO = new SerializedObject(skills);
        var levelsField = typeof(ScratchSkillTree).GetField("stableLevels", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var levels = levelsField?.GetValue(skills) as System.Collections.Generic.Dictionary<string,int>;
        var fanSO = new SerializedObject(cells);
        var fanField = typeof(ScratchCellManager).GetField("fanModeEnabled", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var chargeField = typeof(ScratchSkillTree).GetField("titanCharges", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (levels == null || fanField == null || chargeField == null)
        { Finish("Campi QA non trovati"); yield break; }
        string[][] expected = {
            new string[0], new[]{"Ventaglio ON"}, new[]{"Ventaglio OFF"},
            new[]{"Ventaglio ON","Falco 1/1"}, new[]{"Ventaglio ON","Falco 0/1"},
            new[]{"Ventaglio ON","Falco 0/1","Titan 1/3"},
            new[]{"Ventaglio ON","Falco 0/1","Titan 0/3"} };
        string[] names = {"BASE","FAN_ON","FAN_OFF","HAWK_READY","HAWK_USED","ALL","TITAN_EMPTY"};
        Vector2 ticketPosition = ticket.anchoredPosition;
        Vector2 ticketSize = ticket.sizeDelta;
        for (int state = 0; state < names.Length; state++)
        {
            if (!running) yield break;
            if (state == 1) levels["G04"] = 1;
            if (state == 2) fanField.SetValue(cells, false);
            if (state == 3) { fanField.SetValue(cells, true); levels["C06"] = 1; }
            if (state == 4 && !game.TryInspectCell(cells.ActiveCells[0]))
            { Finish("Occhio di falco non utilizzabile"); yield break; }
            if (state == 5) { levels["G08"] = 1; chargeField.SetValue(skills, 1); }
            if (state == 6 && !skills.TryConsumeManualTitanCharge())
            { Finish("Consumo Titan non riuscito"); yield break; }
            yield return Observe(2f);
            bool ok = title.gameObject.activeInHierarchy == (expected[state].Length > 0) &&
                left.GetComponentsInChildren<Transform>(true).Length == childCount &&
                Vector2.Distance(ticket.anchoredPosition,ticketPosition) < .5f &&
                Vector2.Distance(ticket.sizeDelta,ticketSize) < .5f &&
                Mathf.Abs(left.rect.width-right.rect.width) < 1f;
            for (int i = 0; i < 4; i++)
            {
                bool visible = i < expected[state].Length;
                ok &= icons[i].gameObject.activeInHierarchy == visible && labels[i].gameObject.activeInHierarchy == visible;
                if (visible)
                {
                    bool dim = expected[state][i].Contains("0/") || expected[state][i].Contains("OFF");
                    ok &= (labels[i].text + " " + (counters.GetArrayElementAtIndex(i).objectReferenceValue as TMP_Text).text) == expected[state][i] && icons[i].sprite != null && Mathf.Abs(icons[i].rectTransform.rect.width - 76f) < .1f &&
                        (dim ? icons[i].color.a < .6f : icons[i].color.a > .9f);
                }
            }
            rows.Add(names[state]+";"+(ok?"PASS":"FAIL")+";slots="+expected[state].Length+
                "|left_width="+left.rect.width+"|right_width="+right.rect.width+"|authored_children="+childCount);
            if (!ok) { Finish(names[state]+": HUD o geometria"); yield break; }
            passed++;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory,"ability_"+state.ToString("D2")+".png"));
            yield return Observe(.4f);
            Save();
        }
        Finish("");
    }
}
#endif
