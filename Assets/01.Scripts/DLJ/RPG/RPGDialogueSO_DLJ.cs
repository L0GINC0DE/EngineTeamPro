using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RPGDialogue", menuName = "DLJ/RPG/Dialogue")]
public sealed class RPGDialogueSO_DLJ : ScriptableObject
{
    [Serializable]
    public sealed class Entry
    {
        [SerializeField] private string speakerName;
        [SerializeField] private Sprite portrait;
        [SerializeField, TextArea(3, 8)] private string dialogueText;

        public string SpeakerName => speakerName;
        public Sprite Portrait => portrait;
        public string DialogueText => dialogueText;
    }

    [SerializeField] private List<Entry> entries = new();

    public IReadOnlyList<Entry> Entries => entries;
}
