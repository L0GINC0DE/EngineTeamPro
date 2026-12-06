using System;
using DG.Tweening;
using UnityEngine;

[Serializable]
public class Pattern5Data
{
    [field: SerializeField]public float WindupTime{get; private set;}
    [field: SerializeField]public float ApproachDuration{get; private set;}
    [field: SerializeField]public float Reach{get; private set;}
    [field: SerializeField]public float ReturnDuration{get; private set;}
    [field: SerializeField]public float AttackDelayTime{get; private set;}
    [field: SerializeField]public float RecoverTime{get; private set;}
}

public class KTH_LastBossPattern5 : KTH_BossAction
{
    [SerializeField]private KTH_AttackBundle bundle = new() { baseDamage = 10f };
    [SerializeField] private Pattern5Data p5d;

    [SerializeField] private string scratchTrigger = "IsScratch";

    [SerializeField] private float knockbackAngle = 30f;
    [SerializeField] private float knockbackDistance = 2f;
    [SerializeField] private float knockbackDuration = 0.3f;

    private Tween tween;

    private void OnDisable() => tween?.Kill();

    private Action finished;

    public override void Execute(KTH_Boss kthBoss) => ExecuteTurn(kthBoss, false, null);

    // The turn ends once the boss is back in place, after the scratch or after being knocked back.
    public override void ExecuteTurn(KTH_Boss kthBoss, bool enhanced, Action onComplete)
    {
        finished = onComplete;
        Scratch(kthBoss);
    }

    private void Finish()
    {
        Action done = finished;
        finished = null;
        done?.Invoke();
    }

    // 보스는 위, 플레이어는 아래라서 플레이어 쪽 방향으로 내려갔다가 돌아옴
    private void Scratch(KTH_Boss kthBoss)
    {
        tween?.Kill();

        Transform t = kthBoss.transform;
        Transform target = kthBoss.target;
        Vector3 origin = t.position;
        Vector3 dir = (target.position - origin).normalized;
        Vector3 stop = target.position - dir * p5d.Reach;

        Animator animator = kthBoss.GetComponentInChildren<Animator>();
        kthBoss.TryGetComponent(out KTH_ParryTelegraph telegraph);

        Sequence seq = DOTween.Sequence().SetLink(gameObject);
        FinalBossParryTimingView.Cue cue = null;

        Action hit = KTH_Throw.Judge(kthBoss, bundle, origin, 1, r =>
        {
            if (r.parried) Knockback(t, origin, dir);
        });

        seq.AppendInterval(p5d.WindupTime);
        seq.Append(t.DOMove(stop, p5d.ApproachDuration).SetEase(Ease.OutQuad));
        seq.AppendCallback(() =>
        {
            if (animator != null && !string.IsNullOrEmpty(scratchTrigger))
                animator.SetTrigger(scratchTrigger);
            if (bundle.ShowsParryTelegraph && telegraph != null)
                telegraph.Play();
            cue = FinalBossParryTimingView.Begin(target, bundle, this, p5d.AttackDelayTime);
        });
        seq.AppendInterval(p5d.AttackDelayTime);
        seq.AppendCallback(() =>
        {
            cue?.Contact();
            hit();
        });
        seq.AppendInterval(p5d.RecoverTime);
        seq.Append(t.DOMove(origin, p5d.ReturnDuration).SetEase(Ease.OutQuad));
        seq.OnComplete(Finish);

        tween = seq;
    }

    private void Knockback(Transform t, Vector3 origin, Vector3 dir)
    {
        tween?.Kill();

        Vector3 back = Quaternion.Euler(0, 0, knockbackAngle) * -dir;

        Sequence seq = DOTween.Sequence().SetLink(gameObject);
        seq.Append(t.DOMove(t.position + back * knockbackDistance, knockbackDuration).SetEase(Ease.OutQuad));
        seq.Append(t.DOMove(origin, p5d.ReturnDuration).SetEase(Ease.OutQuad));
        seq.OnComplete(Finish);
        tween = seq;
    }
}
