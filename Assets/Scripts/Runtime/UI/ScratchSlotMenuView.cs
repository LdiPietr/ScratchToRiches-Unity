
using System;
using System.Collections;
using System.Globalization;
using Scratchaholic.Saves;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ScratchSlotMenuView : MonoBehaviour
{
    [SerializeField] private GameObject slotPanel, deletePanel, saveWarning;
    [SerializeField] private TMP_Text title, subheading, backLabel, deletePrompt, cancelLabel, confirmLabel, warningLabel;
    [SerializeField] private TMP_Text[] slotLabels, slotDetails, actionLabels, deleteLabels;
    [SerializeField] private Button[] slotButtons, deleteButtons;
    [SerializeField] private Button backButton, cancelDelete, confirmDelete;
    [SerializeField] private Button finalePlay, finaleMenu, finaleQuit;
    [SerializeField] private TMP_Text finalePlayLabel, finaleMenuLabel, finaleQuitLabel, finaleTitle, finaleSubtitle;
    private ScratchOptionsMenu menu;
    private ScratchGameManager game;
    private bool creating;
    internal bool Creating => creating;
    private int deletion;
    private Coroutine warningMotion;

    internal bool IsVisible => slotPanel != null && slotPanel.activeSelf;

    internal void Bind(ScratchOptionsMenu owner,ScratchGameManager manager)
    {
        menu=owner;
        game=manager;
        if (slotPanel == null) return;
        for (int i=0;i<3;i++)
        {
            int number=i+1;
            slotButtons[i].onClick.AddListener(()=>Pick(number));
            deleteButtons[i].onClick.AddListener(()=>AskDelete(number));
        }
        backButton.onClick.AddListener(menu.NavigateBack);
        cancelDelete.onClick.AddListener(DismissDelete);
        confirmDelete.onClick.AddListener(ConfirmDelete);
        finalePlay?.onClick.AddListener(menu.ContinueFromFinale);
        finaleMenu?.onClick.AddListener(menu.MainMenuFromFinale);
        finaleQuit?.onClick.AddListener(menu.QuitFromFinale);
        Hide();
    }

    internal void Show(bool create)
    {
        creating=create;
        deletion=0;
        deletePanel.SetActive(false);
        slotPanel.SetActive(true);
        RefreshSlots();
        FocusFirst();
    }

    internal void Hide()
    {
        if (slotPanel != null) slotPanel.SetActive(false);
        if (deletePanel != null) deletePanel.SetActive(false);
        deletion=0;
    }

    internal bool TryDismissDelete()
    {
        if (deletion==0) return false;
        DismissDelete();
        return true;
    }

    internal void RefreshSlots()
    {
        backButton.interactable=true;
        foreach (var b in deleteButtons) b.interactable=true;
        var slots=game.ReadSlotList();
        bool en=ScratchOptionsMenu.EnglishSelected;
        title.text=creating ? T("NUOVA PARTITA","NEW GAME") : T("CONTINUA","CONTINUE");
        subheading.text=game.SlotError != null ? T("Impossibile leggere i salvataggi.","Couldn't read save files.") :
            creating ? T("Scegli uno slot libero. Per riusarne uno, prima eliminalo.",
                         "Choose an empty slot. To reuse one, delete it first.") :
                       T("Scegli la partita da riprendere.","Choose a game to resume.");
        backLabel.text=T("INDIETRO","BACK");
        for (int i=0;i<3;i++)
        {
            var slot=slots.Length>i ? slots[i] : null;
            bool available=slot?.CanContinue == true;
            bool empty=slot?.State == SaveSlotState.Empty;
            bool damaged=slot?.State == SaveSlotState.Damaged;
            bool recovered=slot?.State == SaveSlotState.Recovered;
            slotLabels[i].text=(en?"SLOT ":"PARTITA ")+(i+1).ToString("00");
            slotDetails[i].text=available ? Describe(slot,en) :
                empty ? T("Slot libero","Empty slot") :
                damaged ? T("Salvataggio illeggibile","Unreadable save") :
                slot?.State == SaveSlotState.NewerVersion ? T("Versione più recente","Newer version") :
                T("Non disponibile","Unavailable");
            if (recovered) slotDetails[i].text+="\n"+T("Backup recuperato","Backup recovered");
            slotButtons[i].interactable=creating ? empty : available;
            slotButtons[i].targetGraphic.color=slotButtons[i].interactable ?
                new Color32(189,151,82,255) : new Color32(50,56,45,255);
            actionLabels[i].color=slotButtons[i].interactable ?
                new Color32(29,40,32,255) : new Color32(247,234,203,255);
            actionLabels[i].text=creating ? (empty?T("INIZIA","START"):T("OCCUPATO","IN USE")) :
                available ? T("RIPRENDI","RESUME") : T("NON DISPONIBILE","UNAVAILABLE");
            deleteButtons[i].gameObject.SetActive(creating && (available || damaged));
            deleteLabels[i].text=T("ELIMINA","DELETE");
        }
    }

    private static string Describe(ScratchSaveSlot slot,bool en)
    {
        var date=slot.SavedAtUtc?.ToLocalTime().ToString("g",en?CultureInfo.GetCultureInfo("en-GB"):
            CultureInfo.GetCultureInfo("it-IT")) ?? "";
        var data=slot.Data;
        SavedTicketKind latest=SavedTicketKind.Classico;
        foreach (var granted in data.grantedTickets) if ((int)granted>(int)latest) latest=granted;
        foreach (var skill in data.powers.skills)
        {
            if (skill.id=="C03" && (int)latest<2) latest=SavedTicketKind.Fortunato;
            if (skill.id=="C05" && (int)latest<3) latest=SavedTicketKind.Dorato;
            if (skill.id=="C07" && (int)latest<4) latest=SavedTicketKind.Diamante;
        }
        return date+"\n"+data.economy.balance.ToString("N0",en?CultureInfo.GetCultureInfo("en-GB"):
            CultureInfo.GetCultureInfo("it-IT"))+" "+T("monete","coins")+"  /  "+latest;
    }

    private void FocusFirst()
    {
        foreach (var button in slotButtons)
            if (button.interactable) { EventSystem.current?.SetSelectedGameObject(button.gameObject); return; }
        foreach (var button in deleteButtons)
            if (button.gameObject.activeInHierarchy)
            { EventSystem.current?.SetSelectedGameObject(button.gameObject); return; }
        EventSystem.current?.SetSelectedGameObject(backButton.gameObject);
    }

    private void Pick(int number)
    {
        if (!IsVisible || deletion!=0 || menu.IsChangingChannel || !slotButtons[number-1].interactable) return;
        menu.SelectSaveSlot(number,creating);
    }

    private void AskDelete(int number)
    {
        if (!IsVisible || !creating || deletion!=0 || menu.IsChangingChannel ||
            !deleteButtons[number-1].gameObject.activeInHierarchy) return;
        deletion=number;
        deletePrompt.text=T("ELIMINARE LA PARTITA ","DELETE GAME ")+number+"?";
        cancelLabel.text=T("ANNULLA","CANCEL");
        confirmLabel.text=T("ELIMINA","DELETE");
        foreach (var b in slotButtons) b.interactable=false;
        foreach (var b in deleteButtons) b.interactable=false;
        backButton.interactable=false;
        deletePanel.SetActive(true);
        deletePanel.transform.SetAsLastSibling();
        EventSystem.current?.SetSelectedGameObject(cancelDelete.gameObject);
    }

    private void DismissDelete()
    {
        if (deletion==0) return;
        deletion=0;
        deletePanel.SetActive(false);
        RefreshSlots();
        FocusFirst();
    }

    private void ConfirmDelete()
    {
        if (deletion==0) return;
        int removed=deletion;
        if (!game.DeleteSaveSlot(removed)) return;
        deletion=0;
        deletePanel.SetActive(false);
        RefreshSlots();
        EventSystem.current?.SetSelectedGameObject(slotButtons[removed-1].gameObject);
    }

    internal void PresentFinale()
    {
        if (finalePlay == null) return;
        if (finaleTitle != null) finaleTitle.text=T("DEMO COMPLETATA!","DEMO COMPLETE!");
        if (finaleSubtitle != null) finaleSubtitle.text=T("Il vero potere ti aspetta nel gioco completo.",
            "The real power awaits in the full game.");
        finalePlayLabel.text=T("CONTINUA A GRATTARE","KEEP SCRATCHING");
        finaleMenuLabel.text=T("MENU PRINCIPALE","MAIN MENU");
        finaleQuitLabel.text=T("ESCI DAL GIOCO","EXIT GAME");
        EventSystem.current?.SetSelectedGameObject(finalePlay.gameObject);
    }

    internal void Warn()
    {
        if (saveWarning == null) return;
        warningLabel.text=T("Salvataggio non riuscito. Riprova.","Couldn't save. Try again.");
        saveWarning.transform.SetAsLastSibling();
        if (warningMotion != null) StopCoroutine(warningMotion);
        warningMotion=StartCoroutine(WarningLifetime());
    }

    private IEnumerator WarningLifetime()
    {
        saveWarning.SetActive(true);
        yield return new WaitForSecondsRealtime(4f);
        saveWarning.SetActive(false);
        warningMotion=null;
    }

    private static string T(string it,string en)=>ScratchOptionsMenu.EnglishSelected?en:it;
}