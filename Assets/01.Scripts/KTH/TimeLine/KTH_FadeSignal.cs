using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class KTH_FadeSignal : MonoBehaviour
{
    [SerializeField] private Image _fadeImage; // 화면 전체를 덮는 검은 이미지
    [SerializeField] private float _duration = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _darkAlpha = 0.7f;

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

    private void SetAlpha(float alpha)
    {
        Color color = _fadeImage.color;
        color.a = alpha;
        _fadeImage.color = color;
        _fadeImage.gameObject.SetActive(alpha > 0f);
    }
}
