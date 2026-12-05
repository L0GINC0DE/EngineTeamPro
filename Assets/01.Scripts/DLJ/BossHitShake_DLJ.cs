using _01.Scripts.TAE.Agents;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(HealthModule))]
public sealed class BossHitShake_DLJ : MonoBehaviour
{
    private const float Duration = 0.3f;
    private const float Strength = 0.12f;

    private HealthModule health;
    private Transform visual;
    private bool shaking;
    private double hitTime;
    private float hitMultiplier;
    private float restX;
    private float appliedX;

    private void Awake()
    {
        health = GetComponent<HealthModule>();
        var sprite = GetComponentInChildren<SpriteRenderer>();
        visual = sprite != null ? sprite.transform : transform;
    }

    private void OnEnable() => health.OnHitEvent.AddListener(Shake);

    private void Shake() => Shake(1f);

    internal void StrengthenHit(float multiplier)
    {
        if (isActiveAndEnabled) Shake(multiplier);
    }

    private void Shake(float multiplier)
    {
        if (visual == null) return;
        if (!shaking) restX = appliedX = visual.localPosition.x;
        shaking = true;
        hitTime = Time.unscaledTimeAsDouble;
        hitMultiplier = multiplier;
        ApplyOffset(Strength * hitMultiplier);
    }

    private void LateUpdate()
    {
        if (!shaking || visual == null) return;
        float progress = Mathf.Clamp01((float)((Time.unscaledTimeAsDouble - hitTime) / (Duration * hitMultiplier)));
        ApplyOffset(Strength * hitMultiplier * Mathf.Cos(progress * 4f * Mathf.PI) * (1f - progress));
        shaking = progress < 1f;
    }

    private void ApplyOffset(float offset)
    {
        Vector3 position = visual.localPosition;
        if (position.x != appliedX) restX = position.x;
        position.x = restX + offset;
        visual.localPosition = position;
        appliedX = position.x;
    }

    private void OnDisable()
    {
        health.OnHitEvent.RemoveListener(Shake);
        if (shaking && visual != null) ApplyOffset(0f);
        shaking = false;
    }
}
