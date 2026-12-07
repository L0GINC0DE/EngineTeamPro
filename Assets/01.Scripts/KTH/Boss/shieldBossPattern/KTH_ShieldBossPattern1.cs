using System;
using DG.Tweening;
using DG.Tweening.Core.Easing;
using UnityEngine;

public class KTH_ShieldBossPattern1 : KTH_BossAction
{
    [SerializeField]private float dashDuration = 1f;
    [SerializeField]private float returnDuration = 0.5f;
    [SerializeField] private Ease yEasing = Ease.OutQuad;
    [SerializeField] private AnimationCurve xEasing = new(
        new Keyframe(0f, 0f, 0f, 0f),
        new Keyframe(0.58922744f, 0.18454696f, 1.1424452f, 1.1424452f, 0.33333334f, 0.516581f),
        new Keyframe(0.7445119f, 0.9758533f, 0.19637091f, 0.19637091f, 0.33333334f, 0.3087318f),
        new Keyframe(1f, 1f, 0f, 0f));
    [SerializeField] private Ease returnXEasing = Ease.OutQuad;
    [SerializeField] private KTH_AttackBundle bundle = new();
    [SerializeField] private float parryOvershoot = 3f;
    [SerializeField] private float overshootDuration = 0.3f;

    private static readonly int HitHash = Animator.StringToHash("Hit");

    public override void Execute(KTH_Boss boss) => ExecuteTurn(boss, false, null);

    public override void ExecuteTurn(KTH_Boss boss, bool enhanced, Action onComplete)
    {
        Transform t = boss.transform;
        Vector3 origin = t.position;
        Animator animator = boss.GetComponentInChildren<Animator>();
        
        float contactDist = HalfWidth(t) + HalfWidth(boss.target);
        bool dashing = false;
        bool hit = false;
        bool resolved = false;
        bool returned = false;

        void FinishIfReady()
        {
            if (resolved && returned) onComplete?.Invoke();
        }

        void OnReturned()
        {
            returned = true;
            FinishIfReady();
        }

        Sequence seq = DOTween.Sequence().SetLink(boss.gameObject);
        Action contact = KTH_Throw.Judge(boss, bundle, origin, 1, result =>
        {
            resolved = true;
            if (result.parried)
            {
                returned = false;
                if (animator != null) animator.SetTrigger(HitHash);
                Overshoot(boss, seq, origin, OnReturned);
            }
            FinishIfReady();
        });

        seq.Append(t.DOMoveY(boss.target.position.y, dashDuration).SetEase(yEasing));
        if (bundle.ShowsParryTelegraph && boss.TryGetComponent(out KTH_ParryTelegraph telegraph))
            seq.AppendCallback(telegraph.Play);
        seq.AppendInterval(0.2f);

        // 플레이어 패링 타이밍 원 (DLJ): 돌진 거리 기준으로 줄어듦
        FinalBossParryTimingView.Cue cue = null;
        float startGap = 0f;
        float Gap() => Mathf.Max(0f, Mathf.Abs(t.position.x - boss.target.position.x) - contactDist);

        void Contact()
        {
            if (hit) return;
            hit = true;
            cue?.Contact();
            contact();
        }

        seq.AppendCallback(() =>
        {
            dashing = true;
            startGap = Gap();
            cue = FinalBossParryTimingView.Begin(boss.target, bundle, this, dashDuration, followsProjectile: true);
        });
        seq.Append(t.DOMoveX(boss.target.position.x, dashDuration).SetEase(xEasing));
        seq.AppendCallback(() =>
        {
            dashing = false;
            Contact();
        });
        seq.Append(t.DOMoveX(origin.x, returnDuration).SetEase(returnXEasing));
        seq.Append(t.DOMoveY(origin.y, returnDuration).SetEase(yEasing));
        seq.OnComplete(OnReturned);

        seq.OnUpdate(() =>
        {
            if (!dashing || hit) return;
            float gap = Gap();
            if (gap > 0f)
            {
                if (startGap > 0f) cue?.TrackProjectile(1f - gap / startGap);
                return;
            }
            Contact();
        });
    }

    private void Overshoot(KTH_Boss boss, Sequence dash, Vector3 origin, TweenCallback onReturned)
    {
        dash.Kill();

        Transform t = boss.transform;
        float dir = Mathf.Sign(boss.target.position.x - origin.x);
        float endX = boss.target.position.x + dir * parryOvershoot;

        Sequence seq = DOTween.Sequence().SetLink(boss.gameObject);
        seq.Append(t.DOMoveX(endX, overshootDuration).SetEase(Ease.OutQuad));
        seq.Append(t.DOMoveX(origin.x, returnDuration).SetEase(returnXEasing));
        seq.Append(t.DOMoveY(origin.y, returnDuration).SetEase(yEasing));
        seq.OnComplete(onReturned);
    }

    private static float HalfWidth(Transform tr)
    {
        if (tr.TryGetComponent(out Collider2D col)) return col.bounds.extents.x;
        if (tr.TryGetComponent(out SpriteRenderer sr)) return sr.bounds.extents.x;
        return 0;
    }
}
