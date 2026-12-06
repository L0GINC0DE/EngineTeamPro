using UnityEngine;

public struct KTH_DefenseResult
{
    public int damage;
    public bool parried;
    public bool succeeded;
    public int counterDamage;
}

public static class KTH_DefenseCalculator
{
    public static KTH_DefenseResult Calculate(KTH_AttackBundle bundle, bool succeeded,
        int bundleCount, KTH_DefenseStats stats)
    {
        float baseDamage = bundle.baseDamage * bundle.damageCoefficient;
        float maxReduction = stats != null ? stats.maxReduction : ParryProfile.DefaultReduction;
        var outcome = bundle.Profile().Resolve(baseDamage, succeeded, maxReduction);
        var result = new KTH_DefenseResult
        {
            counterDamage = outcome.counterDamage,
            parried = outcome.blocked,
            succeeded = outcome.succeeded
        };
        if (result.parried) return result;

        float takenCoef = stats != null ? stats.TakenCoefficient : 1;
        float defense = stats != null ? (stats.bodyDefense + stats.weaponDefense) * stats.defenseConversion : 0;
        int minDamage = stats != null ? stats.minDamage : 0;

        float damage = baseDamage * takenCoef * outcome.damageMultiplier
                       - defense / Mathf.Max(1, bundleCount);

        result.damage = Mathf.Max(minDamage, Mathf.RoundToInt(damage));
        return result;
    }
}
