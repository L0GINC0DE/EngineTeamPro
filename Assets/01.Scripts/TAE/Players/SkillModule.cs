using System;
using _01.Scripts.TAE.Combat;
using UnityEngine;

namespace _01.Scripts.TAE.Players
{
    public sealed class SkillModule : MonoBehaviour
    {
        private const int MaxCharge = 3;
        private const float FullChargeSeconds = 1.2f;

        public event Action<bool> OnStateChanged;
        public event Action OnChargeChanged;

        [field: SerializeField] public int ParryCharge { get; private set; }

        private SkillBase selectedSkill;
        private SkillBase chargingSkill;
        private float chargeStartedAt;

        private SkillBase followUpSkill;
        private float followUpPower;
        private int followUpLeft;
        private float followUpEndsAt;

        private Action onStopSustained;

        public bool IsLocked { get; private set; }

        public void SetLocked(bool locked)
        {
            if (IsLocked == locked) return;

            IsLocked = locked;
            if (!locked) return;

            if (IsSustaining) ParryCharge = MaxCharge;
            ClearTransientState();
        }

        public bool IsCharging => chargingSkill != null;
        public bool IsReady => ParryCharge == MaxCharge && !IsLocked && selectedSkill != null;
        public bool IsSustaining => onStopSustained != null;
        public bool IsUsingSkill => IsCharging || IsSustaining;
        public float ChargeProgress => IsCharging
            ? Mathf.Clamp01((Time.time - chargeStartedAt) / FullChargeSeconds)
            : 0f;

        public void SetSelectedSkill(SkillBase skill) => selectedSkill = skill;

        public void AddParryCharge()
        {
            int next = Mathf.Min(ParryCharge + 1, MaxCharge);
            if (next == ParryCharge) return;

            ParryCharge = next;
            OnChargeChanged?.Invoke();
        }

        public void BeginSustainedSkill(Action stopCallback)
        {
            onStopSustained = stopCallback;
            OnStateChanged?.Invoke(IsUsingSkill);
        }

        public void EndSustainedSkill(Action stopCallback)
        {
            if (onStopSustained != stopCallback) return;

            onStopSustained = null;
            OnStateChanged?.Invoke(IsUsingSkill);
        }

        public void ClearTransientState()
        {
            chargingSkill = null;
            followUpSkill = null;
            followUpLeft = 0;
            StopSustained();
            OnStateChanged?.Invoke(false);
            OnChargeChanged?.Invoke();
        }

        public void OnSkillPressed(RunPlayer player)
        {
            if (IsLocked || player.HealthCompo.IsDead || IsCharging) return;

            if (IsSustaining)
            {
                StopSustained();
                OnStateChanged?.Invoke(IsUsingSkill);
                return;
            }

            if (selectedSkill == null) return;

            if (TryUseFollowUp(player)) return;

            if (ParryCharge == MaxCharge)
            {
                chargingSkill = selectedSkill;
                chargeStartedAt = Time.time;
                OnStateChanged?.Invoke(true);
                OnChargeChanged?.Invoke();
            }
        }

        public void OnSkillReleased(RunPlayer player)
        {
            if (IsLocked || player.HealthCompo.IsDead || !IsCharging) return;

            SkillBase skill = chargingSkill;
            float power = ChargeProgress;
            chargingSkill = null;

            if (skill.TryActivate(player, power))
            {
                ParryCharge = 0;
                SetFollowUp(skill, power);
            }

            OnStateChanged?.Invoke(IsUsingSkill);
            OnChargeChanged?.Invoke();
        }

        private bool TryUseFollowUp(RunPlayer player)
        {
            if (followUpSkill != selectedSkill || followUpLeft <= 0 || Time.time > followUpEndsAt)
                return false;

            if (followUpSkill.TryActivate(player, followUpPower))
            {
                followUpLeft--;
                if (followUpLeft <= 0) followUpSkill = null;
            }
            return true;
        }

        private void SetFollowUp(SkillBase skill, float power)
        {
            if (!skill.HasFollowUp)
            {
                followUpSkill = null;
                followUpLeft = 0;
                return;
            }

            followUpSkill = skill;
            followUpPower = power;
            followUpLeft = skill.FollowUpUses;
            followUpEndsAt = Time.time + skill.FollowUpWindow;
        }

        private void StopSustained()
        {
            Action stop = onStopSustained;
            onStopSustained = null;
            stop?.Invoke();
        }
    }
}
