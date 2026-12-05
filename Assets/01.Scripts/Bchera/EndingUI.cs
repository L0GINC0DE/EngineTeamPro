using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bchera
{
    public sealed class EndingUI : MonoBehaviour
    {
        [Header("Canvas UI")]
        [SerializeField] private RectTransform viewport;
        [SerializeField] private TMP_Text credits;
        [SerializeField] private GameObject thankYou;
        [SerializeField] private CanvasGroup fade;
        [SerializeField] private Transform textRoot;
        [SerializeField] private TMP_FontAsset font;

        [Header("진행 (Space를 누르는 동안 가속)")]
        [SerializeField] private bool playOnStart = true;
        [SerializeField, Min(1f)] private float scrollSpeed = 80f;
        [SerializeField, Min(1f)] private float speedMultiplier = 3f;
        [SerializeField, Min(0f)] private float thankYouSeconds = 2f;
        [SerializeField, Min(0f)] private float fadeSeconds = 1.3f;
        [SerializeField] private string titleScene = "Assets/00.Scenes/Bchera/00.Scene/title.unity";

        private bool started;
        private bool carryingFade;
        public static bool IsTransitioning { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => IsTransitioning = false;

        private void Awake() => ApplyFont();
        private void Start()
        {
            fade.alpha = 0;
            fade.blocksRaycasts = false;
            thankYou.SetActive(false);
            if (playOnStart) BeginEnding();
        }

        // 엔딩 완료 이벤트에서도 호출 가능. 중복 이벤트는 무시한다.
        public void BeginEnding()
        {
            if (started || IsTransitioning || !isActiveAndEnabled) return;
            started = true;
            IsTransitioning = true;
            StartCoroutine(PlayEnding());
        }

        private IEnumerator PlayEnding()
        {
            thankYou.SetActive(false);
            viewport.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            RectTransform rect = credits.rectTransform;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, credits.preferredHeight + 40f);
            rect.anchoredPosition = Vector2.zero;
            float end = viewport.rect.height + rect.rect.height;
            while (rect.anchoredPosition.y < end)
            {
                float speed = scrollSpeed * (BcheraUI.SpaceHeld ? speedMultiplier : 1f);
                rect.anchoredPosition += Vector2.up * (Mathf.Max(1f, speed) * Time.unscaledDeltaTime);
                yield return null;
            }

            viewport.gameObject.SetActive(false);
            thankYou.SetActive(true);
            yield return new WaitForSecondsRealtime(Mathf.Max(0, thankYouSeconds));
            yield return FadeTo(1);

            if (!BcheraUI.CanLoad(titleScene))
            {
                Debug.LogError($"타이틀 씬을 Scene List에 등록해주세요: {titleScene}", this);
                yield return FadeTo(0);
                IsTransitioning = false;
                yield break;
            }

            // 암전 Canvas와 진행 스크립트만 씬 전환 동안 유지한다.
            carryingFade = true;
            transform.SetParent(null);
            fade.transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            DontDestroyOnLoad(fade.gameObject);
            yield return SceneManager.LoadSceneAsync(titleScene);
            yield return null;
            yield return FadeTo(0);
            IsTransitioning = false;
            Destroy(fade.gameObject);
            Destroy(gameObject);
        }

        private IEnumerator FadeTo(float target)
        {
            fade.blocksRaycasts = true;
            float from = fade.alpha;
            float elapsed = 0;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                fade.alpha = Mathf.Lerp(from, target, elapsed / fadeSeconds);
                yield return null;
            }
            fade.alpha = target;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (!started) return;
            IsTransitioning = false;
            if (carryingFade && fade != null) Destroy(fade.gameObject);
        }

        [ContextMenu("공통 폰트 적용")]
        public void ApplyFont() => BcheraUI.ApplyFont(textRoot != null ? textRoot : transform, font);
        private void OnValidate() => ApplyFont();
    }
}
