using System;
using System.Collections;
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

    private IEnumerator Start()
    {
        if (dialogueText == null || !Array.Exists(lines, line => !string.IsNullOrWhiteSpace(line)))
            yield break;

        while (SceneFade.IsTransitioning) yield return null;

        dialogueText.gameObject.SetActive(true);
        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            dialogueText.text = line;
            dialogueText.maxVisibleCharacters = 0;
            dialogueText.ForceMeshUpdate();
            int characterCount = dialogueText.textInfo.characterCount;
            float nextCharacterAt = Time.unscaledTime;

            while (dialogueText.maxVisibleCharacters < characterCount)
            {
                yield return null;
                if (Time.unscaledTime < nextCharacterAt) continue;
                dialogueText.maxVisibleCharacters++;
                nextCharacterAt = Time.unscaledTime + secondsPerCharacter;
            }

            yield return new WaitForSecondsRealtime(holdSeconds);
        }
        dialogueText.gameObject.SetActive(false);
    }
}
