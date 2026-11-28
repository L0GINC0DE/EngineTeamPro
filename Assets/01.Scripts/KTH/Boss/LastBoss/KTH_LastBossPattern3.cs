using _01.Scripts.TAE.Agents;
using UnityEngine;

public class KTH_LastBossPattern3 : KTH_BossAction
{
    [SerializeField]private HealthModule hm;
    [SerializeField]private int healAmount = 20;
    
    [SerializeField]private float windupTime = 0.6f;
    
    [Range(0, 1)]
    [SerializeField]private float maxHealReduction = 0.7f;
    
    [SerializeField]private KTH_AttackBundle bundle = new() { baseDamage = 0f };

    private void Awake()
    {
        if (hm == null) hm = GetComponentInParent<HealthModule>();
    }

    public override void Execute(KTH_Boss kthBoss)
    {
        KTH_Throw.Windup(kthBoss, bundle, windupTime, () => HealTiming(kthBoss));
    }

    private void HealTiming(KTH_Boss kthBoss)
    {
        KTH_Throw.Judge(kthBoss, bundle, kthBoss.transform.position, 1, result =>
        {
            float ratio = result.succeeded ? 1f - maxHealReduction : 1f;
            int amount = Mathf.RoundToInt(healAmount * ratio);
            hm.Heal(amount);
            Debug.Log($"[휴식] 패링 {(result.succeeded ? "성공" : "실패")} → 회복 {amount}");
        })();
    }
}
