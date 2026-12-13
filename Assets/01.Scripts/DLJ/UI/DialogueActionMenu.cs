using System;
using System.Collections.Generic;
using _01.Scripts.TAE;
using _01.Scripts.TAE.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public sealed class DialogueActionMenu : MonoBehaviour
{
    [Serializable]
    private struct Choice
    {
        public string label;
        public string effect;
        [TextArea] public string response;

        [Header("결과")]
        [Tooltip("적이 받는 피해 배율 변화. 0.2 = 적 방어력↓ (20% 더 받음), -0.2 = 적 방어력↑")]
        public float enemyTaken;
        [Tooltip("플레이어가 받는 피해 배율 변화. -0.2 = 적 공격력↓, 0.2 = 적 공격력↑")]
        public float playerTaken;
        [Tooltip("선택한 턴 이후 플레이어 턴 몇 번 동안 유지되는지")]
        public int turns;
        [Tooltip("response 아래에 표시할 결과 문구. {turns}는 지속 턴 수로 바뀐다")]
        [TextArea] public string result;
        [Tooltip("적의 현재 체력과 피해 배율을 결과로 보여준다")]
        public bool showEnemyStats;

        public bool HasEffect => !Mathf.Approximately(enemyTaken, 0f) || !Mathf.Approximately(playerTaken, 0f);
    }

    [SerializeField] private TextBarUI dialogue;
    [SerializeField] private GameObject returnFocus;
    [SerializeField, TextArea] private string prompt;
    [SerializeField] private Choice[] choices = Array.Empty<Choice>();

    private readonly TimedTakenModifiers modifiers = new();
    private string previousText;
    private int selectedChoice = -1;
    private int openedFrame;

    public bool IsOpen => selectedChoice >= 0;
    internal bool CanOpen => !IsOpen && isActiveAndEnabled && dialogue != null && dialogue.IsAvailable
        && choices.Length > 0;
    internal bool ChoiceInputEnabled { get; set; } = true;

    public void Open()
    {
        if (!CanOpen) return;

        selectedChoice = 0;
        openedFrame = Time.frameCount;
        previousText = dialogue.Text;
        ShowChoices();
        EventSystem.current?.SetSelectedGameObject(gameObject);
    }

    internal void BeginEntrance()
    {
        ChoiceInputEnabled = false;
        dialogue.Text = previousText;
    }

    public void Close(bool restoreFocus = true)
    {
        if (!IsOpen) return;

        selectedChoice = -1;
        ChoiceInputEnabled = true;
        if (dialogue != null) dialogue.Text = previousText;
        if (restoreFocus && returnFocus != null && returnFocus.activeInHierarchy)
            EventSystem.current?.SetSelectedGameObject(returnFocus);
    }

    private void OnDisable() => Close(restoreFocus: false);

    private void OnDestroy() => modifiers.RevertAll();

    private void Update()
    {
        // TurnManager.Instance는 없으면 새로 만들기 때문에 효과가 걸려 있을 때만 조회한다.
        if (modifiers.IsEmpty) return;
        var turns = TurnManager.Instance;
        modifiers.Tick(turns.PlayerTurnNumber, turns.BattleEnded);
    }

    private void LateUpdate()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;

        var events = EventSystem.current;
        if (events == null || events.currentInputModule is not InputSystemUIInputModule input) return;

        if (input.cancel?.action?.WasPerformedThisFrame() == true)
        {
            Close();
            return;
        }

        if (!ChoiceInputEnabled) return;

        if (input.submit?.action?.WasPerformedThisFrame() == true)
        {
            Choose();
            return;
        }

        var move = input.move?.action;
        if (move != null && move.WasPerformedThisFrame()) Move(move.ReadValue<Vector2>());
    }

    private void Move(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) <= Mathf.Abs(direction.y)) return;

        int step = direction.x > 0f ? 1 : -1;
        int next = (selectedChoice + step + choices.Length) % choices.Length;
        if (next == selectedChoice) return;

        selectedChoice = next;
        ShowChoices();
    }

    private void Choose()
    {
        SfxPlayer.Play(SfxType.Click);
        Choice choice = choices[selectedChoice];
        Close(restoreFocus: false);
        var turns = TurnManager.Instance;
        bool canAct = turns.CanPlayerAct;
        BattleUnit enemy = turns.GetFirstLivingEnemy();
        if (canAct) ApplyEffect(choice, turns.CurrentUnit, enemy, turns.PlayerTurnNumber);

        string text = ResultText(choice, enemy);
        if (!string.IsNullOrWhiteSpace(text)) dialogue.Text = text;
        turns.EndTurn();
        if (canAct && !turns.CanPlayerAct) PlayerUIManager.Instance?.CompleteAction();
    }

    private void ApplyEffect(Choice choice, BattleUnit player, BattleUnit enemy, int currentTurn)
    {
        if (!choice.HasEffect) return;

        int expiresAt = currentTurn + Mathf.Max(1, choice.turns) + 1;
        modifiers.Add(enemy, choice.enemyTaken, expiresAt);
        modifiers.Add(player, choice.playerTaken, expiresAt);
    }

    private static string ResultText(Choice choice, BattleUnit enemy)
    {
        var lines = new List<string>(3);
        if (!string.IsNullOrWhiteSpace(choice.response)) lines.Add(choice.response);
        if (!string.IsNullOrWhiteSpace(choice.result))
            lines.Add(choice.result.Replace("{turns}", Mathf.Max(1, choice.turns).ToString()));
        if (choice.showEnemyStats && enemy != null) lines.Add(EnemyStats(enemy));
        return string.Join("\n", lines);
    }

    private static string EnemyStats(BattleUnit enemy)
    {
        var health = enemy.HealthCompo;
        float taken = enemy.TryGetComponent(out KTH_DefenseStats stats) ? stats.TakenCoefficient : 1f;
        return $"{enemy.name}  HP {health.CurrentHealth}/{health.MaxHealth}  받는 피해 x{taken:0.##}";
    }

    internal void ShowChoices()
    {
        if (!IsOpen || dialogue == null) return;

        string text = prompt ?? string.Empty;
        string effect = choices[selectedChoice].effect;
        int firstRowEnd = Mathf.Min(1, choices.Length - 1);
        for (int i = 0; i < choices.Length; i++)
        {
            text += i % 2 == 0 ? "\n" : "<pos=43%>";
            text += i == selectedChoice ? "> " : "   ";
            text += choices[i].label;
            if (i == firstRowEnd && !string.IsNullOrWhiteSpace(effect))
                text += $"<pos=71%><size=71%><color=#C0CAD8>{effect}</color></size>";
        }
        dialogue.Text = text;
    }
}
