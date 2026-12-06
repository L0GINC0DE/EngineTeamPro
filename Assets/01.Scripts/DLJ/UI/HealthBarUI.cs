using System;
using _01.Scripts.TAE.Agents;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class HealthBarUI : DisplayActionUI
{
    [Serializable]
    private struct ColorLayer
    {
        public Image image;
        public Sprite sprite;
    }

    [SerializeField] private HealthModule health;
    [SerializeField] private GameObject content;
    [SerializeField] private ColorLayer[] colorLayers = Array.Empty<ColorLayer>();

    private Slider healthSlider;

    protected override void Display() => Refresh();

    private void OnEnable()
    {
        healthSlider = content != null ? content.GetComponentInChildren<Slider>(true) : null;
        if (healthSlider == null) healthSlider = GetComponentInChildren<Slider>(true);
        if (health != null) health.OnHealthChanged += OnHealthChanged;
        Refresh();
    }

    private void OnDisable()
    {
        if (health != null) health.OnHealthChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(int previous, int next) => Refresh();

    internal void SetColor(bool showColor)
    {
        foreach (ColorLayer layer in colorLayers)
        {
            if (layer.image != null)
                layer.image.overrideSprite = showColor ? layer.sprite : null;
        }
    }

    public void Refresh()
    {
        if (content != null) content.SetActive(!IsDestroyed);
        if (health == null || healthSlider == null) return;

        healthSlider.minValue = 0f;
        healthSlider.maxValue = health.MaxHealth;
        healthSlider.SetValueWithoutNotify(health.CurrentHealth);
    }

    public override void SetDestroyed(bool destroyed)
    {
        base.SetDestroyed(destroyed);
        Refresh();
    }
}
