using System;
using DG.Tweening;
using UnityEngine;

public class KTH_ShieldCast : MonoBehaviour
{
    private Vector3 restLocalPosition;
    private Tween tween;
    private Animator animator;

    private SpriteRenderer sr;
    
    private readonly int ThrowHash = Animator.StringToHash("IsThrow");
    private readonly int HitHash = Animator.StringToHash("IsThrowHit");
    private readonly int HitEnd = Animator.StringToHash("IsEnd");
    
    private void Awake()
    {
        sr=GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        restLocalPosition = transform.localPosition;
    }
    
    public void Throw(KTH_Boss boss, KTH_AttackBundle bundle, float flyDuration, float returnDuration,
        int count, Action onComplete = null)
    {
        animator.ResetTrigger(HitEnd);
        animator.SetTrigger(ThrowHash);
        ThrowOnce(boss, bundle, flyDuration, returnDuration, count, count, onComplete);
    }

    private void ThrowOnce(KTH_Boss boss, KTH_AttackBundle bundle, float flyDuration, float returnDuration,
        int total, int remaining, Action onComplete)
    {
        sr.flipX = false;
        if (remaining <= 0)
        {
            animator.SetTrigger(HitEnd);
            onComplete?.Invoke();
            return;
        }

        bool returned = false;
        bool? parried = null;
        void NextIfReady()
        {
            if (!returned || !parried.HasValue) return;

            int nextRemaining = parried.Value ? remaining - 1 : 0;
            ThrowOnce(boss, bundle, flyDuration, returnDuration, total, nextRemaining, onComplete);
        }

        Action hit = KTH_Throw.Judge(boss, bundle, transform.position, total, result =>
        {
            parried = result.parried;
            NextIfReady();
        });

        tween?.Kill();
        tween = KTH_Throw.Throw(transform, boss.target, flyDuration, () =>
        {
            animator.SetTrigger(HitHash);
            hit();
            Return(returnDuration, () =>
            {
                returned = true;
                NextIfReady();
            });
        }).SetLink(gameObject);
    }

    private void Return(float duration, TweenCallback onArrived)
    {
        tween?.Kill();
        tween = transform.DOLocalMove(restLocalPosition, duration).SetEase(Ease.OutQuad)
            .SetLink(gameObject).OnComplete(onArrived);
        
        sr.flipX = true;
    }
}
