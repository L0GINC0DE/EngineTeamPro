using System;
using _01.Scripts.TAE.Agents;
using UnityEngine;

public sealed class KTH_DefenseBundle
{
    private readonly KTH_ParryModule owner;
    private readonly ParryProfile profile;
    private readonly int contactCount;
    private readonly Action<bool> resolve;

    private int contacts;
    private int judged;
    private bool allSucceeded = true;

    internal KTH_DefenseBundle(KTH_ParryModule owner, ParryProfile profile, int contactCount,
        Action<bool> resolve)
    {
        this.owner = owner;
        this.profile = profile;
        this.contactCount = contactCount;
        this.resolve = resolve;
    }

    public void Hit()
    {
        if (contacts >= contactCount) return;
        contacts++;
        owner.JudgeContact(profile, true, Count);
    }

    private void Count(bool succeeded)
    {
        allSucceeded &= succeeded;
        if (++judged == contactCount)
            resolve(allSucceeded);
    }
}

public class KTH_ParryModule : Parry
{
    public event Action<KTH_DefenseResult> OnBundleResolved;
    public event Action<KTH_DefenseResult> OnParried;
    internal bool IsResolvingDamagingParry { get; private set; }

    public KTH_DefenseBundle BeginBundle(KTH_AttackBundle data, int bundleCount, Vector3 hitFrom,
        Action<KTH_DefenseResult> onResolved = null, HealthModule attacker = null, int? contactCount = null)
    {
        TryGetComponent(out KTH_DefenseStats stats);
        ParryProfile profile = data.Profile(stats != null ? stats.timingWindowScale : 1f);
        Prepare(profile);

        return new KTH_DefenseBundle(this, profile, Mathf.Max(1, contactCount ?? data.inputCount),
            succeeded =>
            {
                var result = KTH_DefenseCalculator.Calculate(data, succeeded, bundleCount, stats);
                bool previous = IsResolvingDamagingParry;
                IsResolvingDamagingParry = result.succeeded && result.damage > 0;
                try
                {
                    Resolve(result, hitFrom, attacker);
                }
                finally
                {
                    IsResolvingDamagingParry = previous;
                }
                OnBundleResolved?.Invoke(result);
                onResolved?.Invoke(result);
            });
    }

    private void Resolve(KTH_DefenseResult result, Vector3 hitFrom, HealthModule attacker)
    {
        if (this == null || !gameObject.activeInHierarchy) return;
        TryGetComponent(out HealthModule health);
        if (health != null && health.IsDead) return;

        if (health != null && result.damage > 0)
            health.TakeDamage(result.damage, hitFrom);
        if (this == null || !isActiveAndEnabled) return;

        if (result.counterDamage > 0 && attacker != null && attacker != health && attacker.isActiveAndEnabled)
            attacker.TakeDamage(result.counterDamage, transform.position);

        if (result.succeeded) PlaySuccess();
        if (result.parried) OnParried?.Invoke(result);
    }
}
