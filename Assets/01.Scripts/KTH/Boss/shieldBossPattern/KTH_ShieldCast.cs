using System;
using DG.Tweening;
using UnityEngine;

public class KTH_ShieldCast : MonoBehaviour
{
    private Vector3 restLocalPosition;
    private Tween tween;
    private Animator animator;

    private SpriteRenderer sr;

    [SerializeField] private float hitPause = 0.22f;
    
    private static readonly int IdleState = Animator.StringToHash("Idle");
    private static readonly int ThrowStartState = Animator.StringToHash("Throw_Start");
    private static readonly int ThrowHitState = Animator.StringToHash("Throw_Hit");
    
    private void Awake()
    {
        sr=GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        restLocalPosition = transform.localPosition;
    }
    
    public void Throw(KTH_Boss boss, KTH_AttackBundle bundle, float flyDuration, float returnDuration,
        int count, Action onComplete = null, Action onEachThrow = null)
    {
        ThrowOnce(boss, bundle, flyDuration, returnDuration, count, count, onComplete, onEachThrow);
    }

    private void ThrowOnce(KTH_Boss boss, KTH_AttackBundle bundle, float flyDuration, float returnDuration,
        int total, int remaining, Action onComplete, Action onEachThrow)
    {
        sr.flipX = false;
        if (remaining <= 0)
        {
            onComplete?.Invoke();
            return;
        }

        bool returned = false;
        bool? parried = null;
        void NextIfReady()
        {
            if (!returned || !parried.HasValue) return;

            int nextRemaining = parried.Value ? remaining - 1 : 0;
            ThrowOnce(boss, bundle, flyDuration, returnDuration, total, nextRemaining, onComplete, onEachThrow);
        }

        Action hit = KTH_Throw.Judge(boss, bundle, transform.position, total, result =>
        {
            parried = result.parried;
            NextIfReady();
        });

        animator.Play(ThrowStartState, 0, 0f);
        onEachThrow?.Invoke();

        tween?.Kill();
        tween = KTH_Throw.Throw(transform, boss, bundle, this, flyDuration, () =>
        {
            animator.Play(ThrowHitState, 0, 0f);
            hit();
            tween = DOVirtual.DelayedCall(hitPause, () => Return(returnDuration, () =>
            {
                animator.Play(IdleState, 0, 0f);
                returned = true;
                NextIfReady();
            }), false).SetLink(gameObject);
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
