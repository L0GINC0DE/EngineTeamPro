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
    private float restX;
    private float appliedX;

    private void Awake()
    {
        health = GetComponent<HealthModule>();
        var sprite = GetComponentInChildren<SpriteRenderer>();
        visual = sprite != null ? sprite.transform : transform;
    }

    private void OnEnable() => health.OnHitEvent.AddListener(Shake);

    private void Shake()
    {
        if (visual == null) return;
        if (!shaking) restX = appliedX = visual.localPosition.x;
        shaking = true;
        hitTime = Time.unscaledTimeAsDouble;
        ApplyOffset(Strength);
    }

    private void LateUpdate()
    {
        if (!shaking || visual == null) return;
        float progress = Mathf.Clamp01((float)((Time.unscaledTimeAsDouble - hitTime) / Duration));
        ApplyOffset(Strength * Mathf.Cos(progress * 4f * Mathf.PI) * (1f - progress));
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
