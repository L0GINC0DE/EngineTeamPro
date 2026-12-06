using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DLJ.SceneTransitions
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
    public sealed class SceneFade : MonoBehaviour
    {
        private const string PrefabResource = "SceneFade_DLJ";
        private const float MaxRevealStepSeconds = 1f / 15f;

        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.35f;
        [SerializeField, Min(0f)] private float fadeInSeconds = 0.8f;

        private static SceneFade instance;
        private readonly Queue<LoadRequest> pending = new();
        private CanvasGroup overlay;
        private LoadRequest current;
        private AsyncOperation operation;
        private float revealSeconds;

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

        public static LoadRequest LoadScene(string sceneName, float? fadeSeconds = null)
        {
            if (!CanLoad(sceneName))
            {
                Debug.LogWarning($"씬을 Build Profiles의 Scene List에 등록해주세요: {sceneName}");
                return LoadRequest.Failed(sceneName);
            }

            SceneFade fade = GetOrCreate();
            return fade != null ? fade.Enqueue(sceneName, fadeSeconds) : LoadRequest.Failed(sceneName);
        }

        private LoadRequest Enqueue(string sceneName, float? fadeSeconds)
        {
            if (current?.SceneName == sceneName) return current;
            foreach (LoadRequest request in pending)
                if (request.SceneName == sceneName) return request;

            var queued = new LoadRequest(sceneName, fadeSeconds);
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

            if (current == null && pending.Count > 0) current = pending.Dequeue();
            if (current != null)
            {
                if (FadeTo(1f, current.FadeSeconds ?? fadeOutSeconds, Time.unscaledDeltaTime)) BeginLoad();
                return;
            }

            // A slow frame after loading must not consume most of the visible reveal.
            float revealStep = Mathf.Min(Time.unscaledDeltaTime, MaxRevealStepSeconds);
            if (FadeTo(0f, revealSeconds, revealStep)) overlay.blocksRaycasts = false;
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

            internal LoadRequest(string sceneName, float? fadeSeconds)
            {
                SceneName = sceneName;
                FadeSeconds = fadeSeconds;
            }

            internal string SceneName { get; }
            internal float? FadeSeconds { get; }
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
