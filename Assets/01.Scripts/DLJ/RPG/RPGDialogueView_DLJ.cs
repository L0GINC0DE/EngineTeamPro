using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class RPGDialogueView_DLJ : MonoBehaviour
{
    [SerializeField] private RPGDialogueSO_DLJ dialogue;
    [SerializeField] private Image portrait;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private RectTransform dialogueWindow;
    [SerializeField, Min(1f)] private float openHeight;
    [SerializeField] private PlayerInput playerInput;

    private const float WindowTransitionSeconds = 0.5f;

    private int entryIndex;
    private bool canAdvance;
    private bool restorePlayerInput;
    private Tween windowTween;

    private void Start() => BeginDialogue();

    public void BeginDialogue()
    {
        if (!isActiveAndEnabled || dialogueWindow == null || dialogueWindow.gameObject.activeSelf
            || dialogue == null || dialogue.Entries.Count == 0)
            return;

        entryIndex = 0;
        DisplayEntry(dialogue.Entries[entryIndex]);
        restorePlayerInput = playerInput != null && playerInput.inputIsActive;
        if (restorePlayerInput)
            playerInput.DeactivateInput();

        dialogueWindow.gameObject.SetActive(true);
        windowTween = ResizeWindow(openHeight, Ease.OutCubic).OnComplete(() => canAdvance = true);
    }

    private void Update()
    {
        if (!canAdvance || Keyboard.current?.jKey.wasPressedThisFrame != true)
            return;

        if (entryIndex + 1 < dialogue.Entries.Count)
        {
            entryIndex++;
            DisplayEntry(dialogue.Entries[entryIndex]);
            return;
        }

        canAdvance = false;
        windowTween = ResizeWindow(0f, Ease.InCubic).OnComplete(FinishClose);
    }

    private Tween ResizeWindow(float height, Ease ease)
    {
        var size = new Vector2(dialogueWindow.sizeDelta.x, height);
        return dialogueWindow.DOSizeDelta(size, WindowTransitionSeconds).SetEase(ease).SetUpdate(true);
    }

    private void OnDisable()
    {
        windowTween?.Kill();
        FinishClose();
    }

    private void FinishClose()
    {
        canAdvance = false;
        if (dialogueWindow != null)
        {
            dialogueWindow.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0f);
            dialogueWindow.gameObject.SetActive(false);
        }

        if (restorePlayerInput && playerInput != null && playerInput.isActiveAndEnabled)
            playerInput.ActivateInput();
        restorePlayerInput = false;
    }

    private void DisplayEntry(RPGDialogueSO_DLJ.Entry entry)
    {
        if (portrait == null || speakerText == null || bodyText == null)
            return;

        portrait.sprite = entry?.Portrait;
        portrait.enabled = portrait.sprite != null;
        speakerText.text = entry?.SpeakerName ?? string.Empty;
        bodyText.text = entry?.DialogueText ?? string.Empty;
    }
}
