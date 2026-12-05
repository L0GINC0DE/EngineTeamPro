using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

internal static class PlayerTurnUIEntrance_DLJ
{
    private const float Duration = .75f;
    private const float Stagger = .4f;
    private const float OffscreenMargin = 16f;

    internal static Sequence Play(RectTransform viewport, PlayableUI[] equipment, Action onFinished)
    {
        var entries = new List<(RectTransform rect, RectTransform frame, Vector2 center)>();
        foreach (PlayableUI ui in equipment)
        {
            if (ui == null || !ui.isActiveAndEnabled || ui.UISo == null || ui.transform is not RectTransform rect)
                continue;

            var frame = (ui as TextBarUI)?.EntranceFrame;
            Vector2 center = viewport.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            entries.Add((rect, frame, center));
        }

        if (entries.Count == 0) return null;

        entries.Sort((a, b) =>
        {
            int byHeight = b.center.y.CompareTo(a.center.y);
            return byHeight != 0 ? byHeight : b.center.x.CompareTo(a.center.x);
        });

        var positions = new List<(RectTransform rect, Vector2 destination)>();
        var corners = new Vector3[4];
        var sequence = DOTween.Sequence().SetAutoKill(true).SetUpdate(UpdateType.Late, true);
        for (int i = 0; i < entries.Count; i++)
        {
            var (rect, frame, _) = entries[i];
            bool hasFrame = frame != null && frame.gameObject.activeInHierarchy;
            float rightmost = RightEdge(rect);
            if (hasFrame) rightmost = Mathf.Max(rightmost, RightEdge(frame));

            float distance = Mathf.Max(0f, rightmost - viewport.rect.xMin) + OffscreenMargin;
            Vector3 worldOffset = viewport.TransformVector(Vector3.left * distance);
            InsertMovement(rect, worldOffset, i * Stagger);
            if (hasFrame) InsertMovement(frame, worldOffset, i * Stagger);
        }

        return sequence.OnKill(() =>
        {
            foreach (var (rect, destination) in positions)
                if (rect != null) rect.anchoredPosition = destination;
            onFinished();
        });

        float RightEdge(RectTransform rect)
        {
            rect.GetWorldCorners(corners);
            float rightmost = float.NegativeInfinity;
            foreach (Vector3 corner in corners)
                rightmost = Mathf.Max(rightmost, viewport.InverseTransformPoint(corner).x);
            return rightmost;
        }

        void InsertMovement(RectTransform rect, Vector3 worldOffset, float startTime)
        {
            Vector2 destination = rect.anchoredPosition;
            positions.Add((rect, destination));
            rect.anchoredPosition = destination + (Vector2)rect.parent.InverseTransformVector(worldOffset);
            sequence.Insert(startTime, rect.DOAnchorPos(destination, Duration).SetEase(Ease.OutCirc));
        }
    }
}
