using System.Collections.Generic;
using _01.Scripts.TAE;
using UnityEngine;

// 몇 턴 동안만 유지되는 받는 피해 배율(KTH_DefenseStats.takenModifier) 변경을 관리하고, 만료되면 되돌린다.
public sealed class TimedTakenModifiers
{
    private readonly struct Entry
    {
        public readonly KTH_DefenseStats Stats;
        public readonly float Delta;
        public readonly int ExpiresAtTurn;

        public Entry(KTH_DefenseStats stats, float delta, int expiresAtTurn)
        {
            Stats = stats;
            Delta = delta;
            ExpiresAtTurn = expiresAtTurn;
        }
    }

    private readonly List<Entry> entries = new();

    public bool IsEmpty => entries.Count == 0;

    // expiresAtTurn: 이 플레이어 턴 번호가 시작되면 효과가 풀린다.
    public void Add(BattleUnit unit, float delta, int expiresAtTurn)
    {
        if (unit == null || Mathf.Approximately(delta, 0f)) return;

        if (!unit.TryGetComponent(out KTH_DefenseStats stats))
            stats = unit.gameObject.AddComponent<KTH_DefenseStats>();
        stats.takenModifier += delta;
        entries.Add(new Entry(stats, delta, expiresAtTurn));
    }

    public void Tick(int currentTurn, bool battleEnded)
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            Entry entry = entries[i];
            if (!battleEnded && entry.Stats != null && currentTurn < entry.ExpiresAtTurn) continue;
            Revert(i);
        }
    }

    public void RevertAll()
    {
        for (int i = entries.Count - 1; i >= 0; i--) Revert(i);
    }

    private void Revert(int index)
    {
        Entry entry = entries[index];
        if (entry.Stats != null) entry.Stats.takenModifier -= entry.Delta;
        entries.RemoveAt(index);
    }
}
