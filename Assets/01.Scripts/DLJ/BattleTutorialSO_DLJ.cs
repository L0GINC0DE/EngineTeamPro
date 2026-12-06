using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "DLJ/Battle Tutorial", fileName = "BattleTutorial_DLJ")]
public sealed class BattleTutorialSO_DLJ : ScriptableObject, ISerializationCallbackReceiver
{
    public enum Moment
    {
        AttackTiming,
        ParryTiming,
        TurnStart,
        FirstTurnEnd
    }

    [SerializeField, TextArea(2, 5)] private List<string> turnStartHints = new();
    [SerializeField, TextArea(2, 5)] private List<string> firstTurnEndHints = new();
    [SerializeField, TextArea(2, 5)] private List<string> attackTimingHints = new();
    [SerializeField, TextArea(2, 5)] private List<string> parryTimingHints = new();

    [Serializable]
    private struct LegacyHint
    {
        public Moment moment;
        public string text;
    }

    [SerializeField, HideInInspector] private List<LegacyHint> hints = new();

    internal IReadOnlyList<string> GetHints(Moment moment) =>
        GetHintList(moment) ?? (IReadOnlyList<string>)Array.Empty<string>();

    private List<string> GetHintList(Moment moment) => moment switch
    {
        Moment.TurnStart => turnStartHints,
        Moment.FirstTurnEnd => firstTurnEndHints,
        Moment.AttackTiming => attackTimingHints,
        Moment.ParryTiming => parryTimingHints,
        _ => null
    };

    void ISerializationCallbackReceiver.OnBeforeSerialize() { }

    void ISerializationCallbackReceiver.OnAfterDeserialize()
    {
        if (hints == null) return;

        foreach (var hint in hints)
            GetHintList(hint.moment)?.Add(hint.text);
        hints.Clear();
    }
}
