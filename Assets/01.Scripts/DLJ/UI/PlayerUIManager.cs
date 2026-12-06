using System;
using System.Collections.Generic;
using System.Linq;
using _01.Scripts.TAE.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public enum SelectionStep
{
    Player,
    Weapon,
    Action
}

public class PlayerUIManager : MonoBehaviour
{
    internal const float EquipmentRevealDuration = .3f;
    private const int MinimumCooldownUIThreshold = 4;
    private const int ExtendedCooldownUIThreshold = 6;
    private const float SelectionOpacity = .5f;
    private const float UISelectionOpacity = .3f;
    private static readonly int OutlineColor = Shader.PropertyToID("_OutlineColor");

    [SerializeField] private Player player;
    [SerializeField] private CanvasGroup buttonGroup;
    [SerializeField] private Selectable firstSelectedButton;
    [SerializeField] private Material focusOutlineMaterial;
    [SerializeField] private Shader focusUIShader;
    [SerializeField] private PlayerStatsView statsView;

    [Header("전투 대사")]
    [SerializeField] private TextBarUI dialogue;
    [SerializeField] private DialogueActionMenu actionMenu;
    [SerializeField] private PlayerTurnPresentation turnPresentation;

    public static PlayerUIManager Instance { get; private set; }

    public SelectionStep CurrentStep { get; private set; }

    private PlayableUI selectedPlayer;
    private PlayableUI selectedWeapon;
    private PlayableUI focusedUI;
    private SelectionStep focusedStep;
    private PlayableUI[] playableUI;
    private Button[] navigationButtons;
    private TurnManager turns;
    private bool inputEnabled;
    private Material focusUIMaterial;

    private PlayerAppearance playerAppearance;
    private BattleTutorialView tutorial;
    private PlayerSelectionArrow focusArrow;
    private PlayerSelectionArrow selectionArrow;
    private readonly List<SpriteRenderer> enemySprites = new();

    private bool CanSelect => isActiveAndEnabled && player != null && player.CanAct
        && (turnPresentation == null || (!turnPresentation.IsOpening && !turnPresentation.IsEquipmentEntering));
    private bool IsActionMenuOpen => actionMenu != null && actionMenu.IsOpen;
    private bool CanUseTurnButtons => !IsActionMenuOpen
        && (turnPresentation == null || !turnPresentation.BlocksTurnButtons);

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (focusUIShader != null) focusUIMaterial = new Material(focusUIShader);
        if (player != null)
        {
            turns = TurnManager.Instance;
            playerAppearance = player.GetComponentInChildren<PlayerAppearance>(true);
            player.TryGetComponent(out tutorial);
        }

        if (buttonGroup != null)
        {
            playableUI = buttonGroup.GetComponentsInChildren<PlayableUI>(true);
            navigationButtons = buttonGroup.GetComponentsInChildren<Button>(true);
        }
    }

    private void Start()
    {
        StageFlow stageFlow = FindFirstObjectByType<StageFlow>();
        if (stageFlow != null && stageFlow.IsUIUnlocked(UIType.Act) && stageFlow.IsUIUnlocked(UIType.TextBar))
            return;

        if (dialogue != null) dialogue.gameObject.SetActive(false);
        if (playableUI == null) return;
        foreach (PlayableUI ui in playableUI)
            if (ui != null && ui is ActUI) ui.gameObject.SetActive(false);
    }

    private void OnEnable() => SetInputEnabled(false);

    private void OnDisable()
    {
        if (turnPresentation != null) turnPresentation.StopEquipmentEntrance();
        ResetSelection();
        SetInputEnabled(false);
    }

    private void OnDestroy()
    {
        if (focusUIMaterial != null) Destroy(focusUIMaterial);
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (player != null && player.CanAct && CanUseTurnButtons && turns != null && turnPresentation != null)
            turnPresentation.BeginEquipmentEntrance(buttonGroup, playableUI);

        bool canSelect = CanSelect;
        if (tutorial == null || !tutorial.IsShowingTurnStart)
        {
            if (canSelect && !inputEnabled)
            {
                ResetSelection();
                if (playerAppearance != null) playerAppearance.HideSelection();
            }
            else if (!canSelect) ResetSelection();
        }

        if (canSelect && CanUseTurnButtons && Keyboard.current?.kKey.wasPressedThisFrame == true)
            CancelSelection();
        SetInputEnabled(canSelect);
        if (canSelect && CanUseTurnButtons) SkipTurnIfNoAction();
    }

    private void SkipTurnIfNoAction()
    {
        if (turns == null || playableUI == null || (tutorial != null && tutorial.IsShowingTurnStart)) return;

        foreach (PlayableUI ui in playableUI)
        {
            if (ui == null || ui is not ActionUI button || !button.isActiveAndEnabled ||
                button.AvailableTurnAction is not { } action) continue;

            if (action is AttackAction && player.AttackCompo == null) continue;
            if (!button.TryGetComponent(out Selectable selectable) || selectable.IsInteractable()) return;
        }

        player.Equip(null, null);
        player.DefenseStats.isDefending = false;
        ResetSelection();
        if (playerAppearance != null) playerAppearance.HideSelection();
        turns.EndTurn();
        SetInputEnabled(false);
    }

    private void LateUpdate()
    {
        RefreshFocusOutline();
        if (!CanSelect || IsActionMenuOpen || dialogue == null) return;

        dialogue.Refresh(TurnManager.Instance.GetFirstLivingEnemy());
    }

    private void RefreshFocusOutline()
    {
        PlayableUI ui = null;
        var events = EventSystem.current;
        GameObject focused = events?.currentSelectedGameObject;
        if (CanSelect && CanUseTurnButtons && buttonGroup != null && focused != null &&
            focused.transform.IsChildOf(buttonGroup.transform) &&
            focused.TryGetComponent(out PlayableUI playable) && playable.isActiveAndEnabled &&
            focused.TryGetComponent(out Selectable selectable) && selectable.IsInteractable())
        {
            if (CurrentStep == SelectionStep.Weapon && playable == selectedPlayer)
                events.SetSelectedGameObject(FindNextFocus(selectable)?.gameObject);
            else ui = playable;
        }

        SetFocusedUI(ui);
    }

    private void SetFocusedUI(PlayableUI ui)
    {
        bool selectingAction = CurrentStep == SelectionStep.Action;
        Color? actionColor = selectingAction ? ui?.UISo?.selectionArrowColor : null;
        if (focusedUI != ui || focusedStep != CurrentStep)
        {
            RemoveArrow(ref focusArrow);
            if (focusedUI != null) focusedUI.SetFocusOutline(null);
            focusedUI = ui;
            focusedStep = CurrentStep;
            if (focusedUI != null)
            {
                Color color = actionColor ?? (focusOutlineMaterial != null && focusOutlineMaterial.HasProperty(OutlineColor)
                    ? focusOutlineMaterial.GetColor(OutlineColor) : Color.white);
                focusedUI.SetFocusOutline(color, focusUIMaterial);
            }
        }

        PlayableUI candidate = !selectingAction && ui != null && ui.CanEquip ? ui : null;
        UIType? type = candidate != null ? candidate.UISo?.uiType : null;
        bool focusingBody = type.HasValue && CurrentStep == SelectionStep.Player && HasOtherEquipment(candidate);
        if (statsView != null && statsView.isActiveAndEnabled)
            statsView.SetEquipment(focusingBody ? candidate : selectedPlayer, focusingBody ? null : candidate);

        SpriteRenderer preview = null;
        if (playerAppearance != null)
        {
            playerAppearance.ShowFocusedBody(focusingBody ? type : null, focusOutlineMaterial);
            playerAppearance.ShowFocusedWeapon(focusingBody ? null : type, focusOutlineMaterial);
            preview = playerAppearance.FocusedBodyRenderer ?? playerAppearance.FocusedWeaponRenderer;
        }
        bool canPreviewAction = selectingAction && ui != null && ui.CanEquip;
        bool targetsEnemy = canPreviewAction && (ui is AttackUI or ActUI);
        bool targetsPlayer = canPreviewAction && (ui is DefendUI or HealUI);
        SpriteRenderer enemyTarget = targetsEnemy ? FindEnemySprite() : null;
        if (playerAppearance != null)
            playerAppearance.ShowActionTarget(targetsPlayer ? playerAppearance.BodyRenderer : enemyTarget,
                actionColor ?? Color.white,
                targetsPlayer ? ui.UISo?.uiType : null);
        if (selectingAction) preview = enemyTarget;

        if (focusArrow != null && (preview == null || focusArrow.Target != preview)) RemoveArrow(ref focusArrow);
        if (focusArrow == null && preview != null && ui != null)
            focusArrow = PlayerSelectionArrow.Create(ui, preview, actionColor,
                targetsEnemy ? player.transform : null, playerAppearance != null ? playerAppearance.BodyRenderer : null);
    }

    private SpriteRenderer FindEnemySprite()
    {
        var enemy = turns != null ? turns.GetFirstLivingEnemy() : null;
        if (enemy == null) return null;

        enemy.GetComponentsInChildren(false, enemySprites);
        foreach (SpriteRenderer renderer in enemySprites)
            if (renderer.enabled && !renderer.forceRenderingOff && renderer.sprite != null && renderer.color.a > 0f &&
                (playerAppearance == null || renderer != playerAppearance.ActionOutlineRenderer))
                return renderer;
        return null;
    }

    private void ResetSelection()
    {
        SetEquipmentSelection(selectedPlayer, false);
        CurrentStep = SelectionStep.Player;
        selectedPlayer = null;
        selectedWeapon = null;
        RemoveArrow(ref selectionArrow);
        UpdateSelectionAppearance();
    }

    private static void RemoveArrow(ref PlayerSelectionArrow arrow)
    {
        if (arrow == null) return;
        arrow.gameObject.SetActive(false);
        Destroy(arrow.gameObject);
        arrow = null;
    }

    private void UpdateSelectionAppearance()
    {
        bool selectingWeapon = CurrentStep == SelectionStep.Weapon;
        SetEquipmentSelection(selectedPlayer, selectingWeapon);
        if (selectionArrow != null) selectionArrow.gameObject.SetActive(selectingWeapon);
        if (playerAppearance != null)
            playerAppearance.SetSelectionOpacity(selectingWeapon ? SelectionOpacity : 1f);
    }

    private static void SetEquipmentSelection(PlayableUI ui, bool selected)
    {
        if (ui == null) return;
        ui.SetSelectionOpacity(selected ? UISelectionOpacity : 1f);
        ui.SetNavigationLocked(selected);
    }

    private void CancelSelection()
    {
        if (CurrentStep == SelectionStep.Player) return;

        SfxPlayer.Play(SfxType.Click);
        bool cancelBody = CurrentStep == SelectionStep.Weapon || selectedPlayer == null;
        PlayableUI cancelled;
        if (!cancelBody)
        {
            cancelled = selectedWeapon;
            selectedWeapon = null;
            CurrentStep = SelectionStep.Weapon;
            if (playerAppearance != null && playerAppearance.Weapon != null)
                playerAppearance.Weapon.HideSelection();
            UpdateSelectionAppearance();
        }
        else
        {
            cancelled = selectedPlayer != null ? selectedPlayer : selectedWeapon;
            ResetSelection();
        }

        if (cancelBody && playerAppearance != null) playerAppearance.HideSelection();

        if (cancelled != null && cancelled.TryGetComponent(out Selectable selectable) &&
            selectable.IsActive() && selectable.IsInteractable())
            EventSystem.current?.SetSelectedGameObject(cancelled.gameObject);
    }

    public void SelectPlayableUI(PlayableUI ui)
    {
        if (!CanSelect || !CanUseTurnButtons || ui == null || !ui.CanEquip || CurrentStep == SelectionStep.Action
            || ui == selectedPlayer || ui == selectedWeapon) return;

        SelectionStep previousStep = CurrentStep;
        if (CurrentStep == SelectionStep.Player && HasOtherEquipment(ui))
        {
            RemoveArrow(ref focusArrow);
            selectedPlayer = ui;
            if (ui.UISo != null && playerAppearance != null)
            {
                playerAppearance.ShowBody(ui.UISo.uiType);
                playerAppearance.PlayBodyConfirmPulse();
                selectionArrow = PlayerSelectionArrow.Create(ui, playerAppearance.BodyRenderer);
            }
            CurrentStep = SelectionStep.Weapon;
        }
        else
        {
            selectedWeapon = ui;
            if (playerAppearance != null)
            {
                playerAppearance.ShowFocusedWeapon(null);
                if (ui.UISo != null)
                {
                    playerAppearance.ShowWeapon(ui.UISo.uiType);
                    playerAppearance.PlayWeaponConfirmPulse();
                }
            }
            CurrentStep = SelectionStep.Action;
        }

        UpdateSelectionAppearance();
        SetInputEnabled(CanSelect);
        EventSystem.current?.SetSelectedGameObject(FindNextFocus(ui.GetComponent<Selectable>())?.gameObject);
        if (tutorial != null && ui.UISo != null) tutorial.OnEquipmentSelected(previousStep, ui.UISo.uiType);
    }

    private bool HasOtherEquipment(PlayableUI ui) => playableUI == null || Array.Exists(playableUI,
        other => other != null && other != ui && other.isActiveAndEnabled && other.CanEquip &&
            (!other.TryGetComponent(out Selectable button) || button.IsInteractable()));

    public void SelectAction(IPlayerAction action)
    {
        if (!CanSelect || !CanUseTurnButtons || CurrentStep != SelectionStep.Action || action == null) return;

        if (selectedWeapon == null || !selectedWeapon.CanEquip || (selectedPlayer != null && !selectedPlayer.CanEquip))
        {
            ResetSelection();
            return;
        }
        player.Equip(selectedPlayer, selectedWeapon);
        UseAction(action);
    }

    public void UseAction(IPlayerAction action)
    {
        if (action == null || player == null) return;
        if (tutorial != null && !tutorial.AllowsAction(action)) return;
        if (player.CanAct) player.DefenseStats.isDefending = false;
        if (action.PlayAction(player, player.BodyUI, player.WeaponUI)) CompleteAction();
        else SetInputEnabled(CanSelect);
    }

    internal void CompleteAction()
    {
        if (turns != null && selectedWeapon != null)
        {
            int ownedUICount = playableUI?.Count(ui => ui != null && ui.UISo != null && ui.gameObject.activeSelf) ?? 0;
            if (ownedUICount >= MinimumCooldownUIThreshold)
            {
                int cooldownTurns = ownedUICount >= ExtendedCooldownUIThreshold ? 2 : 1;
                int firstCooldownTurn = turns.PlayerTurnNumber + 1;
                if (selectedPlayer != null) selectedPlayer.QueueCooldown(firstCooldownTurn, cooldownTurns);
                selectedWeapon.QueueCooldown(firstCooldownTurn, cooldownTurns);
            }
        }
        ResetSelection();
        SetInputEnabled(CanSelect);
    }

    internal void AddDestructionStack(Player owner)
    {
        if (owner != player || playableUI == null) return;

        var candidates = new List<PlayableUI>();
        foreach (PlayableUI ui in playableUI)
        {
            if (ui != null && ui.UISo != null && !ui.IsDestroyed &&
                (ui.isActiveAndEnabled || ui == selectedPlayer || ui == selectedWeapon))
                candidates.Add(ui);
        }
        if (candidates.Count == 0) return;

        PlayableUI target = candidates[Random.Range(0, candidates.Count)];
        target.SetDestructionStacks(target.DestructionStacks + 1);
    }

    private void SetInputEnabled(bool enabled)
    {
        if (!enabled && inputEnabled)
        {
            if (actionMenu != null) actionMenu.Close(restoreFocus: false);
            if (dialogue != null) dialogue.EndTurn();
        }

        bool mainButtonsEnabled = enabled && CanUseTurnButtons;
        bool choosingEquipment = mainButtonsEnabled && CurrentStep != SelectionStep.Action;
        if (turns != null && playableUI != null)
        {
            foreach (PlayableUI ui in playableUI)
                if (ui != null) ui.RefreshCooldown(turns.PlayerTurnNumber, enabled, mainButtonsEnabled);
        }

        if (statsView != null) statsView.SetVisible(choosingEquipment);
        if (!mainButtonsEnabled) SetFocusedUI(null);
        if (buttonGroup != null) buttonGroup.interactable = buttonGroup.blocksRaycasts = mainButtonsEnabled;
        if (mainButtonsEnabled) RefreshNavigation();

        var events = EventSystem.current;
        if (!enabled && events != null && buttonGroup != null)
        {
            if (events.currentSelectedGameObject != null) events.SetSelectedGameObject(null);
        }
        else if (mainButtonsEnabled && !inputEnabled && events != null && firstSelectedButton != null)
        {
            Selectable first = firstSelectedButton.IsActive() && firstSelectedButton.IsInteractable()
                ? firstSelectedButton : FindNextFocus(firstSelectedButton);
            events.SetSelectedGameObject(first?.gameObject);
        }

        inputEnabled = enabled;
    }

    private void RefreshNavigation()
    {
        if (navigationButtons == null) return;

        for (int i = 0; i < navigationButtons.Length; i++)
        {
            Button button = navigationButtons[i];
            if (button == null || button.navigation.mode == Navigation.Mode.None) continue;

            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = FindNavigationButton(i, -1),
                selectOnRight = FindNavigationButton(i, 1)
            };
        }
    }

    private Selectable FindNextFocus(Selectable current)
    {
        if (navigationButtons != null && current is Button button)
        {
            int index = Array.IndexOf(navigationButtons, button);
            if (index >= 0) return FindNavigationButton(index, 1);
        }

        return current?.FindSelectableOnRight() ?? current?.FindSelectableOnLeft();
    }

    private Button FindNavigationButton(int start, int direction)
    {
        int count = navigationButtons.Length;
        for (int offset = 1; offset < count; offset++)
        {
            int index = (start + offset * direction + count) % count;
            Button button = navigationButtons[index];
            if (button != null && button.IsActive() && button.IsInteractable() &&
                button.navigation.mode != Navigation.Mode.None)
                return button;
        }

        return null;
    }
}
