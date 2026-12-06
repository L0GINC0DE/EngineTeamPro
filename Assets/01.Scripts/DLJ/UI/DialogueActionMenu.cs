using System;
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
    }

    [SerializeField] private TextBarUI dialogue;
    [SerializeField] private GameObject returnFocus;
    [SerializeField, TextArea] private string prompt;
    [SerializeField] private Choice[] choices = Array.Empty<Choice>();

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
        string response = choices[selectedChoice].response;
        Close(restoreFocus: false);
        if (!string.IsNullOrWhiteSpace(response)) dialogue.Text = response;
        var turns = TurnManager.Instance;
        bool canAct = turns.CanPlayerAct;
        turns.EndTurn();
        if (canAct && !turns.CanPlayerAct) PlayerUIManager.Instance?.CompleteAction();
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
