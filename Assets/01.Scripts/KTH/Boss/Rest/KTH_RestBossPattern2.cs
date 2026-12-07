using System;
using DG.Tweening;
using UnityEngine;

public class KTH_RestBossPattern2 : KTH_BossAction
{
    [SerializeField]private Transform branch;
    [SerializeField]private Animator bodyAnimator;
    [SerializeField]private float windupTime = 0.4f;
    [SerializeField]private float flyDuration = 0.7f;
    [SerializeField]private bool spin = true;
    [SerializeField]private float spinDuration = 0.3f;
    [SerializeField]private KTH_AttackBundle bundle = new();
    [SerializeField, Min(1)]private int maxParry = 3;
    [SerializeField]private float bounceHeight = 3f;
    [SerializeField]private float bounceDuration = 0.4f;
    [SerializeField]private float fallDuration = 0.4f;
    [SerializeField]private float reflectAngle = 45f;
    [SerializeField]private float reflectDistance = 8f;
    [SerializeField]private float reflectDuration = 0.5f;

    [SerializeField]private float enhancedWindupTime = 0.5f;
    [SerializeField]private float enhancedFlyDuration = 0.7f;
    [SerializeField]private KTH_AttackBundle enhancedBundle = new() { baseDamage = 20f };

    private Animator animator;
    
    private readonly int SpinHash=Animator.StringToHash("IsFireCar");
    private readonly int ThrowHash=Animator.StringToHash("IsThrow");
    
    private Vector3 restPosition;
    private Quaternion restRotation;
    private Tween spinTween;

    private KTH_AttackBundle current;

    private void Awake()
    {
        restPosition = branch.localPosition;
        restRotation = branch.localRotation;
        animator = branch.GetComponentInChildren<Animator>();
    }

    public override void Execute(KTH_Boss boss) => ExecuteTurn(boss, false, null);

    public override void ExecuteEnhanced(KTH_Boss boss) => ExecuteTurn(boss, true, null);

    public override void ExecuteTurn(KTH_Boss boss, bool enhanced, Action onComplete)
    {
        if (bodyAnimator != null) bodyAnimator.SetTrigger(ThrowHash);
        if (enhanced)
        {
            BeginEnhanced(boss, onComplete);
            return;
        }

        current = bundle;
        KTH_Throw.Windup(boss, current, windupTime, () => Fire(boss, onComplete));
    }

    private void BeginEnhanced(KTH_Boss boss, Action onComplete)
    {
        current = enhancedBundle;

        spinTween?.Kill();
        spinTween = branch.DOLocalRotate(new Vector3(0, 0, 360), spinDuration, RotateMode.FastBeyond360)
            .SetRelative().SetEase(Ease.Linear).SetLoops(-1);
        if (animator != null) animator.SetBool(SpinHash, true);

        KTH_Throw.Windup(boss, current, enhancedWindupTime,
            () => KTH_Throw.Throw(branch, boss, current, this, enhancedFlyDuration, Hit(boss, 0, onComplete)));
    }

    private void Fire(KTH_Boss boss, Action onComplete)
    {
        if (animator != null) animator.SetBool(SpinHash, false);
        spinTween?.Kill();
        if (spin)
            spinTween = branch.DORotate(new Vector3(0, 0, 360), spinDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear).SetLoops(-1);

        KTH_Throw.Throw(branch, boss, current, this, flyDuration, Hit(boss, 0, onComplete));
    }

    private Action Hit(KTH_Boss boss, int parried, Action onComplete)
    {
        return KTH_Throw.Judge(boss, current, branch.position, maxParry, r =>
        {
            Debug.Log($"[화차] {parried + 1}번째 패링 {(r.succeeded ? "성공" : "실패")}");
            if (!r.parried)
            {
                End(onComplete);
                return;
            }

            float back = KTH_Throw.Direction(boss.target, boss.transform);
            int count = parried + 1;

            if (count >= maxParry)
            {
                KTH_Throw.Return(branch, reflectAngle, back, reflectDistance, reflectDuration)
                    .OnComplete(() => End(onComplete));
                return;
            }

            Action next = Hit(boss, count, onComplete);
            KTH_Throw.Return(branch, 90, back, bounceHeight, bounceDuration)
                .OnComplete(() => KTH_Throw.Throw(branch, boss, current, this, fallDuration, next));
        });
    }

    private void End(Action onComplete)
    {
        spinTween?.Kill();
        branch.localPosition = restPosition;
        branch.localRotation = restRotation;
        if (animator != null) animator.SetBool(SpinHash, false);
        onComplete?.Invoke();
    }

    
}
