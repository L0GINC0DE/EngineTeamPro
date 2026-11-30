using _01.Scripts.TAE;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TextBarUI : DisplayActionUI
{
    private enum Message
    {
        Attack,
        Stats
    }

    [SerializeField] private GameObject content;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private CanvasGroup frameVisibility;
    [SerializeField] private GameObject equippedFrame;
    [SerializeField] private TMP_Text equippedText;

    [Header("적의 다음 공격")]
    [SerializeField, TextArea] private string nextAttack;
    [SerializeField, Min(0.1f)] private float attackPreviewSeconds = 2f;
    [SerializeField, Min(0.1f)] private float attackReminderSeconds = 3f;

    [Header("포커스된 버튼의 SO 스탯")]
    [SerializeField, TextArea] private string focusStats;

    private (BattleUnit enemy, string name, string template)? lastAttack;
    private PlayableUI lastButton;
    private (string format, string name, int attack, int defend, int utility) lastStats;
    private (BattleUnit enemy, string text) attackOverride;
    private Message message;
    private Tween messageTimer;
    private bool messageTimeElapsed;
    private Image icon;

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
        UpdateFrameVisibility();
    }

    public void Refresh(BattleUnit nextEnemy, PlayableUI focused)
    {
        if (IsDestroyed || dialogueText == null) return;

        Show();
        var attack = (enemy: nextEnemy, name: nextEnemy != null ? nextEnemy.name : string.Empty,
            template: AttackText(nextEnemy));

        (string format, string name, int attack, int defend, int utility) buttonStats = default;
        if (focused != null && focused.UISo != null)
        {
            var ui = focused.UISo;
            string uiName = string.IsNullOrWhiteSpace(ui.displayName) ? ui.uiType.ToString() : ui.displayName;
            buttonStats = (focusStats, uiName, focused.Attack, focused.Defend, focused.Utility);
        }

        bool attackChanged = lastAttack != attack;
        bool focusChanged = lastButton != focused;
        bool statsChanged = lastStats != buttonStats;
        lastAttack = attack;
        lastButton = focused;
        lastStats = buttonStats;

        bool hasAttack = !string.IsNullOrWhiteSpace(attack.template);
        float? seconds = attackReminderSeconds;

        if (attackChanged && hasAttack)
        {
            message = Message.Attack;
            seconds = attackPreviewSeconds;
        }
        else if (attackChanged || focusChanged || (message == Message.Stats && statsChanged) ||
                 (message == Message.Attack && messageTimeElapsed))
        {
            bool showAttack = hasAttack && string.IsNullOrWhiteSpace(buttonStats.format);
            message = showAttack ? Message.Attack : Message.Stats;
            if (showAttack || !hasAttack) seconds = null;
        }
        else if (message != Message.Attack && hasAttack && messageTimeElapsed)
        {
            message = Message.Attack;
            seconds = null;
        }
        else return;

        SetMessageTimer(seconds);
        Text = message switch
        {
            Message.Attack => attack.template.Replace("{enemy}", attack.name),
            _ => (buttonStats.format ?? string.Empty).Replace("{attack}", buttonStats.attack.ToString())
                .Replace("{defend}", buttonStats.defend.ToString())
                .Replace("{utility}", buttonStats.utility.ToString())
                .Replace("{ui}", buttonStats.name)
        };
    }

    private string AttackText(BattleUnit enemy)
    {
        if (enemy == null) return null;
        if (enemy == attackOverride.enemy && attackOverride.text != null) return attackOverride.text;
        return nextAttack;
    }

    public void EndTurn()
    {
        lastAttack = null;
        SetMessageTimer(null);
    }

    public void SetEnemyIntent(BattleUnit enemy, string text) => attackOverride = (enemy, text);

    private void OnTransformParentChanged() => UpdateFrameVisibility();

    internal void ResumeMessages()
    {
        if (message != Message.Attack)
            SetMessageTimer(attackReminderSeconds);
    }

    private void SetMessageTimer(float? seconds)
    {
        messageTimer?.Kill();
        messageTimer = null;
        messageTimeElapsed = false;
        if (seconds is float duration)
        {
            messageTimer = DOTween.Sequence()
                .SetUpdate(true)
                .SetLink(gameObject)
                .AppendInterval(duration)
                .AppendCallback(() =>
                {
                    messageTimer = null;
                    messageTimeElapsed = true;
                });
        }
    }

    private void UpdateFrameVisibility()
    {
        bool equipped = frameVisibility != null && transform.parent != frameVisibility.transform.parent;
        bool showEquipped = equipped && equippedFrame != null && !IsDestroyed;
        if (frameVisibility != null) frameVisibility.alpha = showEquipped ? 0f : 1f;
        if (equippedFrame != null && equippedFrame.activeSelf != showEquipped)
            equippedFrame.SetActive(showEquipped);
        if (icon != null) icon.enabled = !IsDestroyed && !showEquipped;
        FitDestructionCrack();
    }

    public void Show()
    {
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
