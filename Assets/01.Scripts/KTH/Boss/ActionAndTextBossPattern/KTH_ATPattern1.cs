using System;
using _01.Scripts.TAE.Agents;
using UnityEngine;
using Random = UnityEngine.Random;

public class KTH_ATPattern1 : KTH_BossAction
{
    [SerializeField] private KTH_TalkUI ui;
    [SerializeField] private KTH_TextSo[] texts;
    [SerializeField] private int damage = 10;
    [SerializeField] private Color selectColor;
    
    public override void Execute(KTH_Boss boss) => ExecuteTurn(boss, false, null);

    public override void ExecuteTurn(KTH_Boss boss, bool enhanced, Action onComplete)
    {
        KTH_TextSo so = texts[Random.Range(0, texts.Length)];
        ui.Show(selectColor, so, correct =>
        {
            int d = correct ? damage / 2 : damage;
            if (boss.target.TryGetComponent(out HealthModule hm))
                hm.TakeDamage(d, boss.transform.position);
            onComplete?.Invoke();
        });
    }
}
