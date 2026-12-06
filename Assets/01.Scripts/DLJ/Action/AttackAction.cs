using System;
using System.Collections;
using _01.Scripts.TAE;
using UnityEngine;
using UnityEngine.InputSystem;

public class AttackAction : IPlayerAction
{
    private const float MinimumWindup = .45f;
    private const float InputBuffer = .08f;
    private const float TimedHitEffectMultiplier = 1.5f;

    // Raised when the attack motion begins (after any tutorial lead-in), so extra visuals can follow along.
    public static event Action<Player> AttackMotionStarted;

    public bool PlayAction(Player owner, PlayableUI playerUI, PlayableUI weaponUI) =>
        PlayAction(owner, weaponUI != null ? weaponUI.UISo : null);

    // Attacks with the weapon data alone, for scenes that have no equipment UI.
    public bool PlayAction(Player owner, PlayableUISO stats)
    {
        if (owner == null || !owner.CanAct || owner.AttackCompo == null) return false;
        if (stats == null) return false;

        var appearance = owner.GetComponentInChildren<PlayerAppearance>();
        int weaponDamage = stats.damage;
        float successfulTimingMultiplier = stats.attackTimingMultiplier;
        bool timedHit = false;

        bool ExecuteAttack(BattleUnit target)
        {
            float timingMultiplier = timedHit ? successfulTimingMultiplier : 1f;
            float takenCoefficient = target.TryGetComponent(out KTH_DefenseStats defense)
                ? defense.TakenCoefficient : 1f;
            int damage = Mathf.RoundToInt(weaponDamage * timingMultiplier * takenCoefficient);
            target.HealthCompo.TakeDamage(damage, target.transform.position + Vector3.right);
            return true;
        }

        return owner.AttackCompo.TryAttack((target, applyHit) =>
            PlayTimedAttack(owner, target, appearance, stats.uiType, applyHit, success => timedHit = success), ExecuteAttack,
            (target, particles) =>
            {
                if (timedHit) StrengthenHitFeedback(target, particles);
            });
    }

    private static void StrengthenHitFeedback(BattleUnit target, ParticleSystem particles)
    {
        if (target != null)
        {
            if (!target.TryGetComponent(out BossHitShake shake))
                shake = target.gameObject.AddComponent<BossHitShake>();
            shake.StrengthenHit(TimedHitEffectMultiplier);
        }

        if (particles == null) return;
        var ring = particles.GetComponentInChildren<SpriteRenderer>();
        if (ring == null) return;
        ring.color = new Color(1f, 1f, 0f, ring.color.a);
        ring.transform.localScale *= TimedHitEffectMultiplier;
    }

    private static IEnumerator PlayTimedAttack(Player owner, BattleUnit target, PlayerAppearance appearance,
        UIType type, Func<bool> applyHit, Action<bool> setTimingResult)
    {
        if (!IsAttackActive(owner, target)) yield break;

        owner.TryGetComponent(out BattleTutorialView tutorial);
        if (tutorial != null && tutorial.HasTutorial)
        {
            yield return tutorial.PlayAttackLeadIn();
            if (!IsAttackActive(owner, target))
            {
                tutorial.CancelAttackTiming();
                yield break;
            }
        }

        if (appearance != null && appearance.isActiveAndEnabled) appearance.PlayCape();
        AttackMotionStarted?.Invoke(owner);
        int startFrame = Time.frameCount;
        double startedAt = Time.timeAsDouble;
        double lastPress = double.NegativeInfinity;
        float expectedWindup = MinimumWindup;
        bool hitResolved = false;
        bool impactQueued = false;
        bool practiceSucceeded = false;
        var weapon = appearance != null && appearance.isActiveAndEnabled ? appearance.Weapon : null;
        bool usesWeapon = weapon != null && weapon.isActiveAndEnabled;

        void SampleInput()
        {
            if (Time.timeScale > 0f && Time.frameCount > startFrame && Keyboard.current?.jKey.wasPressedThisFrame == true)
                lastPress = Time.timeAsDouble;
        }

        using (var ring = new AttackTimingRing(target.transform))
        {
            bool ResolveImpact()
            {
                if (hitResolved || !IsAttackActive(owner, target)) return false;
                hitResolved = true;
                SampleInput();
                ring.Draw(1f);
                setTimingResult(practiceSucceeded || Time.timeAsDouble - lastPress <= InputBuffer);
                return applyHit();
            }

            void ScheduleImpact(Action impact)
            {
                if (impactQueued) return;
                impactQueued = true;
                if (tutorial != null && tutorial.TryHoldAttackImpact(succeeded =>
                {
                    if (!succeeded) return;
                    practiceSucceeded = true;
                    impact();
                })) return;

                impact();
            }

            ring.Draw(0f);
            if (usesWeapon)
                weapon.PlayAttack(type, target.transform, ResolveImpact, MinimumWindup, windup => expectedWindup = windup,
                    ScheduleImpact);
            if (tutorial != null) tutorial.BeginAttackMotion(expectedWindup);

            while (!hitResolved && IsAttackActive(owner, target)
                && (tutorial?.IsHoldingAttackImpact == true
                    || (usesWeapon ? weapon != null && weapon.IsPlaying : !impactQueued)))
            {
                float elapsed = (float)(Time.timeAsDouble - startedAt);
                if (!usesWeapon && !impactQueued && elapsed >= MinimumWindup && Time.timeScale > 0f)
                {
                    ScheduleImpact(() => ResolveImpact());
                    if (hitResolved) break;
                }

                SampleInput();
                // The animation event closes the last gap, even if the frame lands after the estimate.
                ring.Draw(Mathf.Min(.98f, elapsed / expectedWindup));
                yield return null;
            }

            if (hitResolved) yield return null;
            else if (usesWeapon && weapon != null) weapon.CancelAttack();
        }

        if (tutorial != null) tutorial.CancelAttackTiming();
        while ((appearance != null && appearance.IsCapePlaying) || (weapon != null && weapon.IsPlaying) || Time.timeScale == 0f)
            yield return null;
    }

    private static bool IsAttackActive(Player owner, BattleUnit target) => owner != null && owner.isActiveAndEnabled &&
        owner.BattleUnit != null && owner.BattleUnit.IsAlive && target != null && target.IsAlive;
}
