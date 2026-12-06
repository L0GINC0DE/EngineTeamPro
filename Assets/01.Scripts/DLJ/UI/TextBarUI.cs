using _01.Scripts.TAE;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TextBarUI : DisplayActionUI
{
    [SerializeField] private GameObject content;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private GameObject focusLabel;
    [SerializeField] private CanvasGroup frameVisibility;
    [SerializeField] private GameObject equippedFrame;
    [SerializeField] private TMP_Text equippedText;

    [Header("적의 다음 공격")]
    [SerializeField, TextArea] private string nextAttack;
    [SerializeField, Min(0.1f)] private float attackPreviewSeconds = 2f;

    private (BattleUnit enemy, string name, string template)? lastAttack;
    private (BattleUnit enemy, string text) attackOverride;
    private Image icon;

    internal bool IsAvailable => isActiveAndEnabled && !IsDestroyed;
    internal float AttackPreviewSeconds => attackPreviewSeconds;
    internal RectTransform EntranceFrame => frameVisibility != null && frameVisibility.transform.parent == transform.parent
        ? frameVisibility.transform as RectTransform : null;

    internal string Text
    {
        get => dialogueText != null ? dialogueText.text : string.Empty;
        set
        {
            if (dialogueText != null) dialogueText.text = value;
            if (equippedText != null) equippedText.text = value;
        }
    }

    protected override void Display() => Show();

    internal void SetOpeningTextProgress(float progress)
    {
        if (dialogueText == null) return;

        dialogueText.maxVisibleCharacters = progress >= 1f
            ? int.MaxValue
            : Mathf.FloorToInt((dialogueText.text?.Length ?? 0) * progress);
    }

    internal void SetFocusPreview(bool focused)
    {
        if (focusLabel != null) focusLabel.SetActive(focused);
        if (dialogueText != null) dialogueText.enabled = !focused;
    }

    protected override Transform DestructionCrackSurface
    {
        get
        {
            if (equippedFrame != null && equippedFrame.activeSelf) return equippedFrame.transform;
            return frameVisibility != null ? frameVisibility.transform : transform;
        }
    }

    private void Awake()
    {
        icon = GetComponent<Image>();
        SetFocusPreview(false);
    }

    private void OnEnable()
    {
        UpdateFrameVisibility();
        Show();
    }

    private void OnDisable() => UpdateFrameVisibility();

    public void Refresh(BattleUnit nextEnemy)
    {
        if (!IsAvailable || dialogueText == null) return;

        Show();
        var attack = (enemy: nextEnemy, name: nextEnemy != null ? nextEnemy.name : string.Empty,
            template: AttackText(nextEnemy));

        if (lastAttack == attack) return;
        lastAttack = attack;
        Text = string.IsNullOrWhiteSpace(attack.template)
            ? string.Empty
            : attack.template.Replace("{enemy}", attack.name);
    }

    private string AttackText(BattleUnit enemy)
    {
        if (enemy == null) return null;
        if (enemy == attackOverride.enemy && attackOverride.text != null) return attackOverride.text;
        return nextAttack;
    }

    public void EndTurn() => lastAttack = null;

    public void SetEnemyIntent(BattleUnit enemy, string text) => attackOverride = (enemy, text);

    private void OnTransformParentChanged() => UpdateFrameVisibility();

    private void UpdateFrameVisibility()
    {
        bool equipped = frameVisibility != null && transform.parent != frameVisibility.transform.parent;
        bool showEquipped = equipped && equippedFrame != null && IsAvailable;
        if (frameVisibility != null) frameVisibility.alpha = isActiveAndEnabled && !showEquipped ? 1f : 0f;
        if (equippedFrame != null && equippedFrame.activeSelf != showEquipped)
            equippedFrame.SetActive(showEquipped);
        if (icon != null) icon.enabled = IsAvailable && !showEquipped;
        FitDestructionCrack();
    }

    public void Show()
    {
        if (!isActiveAndEnabled) return;
        bool visible = !IsDestroyed;
        if (content != null && content.activeSelf != visible) content.SetActive(visible);
    }

    public override void SetDestroyed(bool destroyed)
    {
        base.SetDestroyed(destroyed);
        UpdateFrameVisibility();
        Show();
        if (!destroyed) return;

        EndTurn();
        Text = string.Empty;
    }
}
