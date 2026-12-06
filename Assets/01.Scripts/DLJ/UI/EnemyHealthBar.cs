using _01.Scripts.TAE.Agents;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public sealed class EnemyHealthBar : MonoBehaviour
{
    [SerializeField] private Slider slider;

    private HealthModule health;
    private CanvasGroup visibility;
    private RectTransform damageTrail;
    private float drainAt;
    private float hideAt;

    private void Awake()
    {
        visibility = GetComponent<CanvasGroup>();

        RectTransform fill = slider.fillRect;
        fill.GetComponent<Image>().color = new Color32(219, 82, 85, 255);

        var trail = new GameObject("Damage Trail", typeof(RectTransform), typeof(Image));
        trail.layer = fill.gameObject.layer;
        damageTrail = (RectTransform)trail.transform;
        damageTrail.SetParent(fill.parent, false);
        damageTrail.SetSiblingIndex(fill.GetSiblingIndex());
        damageTrail.offsetMin = Vector2.zero;
        damageTrail.offsetMax = Vector2.zero;
        trail.GetComponent<Image>().raycastTarget = false;
    }

    public void Bind(HealthModule target)
    {
        Unsubscribe();
        health = target;
        visibility.alpha = 0f;
        RefreshHealth(health.CurrentHealth, health.CurrentHealth);
        health.OnHealthChanged += RefreshHealth;
        health.OnHitEvent.AddListener(Show);
    }

    private void OnDestroy() => Unsubscribe();

    private void Unsubscribe()
    {
        if (health == null) return;
        health.OnHealthChanged -= RefreshHealth;
        health.OnHitEvent.RemoveListener(Show);
    }

    private void RefreshHealth(int previous, int current)
    {
        slider.maxValue = health.MaxHealth;
        slider.SetValueWithoutNotify(current);

        float start = slider.normalizedValue;
        float beforeHit = Mathf.Clamp01(previous / (float)health.MaxHealth);
        float end = visibility.alpha > 0f ? Mathf.Max(damageTrail.anchorMax.x, beforeHit) : beforeHit;
        SetTrail(start, Mathf.Max(start, end));
    }

    private void Show()
    {
        visibility.alpha = 1f;
        drainAt = Time.unscaledTime + 0.18f;
        hideAt = 0f;
    }

    private void Update()
    {
        if (visibility.alpha == 0f || Time.unscaledTime < drainAt) return;

        float start = slider.normalizedValue;
        float end = Mathf.MoveTowards(damageTrail.anchorMax.x, start, 1.6f * Time.unscaledDeltaTime);
        SetTrail(start, end);
        if (end > start) return;

        if (hideAt == 0f) hideAt = Time.unscaledTime + 1f;
        if (Time.unscaledTime >= hideAt)
            visibility.alpha = Mathf.MoveTowards(visibility.alpha, 0f, Time.unscaledDeltaTime / 0.25f);
    }

    private void SetTrail(float start, float end)
    {
        damageTrail.anchorMin = new Vector2(start, 0f);
        damageTrail.anchorMax = new Vector2(end, 1f);
        damageTrail.gameObject.SetActive(end > start);
    }
}
