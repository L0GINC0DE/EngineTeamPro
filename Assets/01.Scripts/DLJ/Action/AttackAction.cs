using System;
using System.Collections;
using _01.Scripts.TAE;
using UnityEngine;
using UnityEngine.InputSystem;

public class AttackAction : IPlayerAction
{
    private const float AttackTimingWindow = 0.12f;
    private const float TimedHitEffectMultiplier = 1.5f;

    public bool PlayAction(Player owner, PlayableUI playerUI, PlayableUI weaponUI)
    {
        if (owner == null || !owner.CanAct || owner.AttackCompo == null) return false;
        PlayableUISO stats = weaponUI != null ? weaponUI.UISo : null;
        if (stats == null) return false;

        var appearance = owner.GetComponentInChildren<PlayerAppearance>();
        int weaponDamage = weaponUI.Attack;
        float successfulTimingMultiplier = stats.attackTimingMultiplier;
        int attackStartFrame = Time.frameCount;
        float lastTimingPress = float.NegativeInfinity;
        bool timedHit = false;

        void SampleTimingInput()
        {
            if (Time.frameCount > attackStartFrame && Time.timeScale > 0f &&
                Keyboard.current?.jKey.wasPressedThisFrame == true)
                lastTimingPress = Time.time;
        }

        bool ExecuteAttack(BattleUnit target)
        {
            SampleTimingInput();
            timedHit = Time.time - lastTimingPress <= AttackTimingWindow;
            float timingMultiplier = timedHit ? successfulTimingMultiplier : 1f;
            float takenCoefficient = target.TryGetComponent(out KTH_DefenseStats defense)
                ? defense.TakenCoefficient : 1f;
            int damage = Mathf.RoundToInt(weaponDamage * timingMultiplier * takenCoefficient);
            target.HealthCompo.TakeDamage(damage, target.transform.position + Vector3.right);
            return true;
        }

        return owner.AttackCompo.TryAttack((target, applyHit) =>
            PlayAnimation(appearance, stats.uiType, target.transform, applyHit, SampleTimingInput), ExecuteAttack,
            (target, particles) =>
            {
                if (timedHit) StrengthenHitFeedback(target, particles);
            });
    }

    private static void StrengthenHitFeedback(BattleUnit target, ParticleSystem particles)
    {
        if (target != null)
        {
            if (!target.TryGetComponent(out BossHitShake_DLJ shake))
                shake = target.gameObject.AddComponent<BossHitShake_DLJ>();
            shake.StrengthenHit(TimedHitEffectMultiplier);
        }

        if (particles == null) return;
        var ring = particles.GetComponentInChildren<SpriteRenderer>();
        if (ring == null) return;
        ring.color = new Color(1f, 1f, 0f, ring.color.a);
        ring.transform.localScale *= TimedHitEffectMultiplier;
    }

    public static IEnumerator PlayAnimation(PlayerAppearance appearance, UIType? type, Transform target,
        Func<bool> applyHit, Action sampleTimingInput = null)
    {
        if (appearance == null || !appearance.isActiveAndEnabled) return null;
        bool capeStarted = appearance.PlayCape();
        var weapon = appearance.Weapon;
        if (weapon != null)
            weapon.PlayAttack(type, target, applyHit, capeStarted);
        else if (capeStarted && type.HasValue)
            return FinishUnarmed(appearance, applyHit, sampleTimingInput);
        else
            applyHit?.Invoke();

        return new WaitUntil(() =>
        {
            sampleTimingInput?.Invoke();
            return (appearance == null || !appearance.IsCapePlaying) &&
                (weapon == null || !weapon.IsPlaying) && Time.timeScale > 0f;
        });
    }

    private static IEnumerator FinishUnarmed(PlayerAppearance appearance, Func<bool> applyHit, Action sampleTimingInput)
    {
        float hitTime = Time.time + PlayerWeaponAnimation.AttackDelay;
        while (Time.time < hitTime)
        {
            sampleTimingInput?.Invoke();
            yield return null;
        }
        if (appearance != null && appearance.IsCapePlaying) applyHit?.Invoke();
        while ((appearance != null && appearance.IsCapePlaying) || Time.timeScale == 0f) yield return null;
    }
}
