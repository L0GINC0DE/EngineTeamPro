using System;
using _01.Scripts.TAE.Agents;
using UnityEngine;

// 레인 3개 리듬 미니게임. 전부 퍼펙트면 데미지 없음
public class KTH_ATPattern4 : KTH_BossAction
{
    [SerializeField] private KTH_RhythmGame game;
    [SerializeField] private int damage = 20;
    [SerializeField, Min(1)] private int noteCount = 12;

    public override void Execute(KTH_Boss kthBoss) => ExecuteTurn(kthBoss, false, null);

    public override void ExecuteTurn(KTH_Boss kthBoss, bool enhanced, Action onComplete)
    {
        game.Play(noteCount, (perfect, good, miss) =>
        {
            // 굿은 반만, 미스는 전부
            int total = Mathf.Max(1, perfect + good + miss);
            int d = Mathf.RoundToInt(damage * (good * 0.5f + miss) / total);

            if (d > 0 && kthBoss.target.TryGetComponent(out HealthModule hm))
                hm.TakeDamage(d, kthBoss.transform.position);

            onComplete?.Invoke();
        });
    }
}
