using System;
using System.Collections.Generic;
using _01.Scripts.TAE.Agents;
using DG.Tweening;
using UnityEngine;

public class KTH_RestInterruptedException : Exception
{
    public readonly float achievement;

    public KTH_RestInterruptedException(float achievement) : base($"휴식 방해됨 (달성률 {achievement:0.##})")
    {
        this.achievement = achievement;
    }
}

// 휴식 : 판정 결과만큼 회복
// 플레이어가 휴식을 끊으면 예외 던지고 catch에서 발악 패턴을 다음 턴에 강화로 예약
public class KTH_LastBossPattern3 : KTH_BossAction
{
    [SerializeField]private HealthModule hm;
    [SerializeField]private int healAmount = 20;
    [SerializeField]private float windupTime = 0.6f;
    [Range(0, 1)]
    [SerializeField]private float maxHealReduction = 0.7f;
    [SerializeField]private KTH_AttackBundle bundle = new() { baseDamage = 0f };

    [Header("발악")]
    [Range(0, 1)]
    [SerializeField] private float interruptThreshold = 0.5f;
    [SerializeField] private List<KTH_BossAction> desperatePatterns = new();
    [SerializeField] private bool noRepeatDesperate = true;

    [Header("애니메이션")]
    [SerializeField] private string restBool = "IsRest";
    [SerializeField] private float restHoldTime = 1.2f; // 회복하고 나서 쉬는 모션 유지 시간

    [Header("파티클")]
    [SerializeField] private GameObject restParticle;
    [SerializeField] private Transform particlePoint;

    private Animator animator;
    private GameObject restFx;
    private KTH_BossAction lastDesperate;

    private void Awake()
    {
        if (hm == null) hm = GetComponentInParent<HealthModule>();
    }

    public override void Execute(KTH_Boss kthBoss) => ExecuteTurn(kthBoss, false, null);

    // The turn ends when the rest motion is over, or right after it is interrupted.
    public override void ExecuteTurn(KTH_Boss kthBoss, bool enhanced, Action onComplete)
    {
        animator = kthBoss.GetComponentInChildren<Animator>();
        if (animator != null) animator.SetBool(restBool, true);
        StartRestFx(kthBoss);

        var cue = FinalBossParryTimingView.Begin(kthBoss.target, bundle, this, windupTime);
        KTH_Throw.Windup(kthBoss, bundle, windupTime, () =>
        {
            cue?.Contact();
            HealTiming(kthBoss, onComplete);
        });
    }

    private void EndRest()
    {
        if (animator != null) animator.SetBool(restBool, false);
        StopRestFx();
    }

    private void StartRestFx(KTH_Boss kthBoss)
    {
        if (restFx != null) Destroy(restFx);
        if (restParticle == null) return;

        Transform at = particlePoint != null ? particlePoint : kthBoss.transform;
        restFx = Instantiate(restParticle, at.position, Quaternion.identity, at);
    }

    // 바로 지우면 모이던 불빛이 끊겨서 생성만 멈추고 조금 있다 삭제
    private void StopRestFx()
    {
        if (restFx == null) return;
        foreach (ParticleSystem ps in restFx.GetComponentsInChildren<ParticleSystem>())
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        Destroy(restFx, 1.5f);
        restFx = null;
    }

    private void HealTiming(KTH_Boss kthBoss, Action onComplete)
    {
        KTH_Throw.Judge(kthBoss, bundle, kthBoss.transform.position, 1, result =>
        {
            try
            {
                Rest(result);
                DOVirtual.DelayedCall(restHoldTime, () =>
                {
                    EndRest();
                    onComplete?.Invoke();
                }).SetLink(gameObject);
            }
            catch (KTH_RestInterruptedException e)
            {
                EndRest();
                Debug.Log(e.Message);
                Desperate(kthBoss);
                onComplete?.Invoke();
            }
        })();
    }

    private void Rest(KTH_DefenseResult result)
    {
        float achievement = result.succeeded ? 1f : 0f;
        if (achievement >= interruptThreshold)
            throw new KTH_RestInterruptedException(achievement);

        float ratio = 1f - maxHealReduction * achievement;
        int amount = Mathf.RoundToInt(healAmount * ratio);
        hm.Heal(amount);
        Debug.Log($"[휴식] 패링 {(result.succeeded ? "성공" : "실패")} → 회복 {amount}");
    }

    private void Desperate(KTH_Boss kthBoss)
    {
        List<KTH_BossAction> list = new();
        foreach (KTH_BossAction p in desperatePatterns)
        {
            if (p == null || p == this) continue;
            if (noRepeatDesperate && p == lastDesperate) continue;
            list.Add(p);
        }
        if (list.Count == 0 && lastDesperate != null) list.Add(lastDesperate);
        if (list.Count == 0) return;

        KTH_BossAction pick = list[UnityEngine.Random.Range(0, list.Count)];
        lastDesperate = pick;
        kthBoss.Reserve(pick, true);
    }
}
