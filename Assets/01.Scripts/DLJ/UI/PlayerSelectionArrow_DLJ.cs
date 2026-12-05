using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class PlayerSelectionArrow_DLJ : Graphic
{
    private const float ArrowSize = 9f;
    private const float Spacing = 34f;
    private const float CycleSeconds = .55f;
    private static readonly Color Outline = new(0.08f, 0.07f, 0.12f, 0.95f);

    private SpriteRenderer body;
    private RectTransform source;
    private Camera uiCamera;
    private Camera worldCamera;
    private Vector2 start;
    private Vector2 end;
    private float phase = .5f;

    internal static PlayerSelectionArrow_DLJ Create(PlayableUI ui, SpriteRenderer body)
    {
        if (body == null || ui.transform is not RectTransform source) return null;
        Canvas canvas = ui.GetComponentInParent<Canvas>()?.rootCanvas;
        if (canvas == null) return null;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Camera worldCamera = uiCamera != null ? uiCamera : Camera.main;
        if (worldCamera == null) return null;

        var graphic = ui.GetComponent<Selectable>()?.targetGraphic ?? ui.GetComponent<Graphic>();
        Color tint = graphic != null ? graphic.color : Color.white;
        Color arrowColor = ui.UISo != null ? ui.UISo.selectionArrowColor * tint : tint;
        arrowColor.a = 1f;

        var go = new GameObject("Player Selection Arrow (DLJ)", typeof(RectTransform));
        go.layer = canvas.gameObject.layer;
        go.transform.SetParent(canvas.transform, false);
        var arrow = go.AddComponent<PlayerSelectionArrow_DLJ>();
        arrow.raycastTarget = false;
        arrow.color = arrowColor;
        arrow.body = body;
        arrow.source = source;
        arrow.uiCamera = uiCamera;
        arrow.worldCamera = worldCamera;
        arrow.rectTransform.anchorMin = Vector2.zero;
        arrow.rectTransform.anchorMax = Vector2.one;
        arrow.rectTransform.offsetMin = arrow.rectTransform.offsetMax = Vector2.zero;
        arrow.LateUpdate();
        return arrow;
    }

    private void LateUpdate()
    {
        Vector2 from = Vector2.zero;
        Vector2 to = Vector2.zero;
        if (source != null && body != null && body.sprite != null && worldCamera != null)
        {
            Vector3 bodyScreen = worldCamera.WorldToScreenPoint(body.bounds.center);
            if (bodyScreen.z > 0f)
            {
                Vector2 min = ToLocal(RectTransformUtility.WorldToScreenPoint(uiCamera, source.TransformPoint(source.rect.min)));
                Vector2 max = ToLocal(RectTransformUtility.WorldToScreenPoint(uiCamera, source.TransformPoint(source.rect.max)));
                Vector2 center = (min + max) * .5f;
                Vector2 bodyCenter = ToLocal(bodyScreen);
                Vector2 direction = (bodyCenter - center).normalized;
                Vector2 size = max - min;
                float edge = Mathf.Min(Mathf.Abs(size.x) * .5f / Mathf.Max(.001f, Mathf.Abs(direction.x)),
                    Mathf.Abs(size.y) * .5f / Mathf.Max(.001f, Mathf.Abs(direction.y)));
                if (Vector2.Distance(center, bodyCenter) > edge + ArrowSize * 4f)
                {
                    from = center + direction * (edge + ArrowSize * 2f);
                    to = bodyCenter - direction * (ArrowSize * 2f);
                }
            }
        }

        if (from == to && start == end) return;
        start = from;
        end = to;
        phase = Mathf.Repeat(phase + Time.unscaledDeltaTime / CycleSeconds, 1f);
        SetVerticesDirty();
    }

    private Vector2 ToLocal(Vector2 screenPoint)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, uiCamera, out Vector2 point);
        return point;
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        if (start == end) return;

        Vector2 delta = end - start;
        Vector2 direction = delta.normalized;
        Vector2 side = new(-direction.y, direction.x);
        int count = Mathf.Clamp(Mathf.FloorToInt(delta.magnitude / Spacing) + 1, 1, 32);
        for (int i = 0; i < count; i++)
        {
            float position = i + phase;
            Vector2 point = Vector2.Lerp(start, end, position / count);
            float opacity = Mathf.Clamp01(2f * Mathf.Min(position, count - position));
            Color outline = Outline;
            outline.a *= opacity;
            Color tint = color;
            tint.a *= opacity;
            AddChevron(vertices, point, direction, side, ArrowSize + 2f, 11f, outline);
            AddChevron(vertices, point, direction, side, ArrowSize, 7f, tint);
        }
    }

    private static void AddChevron(VertexHelper mesh, Vector2 point, Vector2 direction, Vector2 side, float size,
        float thickness, Color32 tint)
    {
        int first = mesh.currentVertCount;
        Vector2 front = point + direction * size;
        Vector2 back = point - direction * size;
        mesh.AddVert(back + side * size, tint, Vector2.zero);
        mesh.AddVert(front, tint, Vector2.zero);
        mesh.AddVert(back - side * size, tint, Vector2.zero);
        mesh.AddVert(back - side * (size - thickness), tint, Vector2.zero);
        mesh.AddVert(front - direction * thickness, tint, Vector2.zero);
        mesh.AddVert(back + side * (size - thickness), tint, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 4);
        mesh.AddTriangle(first, first + 4, first + 5);
        mesh.AddTriangle(first + 1, first + 2, first + 3);
        mesh.AddTriangle(first + 1, first + 3, first + 4);
    }
}
