using System;
using _01.Scripts.TAE.Combat;
using _01.Scripts.TAE.Combat.Patterns;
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
        [SerializeField] private Image[] chargePips = Array.Empty<Image>();

        private static readonly Color EmptyCharge = new(0.28f, 0.34f, 0.41f);
        private static readonly Color FilledCharge = new(1f, 0.82f, 0.22f);
        private static readonly Color ChargingColor = new(0.43f, 0.82f, 1f);
        private Text skillHint;
        private Text timerLabel;
        private Text healthLabel;
        private Text temporaryHealthLabel;
        private PatternManager patterns;
        private UIType? displayedType;
        private int displayedTime = -1;
        private int displayedHealth = -1;
        private int displayedTemporary = -1;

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
                CreateRunningHud();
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
            if (runningPlayer != null)
            {
                RefreshChargePips();
                RefreshRunningStatus();
            }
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
            foreach (var option in runningUiOptions)
            {
                if (current == null || current.UIData.uiType != option.type) continue;

                skill = option.skill;
                break;
            }

            runningPlayer.SkillCompo.SetSelectedSkill(skill);
            RefreshChargePips();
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

            if (skillHint == null) return;
            var weapon = runningPlayer.WeaponCompo.CurrentWeapon.Value;
            UIType? type = weapon?.UIData.uiType;
            skillHint.color = skills.IsLocked ? EmptyCharge : skills.IsReady ? ChargingColor : Color.white;
            if (displayedType == type && skillHint.text.Length > 0) return;
            displayedType = type;
            string name = weapon == null ? "NO SKILL" : weapon.UIData.uiType switch
            {
                global::UIType.HealthBar => "COMPRESS",
                global::UIType.Setting => "TELEPORT",
                global::UIType.Attack => "CLEAR",
                global::UIType.Defend => "SHIELD",
                global::UIType.Act => "SHOCKWAVE",
                global::UIType.TextBar => "HAMMER",
                global::UIType.Heal => "HEAL",
                _ => "SKILL"
            };
            skillHint.text = name;
        }

        private void RefreshRunningStatus()
        {
            if (healthLabel == null) return;
            var health = runningPlayer.HealthCompo;
            if (displayedHealth != health.CurrentHealth)
            {
                displayedHealth = health.CurrentHealth;
                healthLabel.text = health.MaxHealth <= 5
                    ? new string('♥', displayedHealth) + new string('♡', Mathf.Max(0, health.MaxHealth - displayedHealth))
                    : $"{displayedHealth} / {health.MaxHealth}";
            }

            int temporary = Mathf.CeilToInt(health.TemporaryHealth * 10f);
            if (displayedTemporary != temporary)
            {
                displayedTemporary = temporary;
                temporaryHealthLabel.text = temporary > 0 ? $"+{temporary / 10f:0.0}" : string.Empty;
            }

            if (patterns == null || float.IsPositiveInfinity(patterns.RemainingSeconds)) return;
            int tenths = Mathf.CeilToInt(patterns.RemainingSeconds * 10f);
            if (displayedTime == tenths) return;
            displayedTime = tenths;
            timerLabel.text = $"{tenths / 10f:0.0}";
        }

        private void CreateRunningHud()
        {
            var hud = new GameObject("Running Skill HUD", typeof(Canvas), typeof(CanvasScaler));
            hud.transform.SetParent(transform, false);
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            patterns = FindFirstObjectByType<PatternManager>();
            timerLabel = CreateLabel(hud.transform, "Time remaining", new Vector2(0f, 1f), new Vector2(82f, -32f),
                new Vector2(120f, 36f), 25, TextAnchor.MiddleLeft);
            timerLabel.color = ChargingColor;
            healthLabel = CreateLabel(hud.transform, "Health", Vector2.one, new Vector2(-103f, -32f),
                new Vector2(158f, 36f), 25, TextAnchor.MiddleRight);
            healthLabel.color = new Color(1f, 0.27f, 0.36f);
            temporaryHealthLabel = CreateLabel(hud.transform, "Temporary health", Vector2.one, new Vector2(-75f, -57f),
                new Vector2(102f, 23f), 15, TextAnchor.MiddleRight);
            temporaryHealthLabel.color = ChargingColor;

            var panel = new GameObject("Skill panel", typeof(Image)).GetComponent<Image>();
            panel.rectTransform.SetParent(hud.transform, false);
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            panel.rectTransform.anchoredPosition = new Vector2(0f, 28f);
            panel.rectTransform.sizeDelta = new Vector2(192f, 32f);
            panel.color = new Color(0.035f, 0.05f, 0.08f, 0.86f);
            panel.raycastTarget = false;

            skillHint = CreateLabel(panel.transform, "Current skill", new Vector2(0.5f, 0.5f),
                new Vector2(-24f, 0f), new Vector2(126f, 24f), 16, TextAnchor.MiddleCenter);

            if (chargePips.Length > 0) return;
            chargePips = new Image[3];
            for (int i = 0; i < chargePips.Length; i++)
            {
                Image pip = new GameObject("Charge pip", typeof(Image)).GetComponent<Image>();
                pip.rectTransform.SetParent(panel.transform, false);
                pip.rectTransform.sizeDelta = new Vector2(8f, 8f);
                pip.rectTransform.anchoredPosition = new Vector2(41f + i * 13f, 0f);
                pip.raycastTarget = false;
                chargePips[i] = pip;
            }
        }

        private static Text CreateLabel(Transform parent, string name, Vector2 anchor, Vector2 position,
            Vector2 size, int fontSize, TextAnchor alignment)
        {
            var label = new GameObject(name, typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = anchor;
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = size;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        public void ShowDamageTMP(Transform target, int damage)
        {
            var damageText = PoolManager.Instance.Pop(damagePrefab.Item.ItemName) as DamageTMP;
            damageText?.Initialize(holderLayer, target.position, damage.ToString(), Color.yellow);
        }
    }
}
