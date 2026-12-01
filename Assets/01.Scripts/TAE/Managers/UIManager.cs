using System;
using _01.Scripts.TAE.Combat;
using _01.Scripts.TAE.CoreLib;
using _01.Scripts.TAE.Players;
using _01.Scripts.TAE.Systems;
using _01.Scripts.TAE.UI;
using UnityEngine;
using UnityEngine.UI;

namespace _01.Scripts.TAE.Managers
{
    public class UIManager : MonoSingleton<UIManager>
    {
        [Serializable]
        private struct RunningUiOption
        {
            public UIType type;
            public SkillBase skill;
        }

        public Transform holderLayer;
        public DamageTMP damagePrefab;

        [SerializeField] private RunPlayer runningPlayer;
        [SerializeField] private RunningUiOption[] runningUiOptions = Array.Empty<RunningUiOption>();
        [SerializeField] private Image[] uiIcons = Array.Empty<Image>();
        [SerializeField] private Image[] chargePips = Array.Empty<Image>();

        private static readonly Color UnselectedIcon = new(0.68f, 0.72f, 0.78f, 0.72f);
        private static readonly Color EmptyCharge = new(0.28f, 0.34f, 0.41f);
        private static readonly Color FilledCharge = new(1f, 0.82f, 0.22f);
        private static readonly Color ChargingColor = new(0.43f, 0.82f, 1f);

        private void OnEnable()
        {
            if (runningPlayer == null) return;

            runningPlayer.WeaponCompo.CurrentWeapon.OnValueChanged += HandleWeaponChange;
            runningPlayer.InputCompo.OnPrevKeyPressed += SelectPrevious;
            runningPlayer.InputCompo.OnNextKeyPressed += SelectNext;
            runningPlayer.SkillCompo.OnChargeChanged += RefreshChargePips;
        }

        private void Start()
        {
            if (runningPlayer != null && runningUiOptions.Length > 0)
            {
                HandleWeaponChange(null, runningPlayer.WeaponCompo.CurrentWeapon.Value);
                RefreshChargePips();
            }
        }

        private void OnDisable()
        {
            if (runningPlayer == null) return;

            runningPlayer.WeaponCompo.CurrentWeapon.OnValueChanged -= HandleWeaponChange;
            runningPlayer.InputCompo.OnPrevKeyPressed -= SelectPrevious;
            runningPlayer.InputCompo.OnNextKeyPressed -= SelectNext;
            runningPlayer.SkillCompo.OnChargeChanged -= RefreshChargePips;
        }

        private void LateUpdate()
        {
            if (runningPlayer != null && runningPlayer.SkillCompo.IsCharging)
                RefreshChargePips();
        }

        private void SelectPrevious() => MoveSelection(-1);
        private void SelectNext() => MoveSelection(1);

        private void MoveSelection(int step)
        {
            if (!runningPlayer.SkillCompo.IsCharging)
                runningPlayer.WeaponCompo.SelectNextUnlocked(step);
        }

        private void HandleWeaponChange(UIWeapon previous, UIWeapon current)
        {
            SkillBase skill = null;
            for (int i = 0; i < runningUiOptions.Length; i++)
            {
                var option = runningUiOptions[i];
                bool selected = current != null && current.UIData.uiType == option.type;
                if (selected) skill = option.skill;

                if (i >= uiIcons.Length || uiIcons[i] == null) continue;

                Image icon = uiIcons[i];
                icon.gameObject.SetActive(runningPlayer.WeaponCompo.IsUnlocked(option.type));
                icon.color = selected ? Color.white : UnselectedIcon;
            }

            runningPlayer.SkillCompo.SetSelectedSkill(skill);
        }

        private void RefreshChargePips()
        {
            if (runningPlayer == null) return;

            var skills = runningPlayer.SkillCompo;
            bool isCharging = skills.IsCharging;
            float fill = isCharging ? skills.ChargeProgress * chargePips.Length : skills.ParryCharge;
            Color targetColor = isCharging ? ChargingColor : FilledCharge;

            for (int i = 0; i < chargePips.Length; i++)
            {
                if (chargePips[i] != null)
                    chargePips[i].color = Color.Lerp(EmptyCharge, targetColor, Mathf.Clamp01(fill - i));
            }
        }

        public void ShowDamageTMP(Transform target, int damage)
        {
            var damageText = PoolManager.Instance.Pop(damagePrefab.Item.ItemName) as DamageTMP;
            damageText?.Initialize(holderLayer, target.position, damage.ToString(), Color.yellow);
        }
    }
}
