using System;
using UnityEngine;
using UnityEngine.Serialization;

public enum ParryMode
{
    Legacy,
    Unparryable,
    Reduce,
    Block,
    Counter
}

[Serializable]
public struct ParryProfile
{
    public static readonly ParryProfile Default = new(ParryMode.Block);
    public const float DefaultReduction = 0.5f;
    public const float DefaultWindow = 0.08f;

    public ParryMode mode;
    [FormerlySerializedAs("perfectWindow"), Min(0)] public float parryWindow;
    [Min(0)] public float counterMultiplier;

    public ParryProfile(ParryMode mode, float parryWindow = DefaultWindow, float counterMultiplier = 1f)
    {
        this.mode = mode;
        this.parryWindow = parryWindow;
        this.counterMultiplier = counterMultiplier;
    }

    public bool CanParry => mode is ParryMode.Reduce or ParryMode.Block or ParryMode.Counter;
    public float Window => Mathf.Max(0, parryWindow);

    public (float damageMultiplier, int counterDamage, bool blocked, bool succeeded) Resolve(
        float damage, bool succeeded, float maxReduction = DefaultReduction)
    {
        if (!CanParry || !succeeded)
            return (1f, 0, false, false);

        if (mode == ParryMode.Counter)
            return (0f, Mathf.RoundToInt(Mathf.Max(0, damage) * Mathf.Max(0, counterMultiplier)), true, true);

        if (mode == ParryMode.Block)
            return (0f, 0, true, true);

        return (1f - Mathf.Clamp01(maxReduction), 0, false, true);
    }
}
