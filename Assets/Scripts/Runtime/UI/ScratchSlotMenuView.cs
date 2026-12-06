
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
    [SerializeField] private GameObject slotPanel, saveWarning;
    [SerializeField] private TMP_Text title, subheading, backLabel, warningLabel;
    [SerializeField] private TMP_Text[] slotLabels, slotDetails, slotDates, actionLabels, deleteLabels;
    [SerializeField] private RawImage[] slotActionFoils;
    [SerializeField] private Button[] slotButtons, deleteButtons;
    [SerializeField] private Button backButton;
    [SerializeField] private Button finalePlay, finaleMenu, finaleQuit;
    [SerializeField] private TMP_Text finalePlayLabel, finaleMenuLabel, finaleQuitLabel, finaleTitle, finaleSubtitle, finaleRecap;
    private ScratchOptionsMenu menu;
    private readonly ScratchChoiceHoverBindings choiceHovers = new();
    private bool CanSoundSlots() => IsVisible && deletion == 0 && !menu.IsChangingChannel && !menu.IsScratchingTitle;
    private bool CanSoundFinale() => !ScratchOptionsMenu.IsOpen && !menu.IsChangingChannel;
    private ScratchGameManager game;
    private bool creating;
    internal bool Creating => creating;
    private int deletion;
    private const float DeleteHoldSeconds=1.2f;
    private float deleteHoldElapsed;
    private ScratchIntroAudio holdAudio;
    private string subtitleBeforeDelete;
    private int deleteHoldInput; // 1=mouse, 2=Enter, 3=numpad Enter, 4=Space
    [SerializeField] private RectTransform[] deleteFills;
    [SerializeField] private CanvasGroup finaleCard;
    private Coroutine warningMotion,finaleMotion;
    private readonly Material[] slotScratchMaterials=new Material[3];
    private readonly float[] slotTitleWithSubtitleY=new float[3];
    private static readonly int ScratchProgress=Shader.PropertyToID("_ScratchProgress");

    internal bool IsVisible => slotPanel != null && slotPanel.activeSelf;

    internal void Bind(ScratchOptionsMenu owner,ScratchGameManager manager)
    {
        menu=owner;
        game=manager;
        if (slotPanel == null) return;
        for (int i=0;i<3;i++)
        {
            int number=i+1;
            slotTitleWithSubtitleY[i]=slotDetails[i].rectTransform.anchoredPosition.y;
            var foil=slotActionFoils[i];
            if (foil != null && foil.material != null)
                slotScratchMaterials[i]=foil.material=new Material(foil.material);
            slotButtons[i].onClick.AddListener(()=>Pick(number));
            ScratchOptionsMenu.BindFoilContact(slotButtons[i],()=>CanPick(number));
            choiceHovers.Add(slotButtons[i], () => CanPick(number));
            choiceHovers.Add(deleteButtons[i], CanSoundSlots);
            var trigger=deleteButtons[i].gameObject.AddComponent<EventTrigger>();
            AddDeleteEvent(trigger,EventTriggerType.PointerDown,data=>
            {
                if (data is PointerEventData pointer && pointer.button==PointerEventData.InputButton.Left)
                    BeginDeleteHold(number,1);
            });
            AddDeleteEvent(trigger,EventTriggerType.PointerUp,data=>
            {
                if (data is PointerEventData pointer && pointer.button==PointerEventData.InputButton.Left &&
                    deleteHoldInput==1 && deletion==number) ResetDeleteHold();
            });
            AddDeleteEvent(trigger,EventTriggerType.PointerExit,_=>
            { if (deleteHoldInput==1 && deletion==number) ResetDeleteHold(); });
            AddDeleteEvent(trigger,EventTriggerType.Deselect,_=>
            { if (deletion==number) ResetDeleteHold(); });
        }
        backButton.onClick.AddListener(menu.NavigateBack);
        choiceHovers.Add(backButton, CanSoundSlots);
        choiceHovers.Add(finalePlay, CanSoundFinale);
        choiceHovers.Add(finaleMenu, CanSoundFinale);
        choiceHovers.Add(finaleQuit, CanSoundFinale);
        finalePlay?.onClick.AddListener(menu.ContinueFromFinale);
        finaleMenu?.onClick.AddListener(menu.MainMenuFromFinale);
        finaleQuit?.onClick.AddListener(menu.QuitFromFinale);
        Hide();
    }

    internal void Show(bool create)
    {
        ResetDeleteHold();
        creating=create;
        deletion=0;
        slotPanel.SetActive(true);
        RefreshSlots();
        FocusFirst();
    }

    internal void Hide()
    {
        ResetDeleteHold();
        if (slotPanel != null) slotPanel.SetActive(false);
        deletion=0;
    }

    internal bool TryDismissDelete()
    {
        if (deletion==0) return false;
        ResetDeleteHold();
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
            creating ? (System.Array.Exists(slots,s=>s.State==SaveSlotState.Empty) ?
                T("Scegli uno slot libero.","Choose an empty slot.") :
                T("Tieni premuto ELIMINA per liberare uno slot.","Hold DELETE to free a slot.")) :
                       T("Scegli la partita da riprendere.","Choose a game to resume.");
        backLabel.text=T("INDIETRO","BACK");
        for (int i=0;i<3;i++)
        {
            var slot=slots.Length>i ? slots[i] : null;
            bool available=slot?.CanContinue == true;
            bool empty=slot?.State == SaveSlotState.Empty;
            bool damaged=slot?.State == SaveSlotState.Damaged;
            bool recovered=slot?.State == SaveSlotState.Recovered;
            slotLabels[i].text=(i+1).ToString("00");
            slotDetails[i].text=available ? Describe(slot) :
                empty ? T("Slot libero","Empty slot") :
                damaged ? T("Salvataggio illeggibile","Unreadable save") :
                slot?.State == SaveSlotState.NewerVersion ? T("Versione più recente","Newer version") :
                T("Non disponibile","Unavailable");
            var culture=CultureInfo.GetCultureInfo(en?"en-GB":"it-IT");
            slotDates[i].text=available ? (recovered ? T("Backup recuperato","Backup recovered") :
                slot.Data.economy.balance.ToString("N0",culture)+" "+T("monete","coins")+"  /  "+
                (slot.SavedAtUtc?.ToLocalTime().ToString("g",culture) ?? "")) : "";
            // A one-line status sits on the same row axis as the slot number.
            var titleRect=slotDetails[i].rectTransform;
            var titlePosition=titleRect.anchoredPosition;
            titlePosition.y=available ? slotTitleWithSubtitleY[i] : slotLabels[i].rectTransform.anchoredPosition.y;
            titleRect.anchoredPosition=titlePosition;
            bool canPick=creating ? empty : available;
            bool canDelete=creating && (available || damaged);
            slotButtons[i].interactable=canPick;
            slotActionFoils[i].transform.parent.gameObject.SetActive(canPick);
            actionLabels[i].gameObject.SetActive(canPick);
            actionLabels[i].text=creating ? T("INIZIA","START") : T("RIPRENDI","RESUME");
            deleteButtons[i].gameObject.SetActive(canDelete);
            deleteLabels[i].text=T("ELIMINA","DELETE");
        }
    }

    private static string Describe(ScratchSaveSlot slot)
    {
        var data=slot.Data;
        SavedTicketKind latest=SavedTicketKind.Classico;
        foreach (var granted in data.grantedTickets) if ((int)granted>(int)latest) latest=granted;
        foreach (var skill in data.powers.skills)
        {
            if (skill.id=="C03" && (int)latest<2) latest=SavedTicketKind.Fortunato;
            if (skill.id=="C05" && (int)latest<3) latest=SavedTicketKind.Dorato;
            if (skill.id=="C07" && (int)latest<4) latest=SavedTicketKind.Diamante;
        }
        return latest.ToString();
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

    private bool CanPick(int number) => IsVisible && deletion==0 && !menu.IsChangingChannel &&
        !menu.IsScratchingTitle && slotButtons[number-1].interactable;

    private void Pick(int number)
    {
        if (!CanPick(number)) return;
        var foil=slotScratchMaterials[number-1];
        if (foil != null) foil.SetFloat(ScratchProgress,0f);
        menu.SelectSaveSlot(number,creating,foil);
    }

    private static void AddDeleteEvent(EventTrigger trigger,EventTriggerType type,Action<BaseEventData> callback)
    {
        var entry=new EventTrigger.Entry { eventID=type };
        entry.callback.AddListener(data=>callback(data));
        trigger.triggers.Add(entry);
    }

    private void BeginDeleteHold(int number,int input)
    {
        if (!IsVisible || !creating || menu.IsChangingChannel || menu.IsScratchingTitle ||
            deleteHoldInput!=0 || !deleteButtons[number-1].isActiveAndEnabled ||
            !deleteButtons[number-1].IsInteractable() || deleteFills==null ||
            deleteFills.Length<number || !deleteFills[number-1]) return;
        deletion=number;
        deleteHoldInput=input;
        holdAudio=ScratchIntroAudio.GetOrCreate();
        holdAudio.ChoiceClick();
        holdAudio.StartDeleteHold();
        subtitleBeforeDelete=subheading.text;
        subheading.text=T("Tieni premuto finché il pulsante diventa rosso.","Keep holding until the button turns red.");
    }

    private void Update()
    {
        if (!IsVisible || !creating || !Application.isFocused || menu.IsChangingChannel ||
            menu.IsScratchingTitle || Input.GetKeyDown(KeyCode.Escape))
        {
            if (deleteHoldInput!=0) ResetDeleteHold();
            return;
        }
        if (deleteHoldInput==0)
        {
            var selected=EventSystem.current?.currentSelectedGameObject;
            if (selected!=null)
            {
                for (int i=0;i<deleteButtons.Length;i++)
                {
                    if (deleteButtons[i].gameObject!=selected) continue;
                    if (Input.GetKeyDown(KeyCode.Return)) BeginDeleteHold(i+1,2);
                    else if (Input.GetKeyDown(KeyCode.KeypadEnter)) BeginDeleteHold(i+1,3);
                    else if (Input.GetKeyDown(KeyCode.Space)) BeginDeleteHold(i+1,4);
                    break;
                }
            }
        }
        if (deleteHoldInput==0) return;
        bool stillHeld=deleteHoldInput switch {
            1=>Input.GetMouseButton(0), 2=>Input.GetKey(KeyCode.Return),
            3=>Input.GetKey(KeyCode.KeypadEnter), _=>Input.GetKey(KeyCode.Space)
        };
        if (stillHeld) AdvanceDeleteHold(Mathf.Min(Time.unscaledDeltaTime,.1f));
        else ResetDeleteHold();
    }

    private void OnApplicationFocus(bool focused) { if (!focused) ResetDeleteHold(); }

    private void AdvanceDeleteHold(float delta)
    {
        if (deleteHoldInput==0 || deletion==0) return;
        deleteHoldElapsed+=delta;
        SetDeleteFill(Mathf.Clamp01(deleteHoldElapsed/DeleteHoldSeconds));
        if (deleteHoldElapsed<DeleteHoldSeconds+.15f) return;
        ConfirmDelete();
    }

    private void SetDeleteFill(float value)
    {
        if (deletion>0) deleteFills[deletion-1].anchorMax=new Vector2(value,1);
    }

    private void ResetDeleteHold()
    {
        holdAudio?.StopDeleteHold();
        holdAudio=null;
        SetDeleteFill(0);
        if (deleteHoldInput!=0 && subheading!=null) subheading.text=subtitleBeforeDelete;
        deletion=0;
        deleteHoldInput=0;
        deleteHoldElapsed=0;
    }

    private void ConfirmDelete()
    {
        if (deletion==0) return;
        int removed=deletion;
        ResetDeleteHold();
        if (!game.DeleteSaveSlot(removed)) return;
        ScratchIntroAudio.GetOrCreate().TearDeletedSlot();
        RefreshSlots();
        EventSystem.current?.SetSelectedGameObject(slotButtons[removed-1].gameObject);
    }

    internal void PresentFinale()
    {
        if (finalePlay == null) return;
        if (finaleTitle != null) finaleTitle.text=T("DEMO COMPLETATA!","DEMO COMPLETE!");
        if (finaleSubtitle != null) finaleSubtitle.text=T("Grazie per aver giocato.","Thanks for playing.");
        if (finaleRecap != null)
        {
            int count=game.DemoFinalGoldTickets;
            var culture=CultureInfo.GetCultureInfo(ScratchOptionsMenu.EnglishSelected?"en-GB":"it-IT");
            finaleRecap.text=count>0 ? string.Format(culture,T("{0} DORATI  /  {1:N0} MONETE VINTE",
                "{0} DORATO TICKETS  /  {1:N0} COINS WON"),count,game.DemoFinalGoldPayout) : "";
        }
        finalePlayLabel.text=T("CONTINUA A GRATTARE","KEEP SCRATCHING");
        finaleMenuLabel.text=T("MENU PRINCIPALE","MAIN MENU");
        finaleQuitLabel.text=T("ESCI DAL GIOCO","EXIT GAME");
        if (finaleCard == null) { EventSystem.current?.SetSelectedGameObject(finalePlay.gameObject); return; }
        if (finaleMotion != null) StopCoroutine(finaleMotion);
        finaleMotion=StartCoroutine(LandFinale());
    }

    private IEnumerator LandFinale()
    {
        var card=(RectTransform)finaleCard.transform;
        const float Duration=.33f;
        finaleCard.interactable=false;
        EventSystem.current?.SetSelectedGameObject(null);
        for (float elapsed=0f;elapsed<Duration;elapsed+=Mathf.Min(.04f,Time.unscaledDeltaTime))
        {
            float t=elapsed/Duration;
            float ease=1f-Mathf.Pow(1f-t,3f);
            card.anchoredPosition=new Vector2(0f,48f*(1f-ease)-4f*Mathf.Sin(t*Mathf.PI));
            card.localEulerAngles=new Vector3(0f,0f,2.2f+3.8f*(1f-ease));
            finaleCard.alpha=Mathf.Lerp(.30f,1f,Mathf.SmoothStep(0f,1f,Mathf.Min(1f,t*2f)));
            yield return null;
        }
        card.anchoredPosition=Vector2.zero;
        card.localEulerAngles=new Vector3(0f,0f,2.2f);
        finaleCard.alpha=1f;
        finaleCard.interactable=true;
        finaleMotion=null;
        EventSystem.current?.SetSelectedGameObject(finalePlay.gameObject);
    }

    internal void Warn()
    {
        if (saveWarning == null) return;
        if (warningMotion == null) ScratchIntroAudio.GetOrCreate().SaveWarning();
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

    private void OnDestroy()
    {
        choiceHovers.Clear();
        holdAudio?.StopDeleteHold();
        foreach (var material in slotScratchMaterials) if (material != null) Destroy(material);
    }

    private static string T(string it,string en)=>ScratchOptionsMenu.EnglishSelected?en:it;
}