using System;
using System.Collections.Generic;
using _01.Scripts.TAE.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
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
    [SerializeField] private Player player;
    [SerializeField] private CanvasGroup buttonGroup;
    [SerializeField] private Selectable firstSelectedButton;

    [Header("Equipped UI (DLJ)")]
    [SerializeField] private EquippedUIView bodyUIView;
    [SerializeField] private EquippedUIView weaponUIView;

    [Header("전투 대사")]
    [SerializeField] private TextBarUI dialogue;
    [SerializeField] private DialogueActionMenu actionMenu;

    public static PlayerUIManager Instance { get; private set; }

    public SelectionStep CurrentStep { get; private set; }

    private PlayableUI selectedPlayer;
    private PlayableUI selectedWeapon;
    private PlayableUI[] playableUI;
    private Button[] navigationButtons;
    private bool inputEnabled;

    private PlayerAppearance playerAppearance;

    // 현재 턴을 가진 플레이어만 UI를 선택할 수 있음
    private bool CanSelect => isActiveAndEnabled && player != null && player.CanAct;
    private bool IsActionMenuOpen => actionMenu != null && actionMenu.IsOpen;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (player != null)
            playerAppearance = player.GetComponentInChildren<PlayerAppearance>(true);

        // 장착 슬롯으로 옮긴 버튼도 원래 UI 순서에서 탐색함
        if (buttonGroup != null)
        {
            playableUI = buttonGroup.GetComponentsInChildren<PlayableUI>(true);
            navigationButtons = buttonGroup.GetComponentsInChildren<Button>(true);
        }
    }

    private void OnEnable() => SetInputEnabled(false);

    private void OnDisable()
    {
        RestoreViews();
        ResetSelection();
        SetInputEnabled(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        bool canSelect = CanSelect;
        if (canSelect && !inputEnabled)
        {
            RestoreViews();
            ResetSelection();
            if (player.BodyUI != null) player.BodyUI.gameObject.SetActive(true);
            if (player.WeaponUI != null) player.WeaponUI.gameObject.SetActive(true);
            if (playerAppearance != null) playerAppearance.HideSelection();
        }
        else if (!canSelect) ResetSelection();
        SetInputEnabled(canSelect);
    }

    private void LateUpdate()
    {
        if (!CanSelect || IsActionMenuOpen || dialogue == null) return;

        GameObject selected = EventSystem.current?.currentSelectedGameObject;
        PlayableUI focused = selected != null ? selected.GetComponent<PlayableUI>() : null;
        dialogue.Refresh(TurnManager.Instance.GetFirstLivingEnemy(), focused);
    }

    private void RestoreViews()
    {
        // 선택한 순서의 역순으로 돌려놔야 원래 버튼 순서가 유지됨
        if (weaponUIView != null) weaponUIView.Restore();
        if (bodyUIView != null) bodyUIView.Restore();
    }

    private void ResetSelection()
    {
        CurrentStep = SelectionStep.Player;
        selectedPlayer = null;
        selectedWeapon = null;
    }

    public void SelectPlayableUI(PlayableUI ui)
    {
        if (!CanSelect || IsActionMenuOpen || ui == null || !ui.CanEquip || CurrentStep == SelectionStep.Action
            || ui == selectedPlayer || ui == selectedWeapon) return;

        Selectable selectable = ui.GetComponent<Selectable>();
        Selectable next = selectable != null
            ? selectable.FindSelectableOnRight() ?? selectable.FindSelectableOnLeft()
            : null;
        bool attached;
        if (CurrentStep == SelectionStep.Player)
        {
            selectedPlayer = ui;
            if (ui.UISo != null && playerAppearance != null) playerAppearance.ShowBody(ui.UISo.uiType);
            attached = bodyUIView != null && bodyUIView.Attach(ui);
            CurrentStep = SelectionStep.Weapon;
        }
        else
        {
            selectedWeapon = ui;
            if (ui.UISo != null && playerAppearance != null) playerAppearance.ShowWeapon(ui.UISo.uiType);
            attached = weaponUIView != null && weaponUIView.Attach(ui);
            CurrentStep = SelectionStep.Action;
        }

        if (!attached) ui.gameObject.SetActive(false);
        SetInputEnabled(CanSelect);
        EventSystem.current?.SetSelectedGameObject(next != null ? next.gameObject : attached ? ui.gameObject : null);
    }

    public void SelectAction(IPlayerAction action)
    {
        if (!CanSelect || IsActionMenuOpen || CurrentStep != SelectionStep.Action || action == null) return;

        if (selectedPlayer == null || !selectedPlayer.CanEquip || selectedWeapon == null || !selectedWeapon.CanEquip)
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
        if (player.CanAct) player.DefenseStats.isDefending = false;
        if (action.PlayAction(player, player.BodyUI, player.WeaponUI)) ResetSelection();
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

        bool mainButtonsEnabled = enabled && !IsActionMenuOpen;
        if (buttonGroup != null) buttonGroup.interactable = buttonGroup.blocksRaycasts = mainButtonsEnabled;
        if (mainButtonsEnabled) RefreshNavigation();

        var events = EventSystem.current;
        if (!enabled && events != null && buttonGroup != null)
        {
            if (events.currentSelectedGameObject != null) events.SetSelectedGameObject(null);
        }
        else if (mainButtonsEnabled && !inputEnabled && events != null && firstSelectedButton != null
            && firstSelectedButton.IsActive() && firstSelectedButton.IsInteractable())
        {
            events.SetSelectedGameObject(firstSelectedButton.gameObject);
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
