using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Displays four scene-authored ticket cards. Locked tickets remain visible.
/// </summary>
[DisallowMultipleComponent]
public sealed class ScratchTicketChoiceUI : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private ScratchGameManager game;
    [SerializeField] private ScratchEconomyManager economy;
    [SerializeField] private ScratchFlowPresentation presentation;
    [SerializeField] private GameObject choicePanel;
    [SerializeField] private Button[] ticketButtons = new Button[4];
    [SerializeField] private TMP_Text[] ticketDetails = new TMP_Text[4];
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private Sprite chooseSprite, lockedSprite;
    [SerializeField] private RectTransform selectionHeader, selectionUpgradeGroup;
    [Header("Scene-authored ticket previews")]
    [SerializeField] private RectTransform[] previewRoots = new RectTransform[4];
    [SerializeField, Range(0f, 1f)] private float lockedPreviewBrightness = .55f;
    [SerializeField, Range(0f, 1f)] private float demoOnlyPreviewBrightness = .20f;
    [SerializeField, Range(0f, 1f)] private float demoOnlyPanelBrightness = .4f;
    [SerializeField, Range(0f, 1f)] private float demoOnlyDividerBrightness = .3f;
    [SerializeField] private Image diamondPanel;
    [SerializeField] private TMP_Text[] diamondStaticLabels;
    [SerializeField] private Image[] diamondDividers;
    [SerializeField, Range(0f, 1f)] private float unaffordablePreviewBrightness = .8f;
    private readonly Image[][] previewImages = new Image[4][];
    [SerializeField] private RectTransform[] walletParts;
    private readonly TMP_Text[,] prizeLabels = new TMP_Text[4, 4];
    private static readonly Color Muted = new Color32(149, 168, 155, 255);
    private static readonly Color Gold = new Color32(234, 194, 92, 255);
    private ScratchSkillTree skills;
    private readonly TMP_Text[,] prizeValues = new TMP_Text[4, 4];
    private readonly GameObject[] locks = new GameObject[4];

    private UnityAction[] buttonActions;
    private readonly ScratchChoiceHoverBindings choiceHovers = new();
    private readonly TMP_Text[] actionLabels = new TMP_Text[4];
    private readonly Image[] actionBackgrounds = new Image[4];
    private static readonly string[] UnlockIds = { "", "C03", "C05", "C07" };
    private static readonly Color Dark = new Color32(32, 59, 51, 255);
    private static readonly Color Cream = new Color32(249, 239, 216, 255);
    private bool registered;
    public bool ChoicePanelVisible => choicePanel != null && choicePanel.activeInHierarchy;

    private void Awake()
    {
        if (game == null) game = GetComponent<ScratchGameManager>();
        if (economy == null) economy = GetComponent<ScratchEconomyManager>();
        if (presentation == null) presentation = GetComponent<ScratchFlowPresentation>();
        // Wait for the presentation and card bindings before showing the initial selection.
        if (choicePanel != null) choicePanel.SetActive(false);
    }

    private void Start()
    {
        if (game == null || economy == null || choicePanel == null ||
            ticketButtons == null || ticketButtons.Length != 4 ||
            ticketDetails == null || ticketDetails.Length != 4 ||
            previewRoots == null || previewRoots.Length != 4)
        {
            Debug.LogError("ScratchTicketChoiceUI: missing managers or card references.", this);
            enabled = false;
            return;
        }

        skills = GetComponent<ScratchSkillTree>();
        buttonActions = new UnityAction[4];
        for (int i = 0; i < 4; i++)
        {
            if (ticketButtons[i] == null || ticketDetails[i] == null || previewRoots[i] == null ||
                !previewRoots[i].IsChildOf(ticketButtons[i].transform))
            {
                Debug.LogError("ScratchTicketChoiceUI: ticket card reference is missing.", this);
                enabled = false;
                return;
            }

            previewImages[i] = previewRoots[i].GetComponentsInChildren<Image>(true);
            var card = ticketButtons[i].transform;
            actionLabels[i] = card.Find("SelectHint")?.GetComponent<TMP_Text>();
            actionBackgrounds[i] = card.Find("ChoiceActionBackground")?.GetComponent<Image>();
            locks[i] = card.Find("ChoiceLock")?.gameObject;
            for (int j = 0; j < 4; j++)
            {
                prizeValues[i, j] = card.Find("PrizeValue_" + j)?.GetComponent<TMP_Text>();
                prizeLabels[i, j] = card.Find("PrizeLabel_" + j)?.GetComponent<TMP_Text>();
            }
            int index = i;
            buttonActions[i] = () => Choose(index);
            ticketButtons[i].onClick.AddListener(buttonActions[i]);
            choiceHovers.Add(ticketButtons[i], () => ChoicePanelVisible && !ScratchOptionsMenu.IsOpen &&
                (presentation == null || presentation.CanShowTicketChoices));
        }

        game.Changed += Refresh;
        economy.Changed += Refresh;
        if (skills != null) skills.Changed += Refresh;
        registered = true;
        Refresh();
    }

    private void OnDestroy()
    {
        choiceHovers.Clear();
        if (registered)
        {
            game.Changed -= Refresh;
            economy.Changed -= Refresh;
            if (skills != null) skills.Changed -= Refresh;
        }

        if (buttonActions != null)
            for (int i = 0; i < buttonActions.Length; i++)
                if (buttonActions[i] != null && ticketButtons[i] != null)
                    ticketButtons[i].onClick.RemoveListener(buttonActions[i]);
    }

    private void Choose(int index)
    {
        if (index < 0 || index >= 4 || !game.WaitingForTicketChoice ||
            (presentation != null && !presentation.CanShowTicketChoices))
            return;

        var kind = (ScratchGameManager.TicketKind)index;
        if (ScratchOptionsMenu.IsOpen || !game.CanChooseTicket(kind)) return;
        ScratchIntroAudio.GetOrCreate().ChoiceClick();
        game.ChooseNextTicket(kind);
        Refresh();
    }

    public void Refresh()
    {
        if (!registered || game == null || economy == null || choicePanel == null || ticketButtons == null)
            return;

        bool show = !game.TicketActive && game.WaitingForTicketChoice &&
            (presentation == null || presentation.ShowingSelectionBackdrop);
        bool acceptInput = show && (presentation == null || presentation.CanShowTicketChoices);
        for (int i = 0; i < 4; i++)
        {
            var kind = (ScratchGameManager.TicketKind)i;
            int cost = ScratchGameManager.TicketPrice(kind);
            int prize = game.TicketPrize(kind);
            bool unlocked = game.IsTicketUnlocked(kind);
            bool affordable = economy.Coins >= cost;
            var unlock = ScratchSkillCatalogV2.Find(UnlockIds[i]);
            bool fullGameOnly = ScratchSkillTree.DemoEdition && unlock != null && !unlock.demoEligible;
            bool dimPanel = i == 3 && fullGameOnly && !unlocked;
            float textBrightness = dimPanel ? demoOnlyPanelBrightness : 1f;
            if (ticketDetails[i] != null)
            {
                ScratchLocalization.Set(ticketDetails[i], cost == 0 ? "Gratis" : cost.ToString("N0"));
                if (i == 3) ticketDetails[i].color = Tint(Gold, textBrightness);
            }
            if (i == 3) RefreshDiamondPanel(dimPanel);

            for (int j = 0; j < 4; j++)
            {
                TMP_Text value = prizeValues[i, j];
                if (value == null) continue;
                var match = new ScratchSymbolManager.MatchResult(
                    (ScratchSymbolManager.MatchTier)(j + 1), "", j + 2);
                long award = ScratchRewardPolicy.Calculate(match, true, prize, economy.BasePrize,
                    cost, economy.ConsecutiveWinningTickets, economy.RewardEffect).RequestedCoins;
                bool attainable = game.MaxScratches >= j + 2;
                ScratchLocalization.Set(value, award.ToString("N0"));
                value.color = Tint(attainable ? Gold : Muted, textBrightness);
                if (prizeLabels[i, j] != null)
                    prizeLabels[i, j].color = Tint(attainable ? Cream : Muted, textBrightness);
            }
            bool selectable = unlocked && affordable;
            RefreshPreview(i, unlocked, affordable, fullGameOnly);
            if (actionLabels[i] != null)
            {
                ScratchLocalization.Set(actionLabels[i], !unlocked ? (fullGameOnly
                    ? "SOLO NEL GIOCO COMPLETO"
                    : "BLOCCATO\n<size=18>Nei potenziamenti</size>")
                    : !affordable ? "MONETE INSUFFICIENTI" : "SCEGLI");
                actionLabels[i].color = selectable ? Dark : Cream;
                actionLabels[i].rectTransform.anchoredPosition = new Vector2(unlocked ? 0 : 18, -326);
                actionLabels[i].rectTransform.sizeDelta = new Vector2(unlocked ? 316 : 290, 64);
                actionLabels[i].fontSize = unlocked && affordable ? 28 : fullGameOnly ? 20 : 23;
            }
            if (actionBackgrounds[i] != null)
            {
                actionBackgrounds[i].sprite = selectable ? chooseSprite : lockedSprite;
                actionBackgrounds[i].color = Color.white;
                if (!selectable) actionBackgrounds[i].overrideSprite = null;
            }
            if (locks[i] != null) locks[i].SetActive(!unlocked);
            if (ticketButtons[i] != null)
                ticketButtons[i].interactable = acceptInput && unlocked && affordable;
        }

        if (statusLabel != null) statusLabel.gameObject.SetActive(false);

        if (choicePanel.activeSelf != show)
            choicePanel.SetActive(show);
    }
    private static Color Tint(Color color, float brightness) =>
        new Color(color.r * brightness, color.g * brightness, color.b * brightness, color.a);

    private void RefreshDiamondPanel(bool dim)
    {
        float brightness = dim ? demoOnlyPanelBrightness : 1f;
        if (diamondPanel != null) diamondPanel.color = Tint(Color.white, brightness);
        if (diamondStaticLabels != null)
            foreach (var label in diamondStaticLabels)
                if (label != null) label.color = Tint(Cream, brightness);
        if (diamondDividers != null)
            foreach (var divider in diamondDividers)
                if (divider != null) divider.color = Tint(Color.white, dim ? demoOnlyDividerBrightness : 1f);
    }

    // Only the existing artwork and its foil/frame images change tint.
    private void RefreshPreview(int index, bool unlocked, bool affordable, bool fullGameOnly)
    {
        float brightness = !unlocked ? (fullGameOnly ? demoOnlyPreviewBrightness : lockedPreviewBrightness)
            : affordable ? 1f : unaffordablePreviewBrightness;
        foreach (Image image in previewImages[index])
        {
            if (image == null) continue;
            Color color = new Color(brightness, brightness, brightness, image.color.a);
            if (image.color != color) image.color = color;
        }
    }


}
