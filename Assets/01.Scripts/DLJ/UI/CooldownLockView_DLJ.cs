using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

internal sealed class CooldownLockView_DLJ : MonoBehaviour
{
    private const float IconSize = .54f;
    private const float HealthBarIconSize = .8f;
    private const float CloseDuration = .22f;
    private const float ImpactDuration = .24f;
    private const float ImpactScale = 1.55f;

    private static Sprite[] sprites;
    private RectTransform shackle;
    private RectTransform lockBody;
    private Image impactOutline;
    private Sequence lockSequence;

    internal static CooldownLockView_DLJ Create(RectTransform target)
    {
        sprites ??= Resources.LoadAll<Sprite>("CooldownOverlay_DLJ");
        Sprite shackleSprite = Array.Find(sprites, sprite => sprite.name == "CooldownPadlockShackle_DLJ");
        Sprite bodySprite = Array.Find(sprites, sprite => sprite.name == "CooldownPadlockBody_DLJ");
        Sprite impactSprite = Array.Find(sprites, sprite => sprite.name == "CooldownPadlockImpact_DLJ");
        if (shackleSprite == null || bodySprite == null || impactSprite == null) return null;

        var overlay = new GameObject("Equipment Cooldown", typeof(RectTransform), typeof(CooldownLockView_DLJ));
        overlay.layer = target.gameObject.layer;
        var rect = (RectTransform)overlay.transform;
        rect.SetParent(target, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;

        var view = overlay.GetComponent<CooldownLockView_DLJ>();
        view.shackle = view.CreatePart("Padlock Shackle", shackleSprite);
        view.lockBody = view.CreatePart("Padlock Body", bodySprite);
        view.impactOutline = view.CreatePart("Padlock Impact Outline", impactSprite).GetComponent<Image>();
        view.impactOutline.transform.SetAsFirstSibling();
        view.impactOutline.gameObject.SetActive(false);
        return view;
    }

    internal void SetVisible(bool visible, bool animate)
    {
        gameObject.SetActive(visible);
        if (!visible) return;

        lockSequence?.Kill();
        transform.SetAsLastSibling();
        var canvas = GetComponentInParent<Canvas>();
        transform.rotation = canvas != null ? canvas.rootCanvas.transform.rotation : Quaternion.identity;

        var target = (RectTransform)transform.parent;
        bool isHealthBar = target.TryGetComponent<HealthBarUI>(out _);
        if (isHealthBar && target.TryGetComponent(out Button button) && button.targetGraphic != null)
        {
            RectTransform frame = button.targetGraphic.rectTransform;
            transform.position = frame.TransformPoint(frame.rect.center);
        }

        Rect buttonRect = target.rect;
        float width = Mathf.Min(buttonRect.width, buttonRect.height) * (isHealthBar ? HealthBarIconSize : IconSize);
        var shackleSize = shackle.GetComponent<Image>().sprite.rect.size;
        var bodySize = lockBody.GetComponent<Image>().sprite.rect.size;
        float scale = width / Mathf.Max(shackleSize.x, bodySize.x);
        shackle.sizeDelta = shackleSize * scale;
        lockBody.sizeDelta = bodySize * scale;
        impactOutline.rectTransform.sizeDelta = impactOutline.sprite.rect.size * scale;

        var closedShackle = Vector2.up * (lockBody.sizeDelta.y * .5f);
        var closedBody = Vector2.down * (shackle.sizeDelta.y * .5f);
        var gap = animate && isActiveAndEnabled ? Vector2.up * (width * .16f) : Vector2.zero;
        shackle.anchoredPosition = closedShackle + gap;
        lockBody.anchoredPosition = closedBody - gap;
        if (gap == Vector2.zero) return;

        var outlineRect = impactOutline.rectTransform;
        outlineRect.localScale = Vector3.one;
        impactOutline.color = Color.white;
        lockSequence = DOTween.Sequence().SetUpdate(UpdateType.Late, true)
            .Append(shackle.DOAnchorPos(closedShackle, CloseDuration).SetEase(Ease.OutCubic))
            .Join(lockBody.DOAnchorPos(closedBody, CloseDuration).SetEase(Ease.OutCubic))
            .AppendCallback(() => impactOutline.gameObject.SetActive(true))
            .Append(outlineRect.DOScale(ImpactScale, ImpactDuration).SetEase(Ease.OutCubic))
            .Join(impactOutline.DOFade(0f, ImpactDuration).SetEase(Ease.OutQuad))
            .OnKill(() =>
            {
                if (impactOutline != null) impactOutline.gameObject.SetActive(false);
                lockSequence = null;
            });
    }

    private RectTransform CreatePart(string name, Sprite sprite)
    {
        var part = new GameObject(name, typeof(RectTransform), typeof(Image));
        part.layer = gameObject.layer;
        var image = part.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        return rect;
    }

    private void OnDisable() => lockSequence?.Kill();
}
