using System;
using UnityEngine;

public class KTH_ATPattern2 : KTH_BossAction
{
    [SerializeField] private KTH_Speaker sp;
    [SerializeField] private KTH_AttackBundle bundle = new() { parryable = false, inputCount = 3 };
    [SerializeField, Min(1)] private int count = 1;
    [SerializeField] private KTH_ShoutStyle style = new();

    public override void Execute(KTH_Boss boss) => ExecuteTurn(boss, false, null);

    public override void ExecuteTurn(KTH_Boss boss, bool enhanced, Action onComplete)
        => sp.Use(boss, bundle, count, style, onComplete);
}
