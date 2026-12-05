using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;

internal sealed class WeaponFlight
{
    internal const float ChakramArrival = 0.3f;
    private const float ChakramReturnPortion = 0.26f;
    private readonly Transform target;
    private Vector3 lastPosition;

    internal WeaponFlight(Transform target)
    {
        this.target = target;
        lastPosition = target.position;
    }

    private Vector3 TargetPosition(float depth)
    {
        if (target != null) lastPosition = target.position;
        lastPosition.z = depth;
        return lastPosition;
    }

    internal void PlaceAtTarget(Transform weapon) => weapon.position = TargetPosition(weapon.position.z);

    internal IEnumerator Play(Animator animator, SpriteRenderer renderer, Vector3 rest, Action onChakramContact)
    {
        Transform weapon = animator.transform;
        bool chakram = onChakramContact != null;
        Tween outbound = null;
        while (renderer != null && animator != null && animator.isActiveAndEnabled)
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("Base Layer.Ready")) yield break;

            float time = state.normalizedTime;
            if (state.IsName("Base Layer.ShieldReturn") || (chakram && time >= ChakramArrival))
            {
                outbound?.Kill();
                float remaining = Mathf.Clamp01(1f - time);
                if (chakram)
                {
                    onChakramContact();
                    remaining = Mathf.Min(remaining, ChakramReturnPortion);
                }

                weapon.DOLocalMove(rest, state.length * remaining)
                    .SetEase(Ease.Linear).SetUpdate(chakram).SetId(this);
                yield break;
            }

            if (state.IsName("Base Layer.ShieldHit"))
                PlaceAtTarget(weapon);
            else if (outbound == null && (chakram || state.IsName("Base Layer.ShieldThrow")))
            {
                Vector3 aim = TargetPosition(weapon.position.z);
                float end = chakram ? ChakramArrival : 1f;
                outbound = weapon.DOMove(aim, state.length * Mathf.Max(0f, end - time)).SetEase(Ease.Linear).SetId(this);
                outbound.OnUpdate(() =>
                {
                    float progress = outbound.ElapsedPercentage();
                    weapon.position += (TargetPosition(aim.z) - aim) * progress;
                });
            }
            yield return null;
        }
    }

    internal void Stop() => DOTween.Kill(this);
}
