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

    public override void Execute(KTH_Boss kthBoss)
    {
        Scratch(kthBoss);
    }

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
        });
        seq.AppendInterval(p5d.AttackDelayTime);
        seq.AppendCallback(() => hit());
        seq.AppendInterval(p5d.RecoverTime);
        seq.Append(t.DOMove(origin, p5d.ReturnDuration).SetEase(Ease.OutQuad));

        tween = seq;
    }

    private void Knockback(Transform t, Vector3 origin, Vector3 dir)
    {
        tween?.Kill();

        Vector3 back = Quaternion.Euler(0, 0, knockbackAngle) * -dir;

        Sequence seq = DOTween.Sequence().SetLink(gameObject);
        seq.Append(t.DOMove(t.position + back * knockbackDistance, knockbackDuration).SetEase(Ease.OutQuad));
        seq.Append(t.DOMove(origin, p5d.ReturnDuration).SetEase(Ease.OutQuad));
        tween = seq;
    }
}
