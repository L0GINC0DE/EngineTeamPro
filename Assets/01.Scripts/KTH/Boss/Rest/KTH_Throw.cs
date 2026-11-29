using System;
using _01.Scripts.TAE.Agents;
using DG.Tweening;
using UnityEngine;

public static class KTH_Throw
{
    public static void Windup(KTH_Boss boss, KTH_AttackBundle bundle, float time, Action onFire)
    {
        if (bundle.ShowsParryTelegraph && boss.TryGetComponent(out KTH_ParryTelegraph telegraph))
            telegraph.Play();

        DOTween.Sequence().AppendInterval(time).AppendCallback(() => onFire());
    }

    public static Tween Throw(Transform obj, Transform target, float duration, Action onHit)
    {
        Tween tween = null;
        bool hit = false;

        void Hit()
        {
            if (hit) return;
            hit = true;
            tween.Kill();
            onHit?.Invoke();
        }

        tween = obj.DOMove(target.position, duration).SetEase(Ease.Linear)
            .OnUpdate(() =>
            {
                if (Touching(obj, target)) Hit();
            })
            .OnComplete(Hit);
        return tween;
    }

    // 2차 베지어 곡선으로 날림. bend 방향으로 휘었다가 타겟(현재 위치)으로 꺾여 들어감
    public static Tween Curve(Transform obj, Transform target, Vector3 bend, float duration, Action onHit, bool alignToPath = true)
    {
        Vector3 start = obj.position;
        Vector3 control = start + bend;
        Tween tween = null;
        bool hit = false;

        void Hit()
        {
            if (hit) return;
            hit = true;
            tween.Kill();
            onHit?.Invoke();
        }

        tween = DOVirtual.Float(0f, 1f, duration, t =>
        {
            if (hit) return;
            Vector3 end = target != null ? target.position : start;
            Vector3 a = Vector3.Lerp(start, control, t);
            Vector3 b = Vector3.Lerp(control, end, t);
            Vector3 p = Vector3.Lerp(a, b, t);
            p.z = start.z;
            obj.position = p;
            if (alignToPath && (b - a).sqrMagnitude > 0.000001f) obj.rotation = Facing(b - a);
            if (target != null && Touching(obj, target)) Hit();
        }).SetEase(Ease.InQuad).OnComplete(Hit);
        return tween;
    }

    // 오브젝트 아래쪽이 dir을 향하게 (위쪽은 뒤를 봄)
    public static Quaternion Facing(Vector2 dir)
    {
        return Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);
    }

    public static Tween Return(Transform obj, float angle, float direction, float distance, float duration)
    {
        float rad = angle * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Cos(rad) * direction, Mathf.Sin(rad));
        return obj.DOMove(obj.position + dir * distance, duration).SetEase(Ease.OutQuad);
    }

    public static float Direction(Transform from, Transform to)
    {
        return to.position.x >= from.position.x ? 1 : -1;
    }

    public static Action Judge(KTH_Boss boss, KTH_AttackBundle bundle, Vector3 from, int bundleCount = 1,
        Action<KTH_DefenseResult> onResolved = null, int contactCount = 1)
    {
        Transform target = boss.target;
        contactCount = Mathf.Max(1, contactCount);
        if (target != null && target.TryGetComponent(out KTH_ParryModule judge) && judge.isActiveAndEnabled)
        {
            boss.TryGetComponent(out HealthModule attacker);
            return judge.BeginBundle(bundle, bundleCount, from, onResolved, attacker, contactCount).Hit;
        }

        int remaining = contactCount;
        return () =>
        {
            if (--remaining != 0) return;
            KTH_DefenseStats stats = target != null ? target.GetComponent<KTH_DefenseStats>() : null;
            var result = KTH_DefenseCalculator.Calculate(bundle, 0, 0, contactCount, bundleCount, stats);
            if (target != null && target.gameObject.activeInHierarchy && target.TryGetComponent(out HealthModule health))
                health.TakeDamage(result.damage, from);
            onResolved?.Invoke(result);
        };
    }

    private static bool Touching(Transform a, Transform b)
    {
        return GetBounds(a).Intersects(GetBounds(b));
    }

    private static Bounds GetBounds(Transform tr)
    {
        if (tr.TryGetComponent(out Collider2D col)) return col.bounds;
        if (tr.TryGetComponent(out SpriteRenderer sr)) return sr.bounds;
        return new Bounds(tr.position, Vector3.zero);
    }
}
