using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "DLJ/Battle Tutorial", fileName = "BattleTutorial")]
public sealed class BattleTutorialSO : ScriptableObject, ISerializationCallbackReceiver
{
    public enum Moment
    {
        AttackTiming,
        ParryTiming,
        TurnStart,
        FirstTurnEnd,
        Victory
    }

    [Tooltip("마지막 줄은 전투 승리 직후 첫 대사로 쓰인다")]
    [SerializeField, TextArea(2, 5)] private List<string> turnStartHints = new();
    [Tooltip("승리 대사(turnStartHints 마지막 줄) 뒤에 이어서 나오는 대사")]
    [SerializeField, TextArea(2, 5)] private List<string> victoryHints = new();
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
        Moment.Victory => victoryHints,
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
