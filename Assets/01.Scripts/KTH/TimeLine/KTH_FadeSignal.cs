using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class KTH_FadeSignal : MonoBehaviour
{
    [SerializeField] private Image _fadeImage;
    [SerializeField] private float _duration = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _darkAlpha = 0.7f;

    [SerializeField] private Transform _circleOrigin;
    [SerializeField] private float _circleDuration = 0.8f;
    [SerializeField] private Ease _circleEase = Ease.InQuad;

    private static Sprite _circleSprite;

    void Start()
    {
        if (_fadeImage == null)
        {
            Debug.LogWarning("KTH_FadeSignal: Fade Image가 비어있음", this);
            return;
        }
        SetAlpha(0f);
    }

    public void FadeOut()
    {
        if (_circleOrigin != null)
        {
            CircleOut();
            return;
        }
        FadeTo(_darkAlpha);
    }

    public void FadeIn()
    {
        FadeTo(0f);
    }

    public void FadeTo(float alpha)
    {
        _fadeImage.DOKill();
        _fadeImage.gameObject.SetActive(true);
        _fadeImage.DOFade(alpha, _duration).SetUpdate(true).OnComplete(() =>
        {
            if (alpha <= 0f)
            {
                _fadeImage.gameObject.SetActive(false);
            }
        });
    }

    private void CircleOut()
    {
        RectTransform rect = _fadeImage.rectTransform;
        RectTransform parent = (RectTransform)rect.parent;
        Canvas canvas = _fadeImage.canvas;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Camera worldCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

        Vector2 anchorMin = rect.anchorMin;
        Vector2 anchorMax = rect.anchorMax;
        Vector2 sizeDelta = rect.sizeDelta;
        Vector2 anchoredPosition = rect.anchoredPosition;
        Sprite sprite = _fadeImage.sprite;

        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(worldCamera, _circleOrigin.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, uiCamera, out Vector2 local);

        Rect area = parent.rect;
        float radius = 0f;
        radius = Mathf.Max(radius, Vector2.Distance(local, new Vector2(area.xMin, area.yMin)));
        radius = Mathf.Max(radius, Vector2.Distance(local, new Vector2(area.xMin, area.yMax)));
        radius = Mathf.Max(radius, Vector2.Distance(local, new Vector2(area.xMax, area.yMin)));
        radius = Mathf.Max(radius, Vector2.Distance(local, new Vector2(area.xMax, area.yMax)));

        _fadeImage.DOKill();
        rect.DOKill();
        _fadeImage.sprite = GetCircleSprite();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.one * radius * 2f;
        rect.anchoredPosition = local - area.center;
        rect.localScale = Vector3.zero;
        SetAlpha(_darkAlpha);

        rect.DOScale(1f, _circleDuration).SetEase(_circleEase).SetUpdate(true).OnComplete(() =>
        {
            _fadeImage.sprite = sprite;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = sizeDelta;
            rect.anchoredPosition = anchoredPosition;
        });
    }

    private static Sprite GetCircleSprite()
    {
        if (_circleSprite != null)
        {
            return _circleSprite;
        }

        const int size = 256;
        float half = size * 0.5f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                byte alpha = (byte)(Mathf.Clamp01(half - distance) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        _circleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return _circleSprite;
    }

    private void SetAlpha(float alpha)
    {
        Color color = _fadeImage.color;
        color.a = alpha;
        _fadeImage.color = color;
        _fadeImage.gameObject.SetActive(alpha > 0f);
    }
}
