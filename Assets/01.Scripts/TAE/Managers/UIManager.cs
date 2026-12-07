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
        public Transform holderLayer;
        public DamageTMP damagePrefab;

        [SerializeField] private RunPlayer runningPlayer;
        [SerializeField] private Font hudFont;
        private static readonly Color StatusColor = new(0.43f, 0.82f, 1f);
        private Text timerLabel;
        private Text healthLabel;
        private Text temporaryHealthLabel;
        private PatternManager patterns;
        private int displayedTime = -1;
        private int displayedHealth = -1;
        private int displayedTemporary = -1;

        private void Start()
        {
            if (runningPlayer != null) CreateRunningHud();
        }

        private void LateUpdate() => RefreshRunningStatus();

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
            var hud = new GameObject("Running HUD", typeof(Canvas), typeof(CanvasScaler));
            hud.transform.SetParent(transform, false);
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            patterns = FindFirstObjectByType<PatternManager>();
            timerLabel = CreateLabel(hud.transform, hudFont, "Time remaining", new Vector2(0f, 1f), new Vector2(82f, -32f),
                new Vector2(120f, 36f), 25, TextAnchor.MiddleLeft);
            timerLabel.color = StatusColor;
            healthLabel = CreateLabel(hud.transform, hudFont, "Health", Vector2.one, new Vector2(-103f, -32f),
                new Vector2(158f, 36f), 25, TextAnchor.MiddleRight);
            healthLabel.color = new Color(1f, 0.27f, 0.36f);
            temporaryHealthLabel = CreateLabel(hud.transform, hudFont, "Temporary health", Vector2.one, new Vector2(-75f, -57f),
                new Vector2(102f, 23f), 15, TextAnchor.MiddleRight);
            temporaryHealthLabel.color = StatusColor;

        }

        private static Text CreateLabel(Transform parent, Font font, string name, Vector2 anchor, Vector2 position,
            Vector2 size, int fontSize, TextAnchor alignment)
        {
            var label = new GameObject(name, typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = anchor;
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = size;
            label.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
