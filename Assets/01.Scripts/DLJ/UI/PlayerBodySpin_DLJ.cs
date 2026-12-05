using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal sealed class PlayerBodySpin_DLJ
{
    private const float Duration = .46f;
    private const float UIVanish = .41f;
    private const float PlayerAppear = .59f;
    private const float StreakStart = .58f;
    private const float PlayerHopHeight = .10f;
    private static Sprite[] spinSprites;
    private Tween tween;
    private PlayableUI spinningUI;
    private float phase;

    public void Stop() => tween?.Kill();

    public void Play(PlayableUI ui, SpriteRenderer body, bool toPlayer)
    {
        float from = spinningUI == ui ? phase : toPlayer ? 0f : 1f;
        float to = toPlayer ? 1f : 0f;
        Stop();
        if (Mathf.Approximately(from, to) || body == null || body.sprite == null || !body.enabled) return;

        Canvas canvas = ui.GetComponentInParent<Canvas>()?.rootCanvas;
        if (canvas == null || canvas.transform is not RectTransform canvasRect) return;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Camera worldCamera = uiCamera != null ? uiCamera : Camera.main;
        if (worldCamera == null) return;

        var graphic = ui.GetComponent<Image>();
        if (graphic == null || !graphic.isActiveAndEnabled || graphic.overrideSprite == null)
        {
            foreach (Image image in ui.GetComponentsInChildren<Image>())
            {
                if (!image.isActiveAndEnabled || image.overrideSprite == null) continue;
                graphic = image;
                break;
            }
        }
        if (graphic == null) return;

        RectTransform buttonRect = graphic.rectTransform;
        Vector2 CanvasPoint(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCamera, out Vector2 point);
            return point;
        }

        (Vector2 center, Vector2 size) UIFrame()
        {
            Rect rect = buttonRect.rect;
            return Frame(CanvasPoint(RectTransformUtility.WorldToScreenPoint(uiCamera, buttonRect.TransformPoint(rect.min))),
                CanvasPoint(RectTransformUtility.WorldToScreenPoint(uiCamera, buttonRect.TransformPoint(rect.max))));
        }

        (Vector2 center, Vector2 size) BodyFrame()
        {
            Bounds bounds = body.bounds;
            return Frame(CanvasPoint(worldCamera.WorldToScreenPoint(bounds.min)),
                CanvasPoint(worldCamera.WorldToScreenPoint(bounds.max)));
        }

        var uiFrame = UIFrame();
        var bodyFrame = BodyFrame();
        if (uiFrame.size.x <= 0f || uiFrame.size.y <= 0f || bodyFrame.size.x <= 0f || bodyFrame.size.y <= 0f ||
            worldCamera.WorldToScreenPoint(body.bounds.center).z <= 0f) return;

        spinSprites ??= Resources.LoadAll<Sprite>("PlayerBodySpin_DLJ");
        string direction = toPlayer ? "In" : "Out";
        Sprite wide = Array.Find(spinSprites, sprite => sprite.name == direction + "SpinWide");
        Sprite switchPose = Array.Find(spinSprites, sprite => sprite.name == direction + "SpinSwitch");
        Sprite uiSprite = graphic.overrideSprite;
        Sprite bodySprite = body.sprite;
        Color buttonColor = graphic.color;
        Color bodyColor = body.color;
        float facingX = body.flipX ? -1f : 1f;
        float facingY = body.flipY ? -1f : 1f;

        var ghost = new GameObject("Player Body Spin (DLJ)", typeof(Image));
        ghost.layer = canvas.gameObject.layer;
        ghost.transform.SetParent(canvasRect, false);
        var imageView = ghost.GetComponent<Image>();
        imageView.raycastTarget = false;
        RectTransform ghostRect = imageView.rectTransform;

        if (!ui.TryGetComponent(out CanvasGroup alphaGroup)) alphaGroup = ui.gameObject.AddComponent<CanvasGroup>();
        float buttonAlpha = alphaGroup.alpha;
        bool wasHidden = body.forceRenderingOff;
        alphaGroup.alpha = 0f;
        if (toPlayer) body.forceRenderingOff = true;
        spinningUI = ui;

        void Draw(float progress)
        {
            phase = progress;
            if (ghost == null) return;
            if (toPlayer && body != null && body.sprite != null)
            {
                bodyFrame = BodyFrame();
                bodySprite = body.sprite;
            }
            if (!toPlayer && graphic != null)
            {
                uiFrame = UIFrame();
                uiSprite = graphic.overrideSprite;
                buttonColor = graphic.color;
            }

            if (progress > UIVanish && progress < PlayerAppear)
            {
                imageView.color = Color.clear;
                return;
            }

            bool showBody = progress >= PlayerAppear;
            var frame = showBody ? bodyFrame : uiFrame;
            ghostRect.localPosition = frame.center;
            float collapse = showBody ? (1f - progress) / (1f - PlayerAppear) : progress / UIVanish;
            float fade = 1f - Mathf.InverseLerp(.76f, 1f, collapse);
            bool showWideStreak = collapse < .79f;
            Sprite spinFrame = showWideStreak ? wide : switchPose;
            if (spinFrame != null && collapse >= StreakStart)
            {
                imageView.sprite = spinFrame;
                imageView.color = new Color(1f, 1f, 1f, fade);
                imageView.preserveAspect = !showBody;
                float streakSize = showBody
                    ? Mathf.Max(frame.size.x * 1.65f, frame.size.y * 2.5f)
                    : Mathf.Max(frame.size.x, frame.size.y) * 1.55f;
                // Measure the width without the transparent edges of each streak sprite.
                float paintedWidth = showWideStreak ? 109f : 96f;
                Rect spriteRect = spinFrame.rect;
                ghostRect.sizeDelta = showBody
                    ? new Vector2(frame.size.x * 1.4f * spriteRect.width / paintedWidth,
                        streakSize * spriteRect.height / spriteRect.width)
                    : Vector2.one * streakSize;
                ghostRect.localScale = Vector3.one;
                ghostRect.localRotation = Quaternion.identity;
                return;
            }

            imageView.preserveAspect = showBody;
            ghostRect.sizeDelta = frame.size;
            if (showBody)
            {
                float reveal = 1f - Mathf.Clamp01(collapse / StreakStart);
                Color color = bodyColor;
                color.a *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(reveal * 3f));
                imageView.sprite = bodySprite;
                imageView.color = color;
                ghostRect.localScale = new Vector3(facingX, facingY, 1f);
                ghostRect.localRotation = Quaternion.identity;
                if (toPlayer)
                {
                    float hop = 4f * reveal * (1f - reveal) * frame.size.y * PlayerHopHeight;
                    ghostRect.localPosition = frame.center + Vector2.up * hop;
                }
                return;
            }

            float angle = collapse / StreakStart * 2.5f * Mathf.PI;
            Color uiColor = buttonColor;
            uiColor.a *= fade * buttonAlpha;
            imageView.sprite = uiSprite;
            imageView.color = uiColor;
            ghostRect.localScale = new Vector3(Mathf.Cos(angle), 1f, 1f);
            ghostRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(angle) * (toPlayer ? -13f : 13f));
        }

        Draw(from);
        tween = DOVirtual.Float(from, to, Duration * Mathf.Max(.22f, Mathf.Abs(to - from)), Draw)
            .SetEase(Ease.InOutSine).SetUpdate(UpdateType.Late).SetAutoKill(true)
            .OnKill(() =>
            {
                spinningUI = null;
                tween = null;
                if (alphaGroup != null) alphaGroup.alpha = buttonAlpha;
                if (toPlayer && body != null) body.forceRenderingOff = wasHidden;
                if (ghost == null) return;
                ghost.SetActive(false);
                Object.Destroy(ghost);
            });
    }

    private static (Vector2 center, Vector2 size) Frame(Vector2 a, Vector2 b) =>
        ((a + b) * .5f, new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)));
}
