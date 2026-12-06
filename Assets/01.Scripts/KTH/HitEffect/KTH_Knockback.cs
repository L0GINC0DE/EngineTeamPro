using DG.Tweening;
using UnityEngine;

public static class KTH_Knockback
{
    public static Sequence Knockback(Transform target, float dir, KTH_HitEffectSO data)
    {
        target.DOKill(true);
        float originY = target.localPosition.y;

        Sequence seq = DOTween.Sequence().SetTarget(target).SetLink(target.gameObject);
        seq.Append(target.DOLocalMoveY(originY + dir * data.knockbackDistance, data.pushTime).SetEase(data.pushEase));

        if (data.returnToOrigin)
        {
            seq.AppendInterval(data.holdTime);
            seq.Append(target.DOLocalMoveY(originY, data.returnTime).SetEase(data.returnEase));
        }

        seq.Goto(Time.deltaTime, true);
        return seq;
    }
}
