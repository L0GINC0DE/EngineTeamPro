using System;
using System.Collections;
using System.Collections.Generic;
using DLJ.SceneTransitions;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class FinalBossDialogueView : MonoBehaviour
{
    [SerializeField, TextArea(2, 5)] private string[] lines = Array.Empty<string>();
    [SerializeField, Min(.01f)] private float secondsPerCharacter = .05f;
    [SerializeField, Min(0f)] private float holdSeconds = 4.5f;
    [SerializeField] private TMP_Text dialogueText;

    [Header("First-use pattern lines")]
    [SerializeField, TextArea(2, 5)] private string pattern1;
    [SerializeField, TextArea(2, 5)] private string pattern2;
    [SerializeField, TextArea(2, 5)] private string pattern3;
    [SerializeField, TextArea(2, 5)] private string pattern4;
    [SerializeField, TextArea(2, 5)] private string pattern5;
    [SerializeField, TextArea(2, 5)] private string pattern6;
    [SerializeField] private TMP_Text patternDialogueText;
    [SerializeField] private Transform bossRoot;

    private readonly HashSet<KTH_BossAction> shownPatterns = new();
    private KTH_Boss[] bossPhases = Array.Empty<KTH_Boss>();
    private Coroutine patternPlayback;
    private bool typingPattern;

    internal bool IsPlayingOpening { get; private set; }

    private void Awake()
    {
        IsPlayingOpening = isActiveAndEnabled && dialogueText != null
            && Array.Exists(lines, line => !string.IsNullOrWhiteSpace(line));
    }

    private void OnEnable()
    {
        if (bossRoot == null) return;

        bossPhases = bossRoot.GetComponents<KTH_Boss>();
        foreach (KTH_Boss phase in bossPhases)
            phase.BeforePattern = ShowPattern;
    }

    private void OnDisable()
    {
        foreach (KTH_Boss phase in bossPhases)
            if (phase != null && phase.BeforePattern == ShowPattern) phase.BeforePattern = null;

        StopAllCoroutines();
        patternPlayback = null;
        IsPlayingOpening = false;
        typingPattern = false;
        if (dialogueText != null) dialogueText.gameObject.SetActive(false);
        if (patternDialogueText != null) patternDialogueText.gameObject.SetActive(false);
    }

    private IEnumerator Start()
    {
        if (!IsPlayingOpening) yield break;

        while (SceneFade.IsTransitioning) yield return null;

        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            yield return TypeLine(dialogueText, line);
            yield return new WaitForSecondsRealtime(holdSeconds);
        }

        dialogueText.gameObject.SetActive(false);
        IsPlayingOpening = false;
    }

    private IEnumerator ShowPattern(KTH_BossAction pattern)
    {
        if (patternDialogueText == null || !shownPatterns.Add(pattern)) return null;

        string line = pattern switch
        {
            KTH_LastBossPattern1 => pattern1,
            KTH_LastBossPattern2 => pattern2,
            KTH_LastBossPattern3 => pattern3,
            KTH_LastBossPattern4 => pattern4,
            KTH_LastBossPattern5 => pattern5,
            KTH_LastBossPattern6 => pattern6,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(line)) return null;

        if (patternPlayback != null) StopCoroutine(patternPlayback);
        typingPattern = true;
        patternPlayback = StartCoroutine(PlayPattern(line));
        return new WaitWhile(() => typingPattern);
    }

    private IEnumerator PlayPattern(string line)
    {
        yield return TypeLine(patternDialogueText, line);
        typingPattern = false;
        yield return new WaitForSecondsRealtime(holdSeconds);
        patternDialogueText.gameObject.SetActive(false);
        patternPlayback = null;
    }

    private IEnumerator TypeLine(TMP_Text text, string line)
    {
        text.text = line;
        text.maxVisibleCharacters = 0;
        text.gameObject.SetActive(true);
        text.ForceMeshUpdate();
        int characterCount = text.textInfo.characterCount;
        float nextCharacterAt = Time.unscaledTime;

        while (text.maxVisibleCharacters < characterCount)
        {
            yield return null;
            if (Time.unscaledTime < nextCharacterAt) continue;
            text.maxVisibleCharacters++;
            nextCharacterAt = Time.unscaledTime + secondsPerCharacter;
        }
    }
}
