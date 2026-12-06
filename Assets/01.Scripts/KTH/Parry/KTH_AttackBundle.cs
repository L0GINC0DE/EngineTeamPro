using System;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public class KTH_AttackBundle
{
    public float baseDamage = 10f;
    public float damageCoefficient = 1f;

    public ParryMode parryMode;
    [HideInInspector] public bool parryable = true;
    [Min(0)] public float counterMultiplier = 1f;

    [Min(1)] public int inputCount = 1;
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
