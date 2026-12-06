using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DLJ.SceneTransitions
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
    public sealed class SceneFade : MonoBehaviour
    {
        private const string PrefabResource = "SceneFade_DLJ";
        private const float MaxRevealStepSeconds = 1f / 15f;

        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.35f;
        [SerializeField, Min(0f)] private float fadeInSeconds = 0.8f;

        [SerializeField] private Sprite battleExitHeart;

        private static SceneFade instance;
        private readonly Queue<LoadRequest> pending = new();
        private CanvasGroup overlay;
        private LoadRequest current;
        private AsyncOperation operation;
        private float revealSeconds;
        private Image heart;
        private float battleExitElapsed;

        public static bool IsTransitioning => instance != null && instance.overlay.blocksRaycasts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() => GetOrCreate();

        private static SceneFade GetOrCreate()
        {
            if (instance != null) return instance;

            GameObject prefab = Resources.Load<GameObject>(PrefabResource);
            if (prefab == null)
            {
                Debug.LogError($"씬 전환 프리팹을 Resources에서 찾을 수 없음: {PrefabResource}");
                return null;
            }

            Instantiate(prefab);
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (transform.parent != null) transform.SetParent(null, false);
            DontDestroyOnLoad(gameObject);
            overlay = GetComponent<CanvasGroup>();
            overlay.alpha = 1f;
            overlay.blocksRaycasts = true;
            revealSeconds = fadeInSeconds;
            instance = this;
        }

        public void LoadSceneWithFade(string sceneName) => LoadScene(sceneName);

        public static bool CanLoad(string sceneName) =>
            !string.IsNullOrWhiteSpace(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);

        // 화면이 어두워지기 시작할 때 호출. 인자는 페이드 아웃 시간(초). (BGM 페이드 아웃 등에 사용)
        public static event System.Action<float> TransitionStarted;

        public static LoadRequest LoadScene(string sceneName, float? fadeSeconds = null, Vector2? heartViewport = null)
        {
            if (!CanLoad(sceneName))
            {
                Debug.LogWarning($"씬을 Build Profiles의 Scene List에 등록해주세요: {sceneName}");
                return LoadRequest.Failed(sceneName);
            }

            SceneFade fade = GetOrCreate();
            return fade != null ? fade.Enqueue(sceneName, fadeSeconds, heartViewport) : LoadRequest.Failed(sceneName);
        }

        private LoadRequest Enqueue(string sceneName, float? fadeSeconds, Vector2? heartViewport)
        {
            if (current?.SceneName == sceneName) return current;
            foreach (LoadRequest request in pending)
                if (request.SceneName == sceneName) return request;

            var queued = new LoadRequest(sceneName, fadeSeconds, heartViewport);
            pending.Enqueue(queued);
            overlay.blocksRaycasts = true;
            return queued;
        }

        private void Update()
        {
            if (overlay == null || !overlay.blocksRaycasts) return;

            if (operation != null)
            {
                if (operation.isDone) CompleteLoad(true);
                return;
            }

            if (current == null && pending.Count > 0)
            {
                current = pending.Dequeue();
                battleExitElapsed = 0f;
                TransitionStarted?.Invoke(current.FadeSeconds ?? fadeOutSeconds);
            }
            if (current != null)
            {
                if (current.HeartViewport is Vector2 position && battleExitHeart != null)
                {
                    if (PlayBattleExit(position)) BeginLoad();
                }
                else if (FadeTo(1f, current.FadeSeconds ?? fadeOutSeconds, Time.unscaledDeltaTime))
                    BeginLoad();
                return;
            }

            // A slow frame after loading must not consume most of the visible reveal.
            float revealStep = Mathf.Min(Time.unscaledDeltaTime, MaxRevealStepSeconds);
            if (FadeTo(0f, revealSeconds, revealStep)) overlay.blocksRaycasts = false;
        }

        private bool PlayBattleExit(Vector2 position)
        {
            const float pulseSeconds = 0.56f;
            const float fadeSeconds = 0.36f;
            if (heart == null)
            {
                var icon = new GameObject("Battle Exit Heart", typeof(RectTransform), typeof(Image));
                icon.layer = gameObject.layer;
                icon.transform.SetParent(transform, false);
                heart = icon.GetComponent<Image>();
                heart.sprite = battleExitHeart;
                heart.preserveAspect = true;
                heart.raycastTarget = false;
            }

            battleExitElapsed += Mathf.Min(Time.unscaledDeltaTime, MaxRevealStepSeconds);
            var rect = heart.rectTransform;
            rect.anchorMin = rect.anchorMax = position;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.one * Mathf.Clamp(((RectTransform)transform).rect.height * 0.063f, 28f, 68f);
            heart.gameObject.SetActive(true);

            float wave = Mathf.Sin(Mathf.Clamp01(battleExitElapsed / pulseSeconds) * Mathf.PI * 2f);
            float pulse = wave * wave;
            float fade = Mathf.Clamp01((battleExitElapsed - pulseSeconds) / fadeSeconds);
            overlay.alpha = battleExitElapsed < pulseSeconds ? pulse * 0.78f : Mathf.SmoothStep(0f, 1f, fade);
            heart.color = new Color(1f, 1f, 1f, battleExitElapsed < pulseSeconds ? pulse : Mathf.Sin(fade * Mathf.PI));
            rect.localScale = Vector3.one * Mathf.Lerp(0.88f, 1.08f, pulse);

            if (fade < 1f) return false;
            heart.gameObject.SetActive(false);
            return true;
        }

        private bool FadeTo(float target, float seconds, float stepSeconds)
        {
            overlay.alpha = seconds <= 0f
                ? target
                : Mathf.MoveTowards(overlay.alpha, target, stepSeconds / seconds);
            return overlay.alpha == target;
        }

        private void BeginLoad()
        {
            revealSeconds = current.FadeSeconds ?? fadeInSeconds;
            try
            {
                operation = SceneManager.LoadSceneAsync(current.SceneName);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            if (operation == null) CompleteLoad(false);
        }

        private void CompleteLoad(bool succeeded)
        {
            current.Complete(succeeded);
            current = null;
            operation = null;
        }

        private void OnDestroy()
        {
            if (instance != this) return;

            instance = null;
            current?.Complete(false);
            foreach (LoadRequest request in pending) request.Complete(false);
        }

        public sealed class LoadRequest : CustomYieldInstruction
        {
            private bool completed;

            internal LoadRequest(string sceneName, float? fadeSeconds, Vector2? heartViewport = null)
            {
                SceneName = sceneName;
                FadeSeconds = fadeSeconds;
                HeartViewport = heartViewport;
            }

            internal string SceneName { get; }
            internal float? FadeSeconds { get; }
            internal Vector2? HeartViewport { get; }
            public bool Succeeded { get; private set; }
            public override bool keepWaiting => !completed;

            internal void Complete(bool succeeded)
            {
                Succeeded = succeeded;
                completed = true;
            }

            internal static LoadRequest Failed(string sceneName)
            {
                var request = new LoadRequest(sceneName, null);
                request.Complete(false);
                return request;
            }
        }
    }
}
