using System;
using System.Collections;
using System.Collections.Generic;
using _01.Scripts.TAE.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Moment = BattleTutorialSO.Moment;

[DisallowMultipleComponent]
public sealed class BattleTutorialView : MonoBehaviour
{
    internal sealed class Progress
    {
        internal int NextTurnStartHint;
        internal bool AttackShown;
        internal bool ParryShown;
        internal bool FirstTurnEndShown;
    }

    private enum TurnPrompt { None, HealthBarBody, AttackWeapon, AttackAction }

    private const float SecondsPerFrame = .2f / .6f;
    private const float CueLeadSeconds = 3f;
    private const float MinimumMotionScale = .25f;

    [SerializeField] private Image speech;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private Sprite[] speechFrames = Array.Empty<Sprite>();
    [SerializeField, Min(.2f)] private float displaySeconds = 4.5f;

    private BattleTutorialSO tutorial;
    private Progress progress;
    private Parry parry;
    private float openedAt;
    private TurnPrompt turnPrompt;
    private Moment? timingMoment;
    private string timingCue;
    private float normalTimeScale;
    private float motionStartedAt;
    private float windupSeconds;
    private bool controlsClock;
    private int frozenFrame;
    private bool attackKeyHeld;
    private Action<bool> heldImpact;
    private int shownFrame;
    private bool skipRequested;

    internal bool IsShowingTurnStart { get; private set; }
    internal bool BlocksTurnInput => IsShowingTurnStart && turnPrompt == TurnPrompt.None;
    internal bool IsHoldingAttackImpact => timingMoment == Moment.AttackTiming && heldImpact != null;
    internal bool HasTutorial => CanShow && progress != null;
    private bool CanShow => isActiveAndEnabled && tutorial != null && speech != null && hintText != null;

    private void Awake() => TryGetComponent(out parry);

    private void OnEnable()
    {
        if (parry == null) return;
        parry.OnPrepared += BeginParryMotion;
        parry.InterceptPress = HandleParryPress;
        parry.InterceptContact = TryHoldParryImpact;
    }

    private void OnDisable()
    {
        if (parry != null)
        {
            parry.OnPrepared -= BeginParryMotion;
            parry.InterceptPress = null;
            parry.InterceptContact = null;
        }
        IsShowingTurnStart = false;
        turnPrompt = TurnPrompt.None;
        EndTiming(success: false);
    }

    internal void SetTutorial(BattleTutorialSO source, Progress campaignProgress)
    {
        tutorial = source;
        progress = campaignProgress;
    }

    internal void ShowTurnStart()
    {
        if (!HasTutorial) return;
        ShowNextTurnStart();
    }

    internal void OnEquipmentSelected(SelectionStep step, UIType type)
    {
        if ((turnPrompt == TurnPrompt.HealthBarBody && step == SelectionStep.Player && type == UIType.HealthBar)
            || (turnPrompt == TurnPrompt.AttackWeapon && step == SelectionStep.Weapon && type == UIType.Attack))
            ShowNextTurnStart();
    }

    internal bool AllowsAction(IPlayerAction action) => !IsShowingTurnStart
        || (turnPrompt == TurnPrompt.AttackAction && action is AttackAction);

    internal IEnumerator PlayAttackLeadIn()
    {
        if (turnPrompt == TurnPrompt.AttackAction) ShowNextTurnStart();
        while (IsShowingTurnStart && turnPrompt == TurnPrompt.None) yield return null;
        yield return PlayLeadIn(Moment.AttackTiming);
    }

    internal IEnumerator PlayParryLeadIn() => PlayLeadIn(Moment.ParryTiming);

    internal IEnumerator PlayFirstTurnEnd()
    {
        if (!HasTutorial || progress.FirstTurnEndShown || TurnManager.Instance.PlayerTurnNumber != 1) yield break;

        var hints = tutorial.GetHints(Moment.FirstTurnEnd);
        if (hints.Count == 0) yield break;
        progress.FirstTurnEndShown = true;
        if (timingMoment == Moment.ParryTiming) EndTiming(success: false);

        foreach (string line in hints)
        {
            if (!CanShow) yield break;
            if (string.IsNullOrWhiteSpace(line)) continue;

            Show(line);
            yield return WaitLine(displaySeconds);
        }
        Hide();
    }

    internal IEnumerator PlayVictory()
    {
        if (!CanShow) yield break;
        var turnStart = tutorial.GetHints(Moment.TurnStart);
        int last = LastLine(turnStart, turnStart.Count);
        var lines = new List<string>();
        if (last >= 0) lines.Add(turnStart[last]);
        foreach (string line in tutorial.GetHints(Moment.Victory))
            if (!string.IsNullOrWhiteSpace(line)) lines.Add(line);
        if (lines.Count == 0) yield break;

        IsShowingTurnStart = false;
        turnPrompt = TurnPrompt.None;
        EndTiming(success: false);
        foreach (string line in lines)
        {
            if (!CanShow) yield break;
            Show(line);
            yield return WaitLine(displaySeconds);
        }
        Hide();
    }

    internal void BeginAttackMotion(float windup) => BeginMotion(Moment.AttackTiming, windup);
    private void BeginParryMotion() => BeginMotion(Moment.ParryTiming, .65f);

    internal bool TryHoldAttackImpact(Action<bool> resolve) => TryHoldImpact(Moment.AttackTiming, resolve);
    private bool TryHoldParryImpact(Action<bool> resolve) => TryHoldImpact(Moment.ParryTiming, resolve);

    internal void CancelAttackTiming()
    {
        if (timingMoment == Moment.AttackTiming) EndTiming(success: false);
    }

    private bool HandleParryPress()
    {
        if (timingMoment != Moment.ParryTiming) return false;
        if (heldImpact != null && Time.frameCount > frozenFrame) EndTiming(success: true);
        return true;
    }

    private void ShowNextTurnStart()
    {
        var hints = tutorial.GetHints(Moment.TurnStart);
        int finalLine = LastLine(hints, hints.Count);
        while (progress.NextTurnStartHint < finalLine)
        {
            string line = hints[progress.NextTurnStartHint++];
            if (string.IsNullOrWhiteSpace(line)) continue;

            IsShowingTurnStart = true;
            turnPrompt = GetTurnPrompt(line);
            Show(line);
            return;
        }

        IsShowingTurnStart = false;
        turnPrompt = TurnPrompt.None;
        Hide();
    }

    private static TurnPrompt GetTurnPrompt(string line)
    {
        string words = line.Replace(" ", string.Empty).Replace("\n", string.Empty).Replace("\r", string.Empty);
        if (words.Contains("선택해봐"))
        {
            if (words.Contains("체력바")) return TurnPrompt.HealthBarBody;
            if (words.Contains("공격버튼")) return TurnPrompt.AttackWeapon;
        }
        return words.Contains("공격을해보자") ? TurnPrompt.AttackAction : TurnPrompt.None;
    }

    private IEnumerator PlayLeadIn(Moment moment)
    {
        if (!HasTutorial) yield break;
        bool attack = moment == Moment.AttackTiming;
        if (attack ? progress.AttackShown : progress.ParryShown) yield break;

        var hints = tutorial.GetHints(moment);
        int last = LastLine(hints, hints.Count);
        if (last < 0) yield break;

        if (attack) progress.AttackShown = true;
        else progress.ParryShown = true;
        timingMoment = moment;
        timingCue = hints[last].Trim() == "지금!" ? hints[last] : null;
        int beforeCue = timingCue != null ? LastLine(hints, last) : last;

        for (int i = 0; i <= beforeCue; i++)
        {
            if (!CanShow || timingMoment != moment) yield break;
            if (string.IsNullOrWhiteSpace(hints[i])) continue;

            Show(hints[i]);
            float seconds = i == beforeCue && timingCue != null ? CueLeadSeconds : displaySeconds;
            yield return WaitLine(seconds);
        }

        if (timingMoment != moment) yield break;
        if (timingCue == null) EndTiming(success: false);
        else Hide();
    }

    // Waits out a line, or less if J skips it.
    private IEnumerator WaitLine(float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end && !skipRequested) yield return null;
        skipRequested = false;
    }

    private static int LastLine(IReadOnlyList<string> hints, int limit)
    {
        for (int i = limit - 1; i >= 0; i--)
            if (!string.IsNullOrWhiteSpace(hints[i])) return i;
        return -1;
    }

    private void BeginMotion(Moment moment, float windup)
    {
        if (!CanShow || timingMoment != moment || timingCue == null || controlsClock) return;
        normalTimeScale = Time.timeScale;
        controlsClock = true;
        motionStartedAt = Time.time;
        windupSeconds = Mathf.Max(.05f, windup);
    }

    private bool TryHoldImpact(Moment moment, Action<bool> resolve)
    {
        if (!CanShow || timingMoment != moment || timingCue == null || heldImpact != null) return false;
        BeginMotion(moment, .05f);
        heldImpact = resolve;
        frozenFrame = Time.frameCount;
        attackKeyHeld = moment == Moment.AttackTiming && Keyboard.current?.jKey.isPressed == true;
        Time.timeScale = 0f;
        Show(timingCue);
        return true;
    }

    private void EndTiming(bool success)
    {
        var resolve = heldImpact;
        heldImpact = null;
        timingCue = null;
        timingMoment = null;
        if (controlsClock)
        {
            controlsClock = false;
            Time.timeScale = normalTimeScale;
        }
        Hide();
        resolve?.Invoke(success);
    }

    private void Show(string line)
    {
        hintText.text = line;
        if (speechFrames.Length > 0) speech.sprite = speechFrames[0];
        openedAt = Time.unscaledTime;
        shownFrame = Time.frameCount;
        skipRequested = false;
        speech.gameObject.SetActive(true);
    }

    private void Hide()
    {
        if (speech != null) speech.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (timingMoment == Moment.ParryTiming && (TurnManager.Instance.BattleEnded || TurnManager.Instance.IsPlayerTurn))
            EndTiming(success: false);

        if (heldImpact != null)
        {
            if (timingMoment == Moment.AttackTiming)
            {
                var key = Keyboard.current?.jKey;
                bool pressed = key?.isPressed == true;
                if (Time.frameCount > frozenFrame && !attackKeyHeld && (pressed || key?.wasPressedThisFrame == true))
                    EndTiming(success: true);
                attackKeyHeld = pressed;
            }
        }
        else if (controlsClock)
        {
            float progress = Mathf.Clamp01((Time.time - motionStartedAt) / windupSeconds);
            Time.timeScale = normalTimeScale * Mathf.Lerp(1f, MinimumMotionScale, progress);
        }

        if (speech == null || !speech.gameObject.activeSelf) return;
        float elapsed = Time.unscaledTime - openedAt;
        // J skips a plain line. Prompt lines wait for their own input, and a held impact takes J as the timing press.
        // The frame check keeps one press from skipping the line it just opened.
        bool skipPressed = heldImpact == null && turnPrompt == TurnPrompt.None && Time.frameCount > shownFrame
            && Keyboard.current?.jKey.wasPressedThisFrame == true;
        if (skipPressed && !IsShowingTurnStart) skipRequested = true;

        if (BlocksTurnInput && (elapsed >= displaySeconds || skipPressed))
        {
            ShowNextTurnStart();
            return;
        }

        if (speechFrames.Length > 0)
            speech.sprite = speechFrames[Mathf.FloorToInt(elapsed / SecondsPerFrame) % speechFrames.Length];
    }
}
