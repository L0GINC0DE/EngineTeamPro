using System;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public class KTH_AttackBundle
{
    [Header("피해")]
    public float baseDamage = 10f;
    public float damageCoefficient = 1f;

    [Header("패링")]
    [Tooltip("Legacy는 기존 씬의 패링 설정을 사용. Block은 완전 차단, Counter는 차단과 반격")]
    public ParryMode parryMode;
    [HideInInspector] public bool parryable = true;
    [Tooltip("Counter 성공 시 적에게 들어가는 원래 공격 피해의 배율")]
    [Min(0)] public float counterMultiplier = 1f;

    [Header("타이밍")]
    [Min(1)] public int inputCount = 1;
    [Tooltip("접촉 시점 앞뒤로 패링에 성공할 수 있는 시간(초)")]
    [FormerlySerializedAs("perfectWindow"), Min(0)]
    public float parryWindow = ParryProfile.DefaultWindow;

    public bool ShowsParryTelegraph => Profile().mode is ParryMode.Block or ParryMode.Counter;

    public ParryProfile Profile(float windowScale = 1f)
    {
        ParryMode mode = parryMode;
        if (mode == ParryMode.Legacy)
            mode = parryable ? ParryMode.Block : ParryMode.Reduce;

        windowScale = Mathf.Max(0, windowScale);
        return new ParryProfile(mode, parryWindow * windowScale, counterMultiplier);
    }
}
