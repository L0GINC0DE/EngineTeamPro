using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class KTH_FadeSignal : MonoBehaviour
{
    [SerializeField] private Image _fadeImage; // 화면 전체를 덮는 검은 이미지
    [SerializeField] private float _duration = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _darkAlpha = 0.7f;

    [Header("Circle")]
    [Tooltip("넣으면 FadeOut 때 이 위치(문)에서 검은 원이 커지면서 화면을 덮음")]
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

    // 시그널 리시버에서 호출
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

    // 시그널마다 다른 밝기로 쓸 때 (0 = 원래 화면, 1 = 완전 검정)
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

    // 문 위치에서 검은 원이 0 → 화면 전체 크기로 커짐. 다 덮으면 원래 전체화면 이미지로 되돌림
    private void CircleOut()
    {
        RectTransform rect = _fadeImage.rectTransform;
        RectTransform parent = (RectTransform)rect.parent;
        Canvas canvas = _fadeImage.canvas;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Camera worldCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

        // 전체화면 설정 저장
        Vector2 anchorMin = rect.anchorMin;
        Vector2 anchorMax = rect.anchorMax;
        Vector2 sizeDelta = rect.sizeDelta;
        Vector2 anchoredPosition = rect.anchoredPosition;
        Sprite sprite = _fadeImage.sprite;

        // 문 월드 위치 → 캔버스 위치
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(worldCamera, _circleOrigin.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, uiCamera, out Vector2 local);

        // 문에서 제일 먼 화면 모서리까지 덮는 반지름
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

    // 동그라미 스프라이트를 코드로 만듦 (가장자리 1px 부드럽게)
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
