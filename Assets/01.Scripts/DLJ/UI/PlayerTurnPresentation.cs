using _01.Scripts.TAE.Managers;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class PlayerTurnPresentation : MonoBehaviour
{
    [SerializeField] private RectTransform textBar;
    [SerializeField] private Vector2 textBarTargetPosition;
    [SerializeField] private Transform[] battleUnits;

    [Header("First turn opening")]
    [SerializeField] private DialogueActionMenu actionMenu;
    [SerializeField] private RectTransform turnButtons;
    [SerializeField] private float turnButtonsTargetY = 95f;
    [SerializeField, Min(0f)] private float turnButtonsFocusLift = 100f;
    [SerializeField, Min(0f)] private float dialogueFocusRise = 145f;

    [Header("Turn UI transition")]
    [SerializeField, Min(0f)] private float transitionDuration = 0.3f;

    private Vector2 originalTextBarPosition;
    private Transform originalTextBarParent;
    private Vector2 originalTurnButtonsPosition;
    private bool showingPlayerTurn;
    private bool openingComplete;
    private bool showingActionMenu;
    private bool showingDialogueFocus;
    private float openingTypingEnd;
    private float openingClosingStart;
    private Sequence openingTransition;
    private Sequence actionMenuTransition;
    private Sequence equipmentEntrance;
    private bool equipmentEntranceStarted;
    private TextBarUI dialogue;
    private Button dialogueButton;
    private BattleTutorialView openingTutorial;
    private bool TextBarInPlace => textBar != null && textBar.parent == originalTextBarParent;
    private bool HasDialogue => dialogue != null && dialogue.IsAvailable && TextBarInPlace;

    private bool IsOpeningPending => isActiveAndEnabled && !openingComplete && turnButtons != null;

    internal bool IsOpening => IsOpeningPending
        || (isActiveAndEnabled && openingTutorial != null && openingTutorial.BlocksTurnInput);

    internal bool IsEquipmentEntering => equipmentEntrance != null;
    internal bool BlocksTurnButtons => isActiveAndEnabled
        && (showingActionMenu || actionMenuTransition != null || IsEquipmentEntering);

    public Transform[] BattleUnits => battleUnits;

    internal void BeginEquipmentEntrance(CanvasGroup buttonGroup, PlayableUI[] equipment)
    {
        if (!isActiveAndEnabled || equipmentEntranceStarted) return;

        equipmentEntranceStarted = true;
        if (IsOpeningPending)
            turnButtons.anchoredPosition = new Vector2(originalTurnButtonsPosition.x, turnButtonsTargetY);

        if (buttonGroup == null) return;
        var canvas = buttonGroup.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.rootCanvas.transform is RectTransform viewport)
            equipmentEntrance = PlayerTurnUIEntrance.Play(viewport, equipment, () => equipmentEntrance = null);

        if (IsEquipmentEntering && HasDialogue)
        {
            dialogue.EndTurn();
            dialogue.Text = string.Empty;
        }
    }

    internal void StopEquipmentEntrance() => equipmentEntrance?.Kill();

    private void Awake()
    {
        if (textBar != null)
        {
            originalTextBarParent = textBar.parent;
            originalTextBarPosition = textBar.anchoredPosition;
            dialogue = textBar.GetComponentInChildren<TextBarUI>(true);
        }

        if (turnButtons != null) originalTurnButtonsPosition = turnButtons.anchoredPosition;
        if (dialogue != null) dialogue.TryGetComponent(out dialogueButton);

        if (battleUnits == null) battleUnits = new Transform[0];
    }

    private void LateUpdate()
    {
        TurnManager turnManager = TurnManager.Instance;
        bool isPlayerTurn = turnManager.isActiveAndEnabled && !turnManager.BattleEnded && turnManager.IsPlayerTurn;
        if (isPlayerTurn != showingPlayerTurn)
        {
            showingPlayerTurn = isPlayerTurn;
            MoveToTurnPosition(isPlayerTurn);
        }

        if (isPlayerTurn && IsOpeningPending && equipmentEntranceStarted
            && !IsEquipmentEntering && openingTransition == null)
        {
            if (HasDialogue) PlayOpening(turnManager);
            else FinishOpening(turnManager);
        }

        // J also submits a selection, so handle it after the EventSystem processes input.
        if (isPlayerTurn && openingTransition != null && Keyboard.current?.jKey.wasPressedThisFrame == true)
            AdvanceOpening(turnManager);

        if (!isPlayerTurn || !openingComplete || !HasDialogue || turnButtons == null) return;

        bool menuOpen = actionMenu != null && actionMenu.IsOpen;
        if (menuOpen != showingActionMenu)
        {
            showingActionMenu = menuOpen;
            SetDialogueFocus(false);
            PlayActionMenuTransition(menuOpen, menuOpen ? textBarTargetPosition : originalTextBarPosition);
            return;
        }

        if (BlocksTurnButtons) return;

        bool dialogueFocused = dialogueButton != null &&
            dialogue.transform.IsChildOf(textBar) && dialogueButton.IsActive() && dialogueButton.IsInteractable() &&
            EventSystem.current?.currentSelectedGameObject == dialogue.gameObject;
        if (SetDialogueFocus(dialogueFocused)) MoveDialogueFocus(dialogueFocused);
    }

    private bool SetDialogueFocus(bool focused)
    {
        if (showingDialogueFocus == focused) return false;
        showingDialogueFocus = focused;
        if (dialogue != null) dialogue.SetFocusPreview(focused);
        return true;
    }

    private void MoveDialogueFocus(bool focused)
    {
        textBar.DOKill();
        turnButtons.DOKill();

        Vector2 target = originalTextBarPosition;
        if (focused) target.y += dialogueFocusRise;
        float buttonsY = turnButtonsTargetY + (focused ? turnButtonsFocusLift : 0f);
        PlayMove(textBar.DOAnchorPos(target, transitionDuration));
        PlayMove(turnButtons.DOAnchorPosY(buttonsY, transitionDuration));
    }

    private void PlayActionMenuTransition(bool menuOpen, Vector2 dialogueTarget)
    {
        actionMenuTransition?.Kill();
        textBar.DOKill();
        turnButtons.DOKill();
        actionMenuTransition = DOTween.Sequence().SetId(this).SetUpdate(UpdateType.Late, true);

        if (menuOpen)
        {
            actionMenu.BeginEntrance();
            actionMenuTransition
                .Append(turnButtons.DOAnchorPos(originalTurnButtonsPosition, transitionDuration).SetEase(Ease.OutQuart))
                .Join(textBar.DOAnchorPos(originalTextBarPosition, transitionDuration).SetEase(Ease.OutQuart))
                .AppendCallback(actionMenu.ShowChoices)
                .Append(textBar.DOAnchorPos(dialogueTarget, transitionDuration).SetEase(Ease.OutQuart));
        }
        else
        {
            if (textBar.anchoredPosition != dialogueTarget)
                actionMenuTransition.Append(textBar.DOAnchorPos(dialogueTarget, transitionDuration).SetEase(Ease.OutQuart));

            actionMenuTransition.Append(turnButtons.DOAnchorPosY(turnButtonsTargetY, transitionDuration).SetEase(Ease.OutQuart));
        }

        actionMenuTransition.OnComplete(FinishActionMenuTransition);
        if (transitionDuration <= 0f) actionMenuTransition.Complete(withCallbacks: true);
    }

    private void FinishActionMenuTransition()
    {
        actionMenuTransition = null;
        if (actionMenu != null) actionMenu.ChoiceInputEnabled = true;
    }

    private void PlayOpening(TurnManager turnManager)
    {
        turnButtons.anchoredPosition = new Vector2(originalTurnButtonsPosition.x, turnButtonsTargetY);
        dialogue.EndTurn();
        dialogue.Text = string.Empty;
        dialogue.SetOpeningTextProgress(0f);
        float typingDuration = dialogue.AttackPreviewSeconds * .5f;
        openingTypingEnd = transitionDuration + typingDuration;
        openingClosingStart = transitionDuration + dialogue.AttackPreviewSeconds;

        openingTransition = DOTween.Sequence()
            .SetId(this)
            .SetUpdate(UpdateType.Late, true)
            .Append(textBar.DOAnchorPos(textBarTargetPosition, transitionDuration).SetEase(Ease.OutQuart))
            .AppendCallback(() => dialogue.Refresh(turnManager.GetFirstLivingEnemy()))
            .Append(DOVirtual.Float(0f, 1f, typingDuration, dialogue.SetOpeningTextProgress).SetEase(Ease.Linear))
            .AppendInterval(dialogue.AttackPreviewSeconds - typingDuration)
            .Append(textBar.DOAnchorPos(originalTextBarPosition, transitionDuration).SetEase(Ease.OutQuart))
            .OnComplete(() => FinishOpening(turnManager))
            .OnKill(() =>
            {
                openingTransition = null;
                if (dialogue != null) dialogue.SetOpeningTextProgress(1f);
            });
    }

    private void FinishOpening(TurnManager turnManager)
    {
        openingComplete = true;
        if (turnManager.IsPlayerTurn && turnManager.CurrentUnit.TryGetComponent(out openingTutorial))
            openingTutorial.ShowTurnStart();
    }

    private void AdvanceOpening(TurnManager turnManager)
    {
        float elapsed = openingTransition.Elapsed();
        if (elapsed >= openingTypingEnd)
        {
            if (elapsed < openingClosingStart)
                openingTransition.Goto(openingClosingStart, andPlay: true);
            return;
        }

        openingTransition.Goto(openingTypingEnd, andPlay: false);
        dialogue.Refresh(turnManager.GetFirstLivingEnemy());
        dialogue.SetOpeningTextProgress(1f);
    }

    private void MoveToTurnPosition(bool isPlayerTurn)
    {
        if (!isPlayerTurn) StopEquipmentEntrance();
        DOTween.Kill(this);
        FinishActionMenuTransition();
        showingActionMenu = false;
        SetDialogueFocus(false);
        if (!isPlayerTurn && !openingComplete && turnButtons != null)
            turnButtons.anchoredPosition = originalTurnButtonsPosition;

        if (HasDialogue && (!isPlayerTurn || !IsOpening))
        {
            Vector2 target = isPlayerTurn && turnButtons == null ? textBarTargetPosition : originalTextBarPosition;
            if (openingComplete && turnButtons != null && !Mathf.Approximately(turnButtons.anchoredPosition.y, turnButtonsTargetY))
                PlayActionMenuTransition(false, target);
            else
                PlayMove(textBar.DOAnchorPos(target, transitionDuration));
        }
    }

    private void PlayMove(Tween tween)
    {
        tween.SetId(this).SetUpdate(UpdateType.Late).SetEase(Ease.OutQuart);
        if (transitionDuration <= 0f) tween.Complete();
    }

    private void OnDisable()
    {
        StopEquipmentEntrance();
        DOTween.Kill(this);
        FinishActionMenuTransition();
        SetDialogueFocus(false);
        showingPlayerTurn = false;
        showingActionMenu = false;

        if (TextBarInPlace) textBar.anchoredPosition = originalTextBarPosition;
        if (turnButtons != null)
            turnButtons.anchoredPosition = openingComplete
                ? new Vector2(originalTurnButtonsPosition.x, turnButtonsTargetY)
                : originalTurnButtonsPosition;
    }
}
