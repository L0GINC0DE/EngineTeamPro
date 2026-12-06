using System;
using UnityEngine;
using UnityEngine.Events;

namespace _01.Scripts.TAE.Agents
{
    public class HealthModule : MonoBehaviour
    {
        private const float TemporaryHealthLimit = 5f;
        private const float TemporaryHealthDecay = 0.55f;
        private const float ShieldInvulnerabilitySeconds = 1f;

        public UnityEvent OnHitEvent = new();
        public delegate void HealthChanged(int prev, int next);

        public event Action OnDead;
        public event HealthChanged OnHealthChanged;
        internal Func<int, int> ModifyIncomingDamage { get; set; }

        [SerializeField, Min(0f)] private float runningHitInvulnerabilitySeconds = 1f;
        [SerializeField] private int maxHealth = 50;
        [SerializeField] private int currentHealth;
        [SerializeField] private KTH_HitEffectSO hitEffect;

        [field: SerializeField] public float TemporaryHealth { get; private set; }
        [field: SerializeField] public bool HasReturnedShield { get; private set; }

        private bool initialized;
        private float partialDamage;
        private float runningInvulnerableUntil;

        public int MaxHealth => maxHealth;
        public int CurrentHealth
        {
            get
            {
                if (!initialized) ResetHealth();
                return currentHealth;
            }
        }
        public bool IsDead => CurrentHealth <= 0;

        private void Awake()
        {
            if (!initialized) ResetHealth();
        }

        public void ResetHealth()
        {
            TemporaryHealth = 0f;
            HasReturnedShield = false;
            partialDamage = 0f;
            runningInvulnerableUntil = 0f;
            maxHealth = Mathf.Max(1, maxHealth);
            initialized = true;
            SetHealth(maxHealth);
        }

        public void RestoreCheckpointHealth(int maximum, int remaining)
        {
            maxHealth = Mathf.Max(1, maximum);
            initialized = true;
            SetHealth(remaining);
        }

        public void TickTemporaryHealth(float deltaTime)
            => TemporaryHealth = Mathf.MoveTowards(TemporaryHealth, 0f, TemporaryHealthDecay * deltaTime);

        public void GrantReturnedShield() => HasReturnedShield = true;

        public bool TryApplyRunningDamage(int damage, Vector3 hitFrom)
        {
            if (damage <= 0 || IsDead || Time.time < runningInvulnerableUntil)
                return false;

            if (HasReturnedShield)
            {
                HasReturnedShield = false;
                runningInvulnerableUntil = Time.time + ShieldInvulnerabilitySeconds;
                return false;
            }

            runningInvulnerableUntil = Time.time + runningHitInvulnerabilitySeconds;
            float absorbed = Mathf.Min(TemporaryHealth, damage);
            TemporaryHealth -= absorbed;
            partialDamage += damage - absorbed;

            int wholeDamage = Mathf.FloorToInt(partialDamage);
            partialDamage -= wholeDamage;
            TakeDamage(wholeDamage, hitFrom);
            return true;
        }

        public bool Recover(int healing, float temporaryHealth)
        {
            if (IsDead) return false;

            int missing = MaxHealth - CurrentHealth;
            float overflow = Mathf.Max(0f, healing - missing - partialDamage);
            Heal(healing);
            if (healing > missing) partialDamage = 0f;

            TemporaryHealth = Mathf.Min(TemporaryHealthLimit, TemporaryHealth + temporaryHealth + overflow);
            return true;
        }

        public void Heal(int amount)
        {
            if (amount > 0 && !IsDead)
                SetHealth(currentHealth + Mathf.Min(amount, maxHealth - currentHealth));
        }

        public void TakeDamage(int damage)
        {
            if (TryGetComponent(out KTH_DefenseStats defense))
                damage = Mathf.RoundToInt(damage * defense.TakenCoefficient);

            TakeDamage(damage, transform.position + Vector3.right);
        }

        public void TakeDamage(int damage, Vector3 hitFrom)
        {
            if (damage <= 0 || IsDead) return;

            damage = ModifyIncomingDamage?.Invoke(damage) ?? damage;
            if (damage <= 0) return;

            int previous = currentHealth;
            SetHealth(currentHealth - damage, true);

            if (currentHealth != previous && hitEffect != null && KTH_DamageEffectManager.instance != null)
                KTH_DamageEffectManager.instance.PlayHit(hitEffect, transform, hitFrom);
        }

        public void SetMaxHealth(int value)
        {
            float ratio = CurrentHealth / (float)maxHealth;
            maxHealth = Mathf.Max(1, value);
            SetHealth(currentHealth > 0 ? Mathf.Max(1, Mathf.RoundToInt(maxHealth * ratio)) : 0);
        }

        private void SetHealth(int value, bool isHit = false)
        {
            int previous = currentHealth;
            int next = Mathf.Clamp(value, 0, maxHealth);
            if (previous == next) return;

            currentHealth = next;
            OnHealthChanged?.Invoke(previous, next);
            if (isHit) OnHitEvent?.Invoke();
            if (previous > 0 && next == 0) OnDead?.Invoke();
        }
    }
}
