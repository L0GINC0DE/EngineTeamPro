using System.Collections;
using DLJ.SceneTransitions;
using TMPro;
using UnityEngine;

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
        private static bool endingPlaying;
        public static bool IsTransitioning => endingPlaying || SceneFade.IsTransitioning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => endingPlaying = false;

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
            if (started || endingPlaying || !isActiveAndEnabled) return;
            started = true;
            endingPlaying = true;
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
            yield return SceneFade.LoadScene(titleScene, fadeSeconds);
            endingPlaying = false;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (started) endingPlaying = false;
        }

        [ContextMenu("공통 폰트 적용")]
        public void ApplyFont() => BcheraUI.ApplyFont(textRoot != null ? textRoot : transform, font);
        private void OnValidate() => ApplyFont();
    }
}
