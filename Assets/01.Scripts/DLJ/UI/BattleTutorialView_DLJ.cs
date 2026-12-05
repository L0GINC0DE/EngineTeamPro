using System;
using System.Collections.Generic;
using _01.Scripts.TAE.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BattleTutorialView_DLJ : MonoBehaviour
{
    private const float SecondsPerFrame = .2f;

    [SerializeField] private Image speech;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private Sprite[] speechFrames = Array.Empty<Sprite>();
    [SerializeField, Min(.2f)] private float displaySeconds = 4.5f;

    private readonly Dictionary<BattleTutorialSO_DLJ.Moment, int> nextHintIndices = new();
    private BattleTutorialSO_DLJ tutorial;
    private BattleTutorialSO_DLJ.Moment? activeMoment;
    private Parry parry;
    private float openedAt;

    internal bool IsShowingTurnStart => activeMoment == BattleTutorialSO_DLJ.Moment.TurnStart;

    private void Awake() => TryGetComponent(out parry);

    private void OnEnable()
    {
        if (parry != null) parry.OnPrepared += ShowParry;
    }

    private void OnDisable()
    {
        if (parry != null) parry.OnPrepared -= ShowParry;
        Hide();
    }

    internal void SetTutorial(BattleTutorialSO_DLJ source) => tutorial = source;

    internal void ShowTurnStart() => TryShow(BattleTutorialSO_DLJ.Moment.TurnStart);

    internal void ShowAttack() => TryShow(BattleTutorialSO_DLJ.Moment.AttackTiming);

    private void ShowParry() => TryShow(BattleTutorialSO_DLJ.Moment.ParryTiming);

    private bool TryShow(BattleTutorialSO_DLJ.Moment moment)
    {
        if (!isActiveAndEnabled || tutorial == null || speech == null || hintText == null) return false;

        var hints = tutorial.GetHints(moment);
        nextHintIndices.TryGetValue(moment, out int nextHintIndex);
        for (int i = nextHintIndex; i < hints.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(hints[i])) continue;

            nextHintIndices[moment] = i + 1;
            hintText.text = hints[i];
            if (speechFrames.Length > 0) speech.sprite = speechFrames[0];
            activeMoment = moment;
            openedAt = Time.unscaledTime;
            speech.gameObject.SetActive(true);
            return true;
        }

        return false;
    }

    private void Hide()
    {
        activeMoment = null;
        if (speech != null) speech.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (speech == null || !speech.gameObject.activeSelf) return;

        if (TurnManager.Instance.BattleEnded)
        {
            Hide();
            return;
        }

        float elapsed = Time.unscaledTime - openedAt;
        if (elapsed >= displaySeconds)
        {
            if (!IsShowingTurnStart || !TryShow(BattleTutorialSO_DLJ.Moment.TurnStart)) Hide();
            return;
        }

        if (speechFrames.Length > 0)
            speech.sprite = speechFrames[Mathf.FloorToInt(elapsed / SecondsPerFrame) % speechFrames.Length];
    }
}
