using System;
using UnityEngine;

internal sealed class AttackTimingRing_DLJ : IDisposable
{
    private const int SegmentCount = 64;
    private const float LineWidth = .045f;
    private static Material material;

    private readonly Transform target;
    private readonly SpriteRenderer visual;
    private readonly LineRenderer line;

    internal AttackTimingRing_DLJ(Transform target)
    {
        this.target = target;
        visual = target.GetComponentInChildren<SpriteRenderer>();
        var ring = new GameObject("Attack Timing Ring (DLJ)", typeof(LineRenderer));
        ring.transform.SetParent(target, false);
        ring.layer = visual != null ? visual.gameObject.layer : target.gameObject.layer;

        line = ring.GetComponent<LineRenderer>();
        line.sharedMaterial = GetMaterial();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = SegmentCount;
        line.startWidth = line.endWidth = LineWidth;
        line.startColor = line.endColor = Color.white;
        if (visual != null)
        {
            line.sortingLayerID = visual.sortingLayerID;
            line.sortingOrder = visual.sortingOrder + 1;
        }
    }

    internal void Draw(float progress)
    {
        Vector3 center = target.position;
        float targetRadius = .4f;
        if (visual != null && visual.sprite != null)
        {
            Bounds bounds = visual.bounds;
            center = bounds.center;
            targetRadius = Mathf.Max(.1f, Mathf.Max(bounds.extents.x, bounds.extents.y));
        }

        float initialRadius = targetRadius + Mathf.Max(.65f, targetRadius * .5f);
        float radius = initialRadius * (1f - Mathf.Clamp01(progress));
        for (int i = 0; i < SegmentCount; i++)
        {
            float angle = 2f * Mathf.PI * i / SegmentCount;
            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            line.SetPosition(i, center + direction * radius);
        }
    }

    public void Dispose()
    {
        if (line == null) return;
        line.enabled = false;
        UnityEngine.Object.Destroy(line.gameObject);
    }

    private static Material GetMaterial()
    {
        if (material != null) return material;

        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null) material = new Material(shader);
        return material;
    }
}
