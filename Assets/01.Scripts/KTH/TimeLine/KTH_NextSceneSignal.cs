using DG.Tweening;
using DLJ.SceneTransitions;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class KTH_NextSceneSignal : MonoBehaviour
{
#if UNITY_EDITOR
    [SerializeField] private UnityEditor.SceneAsset _nextScene;
#endif
    [SerializeField] private string _sceneName;

    [SerializeField] private bool _keepThroughLoad;
    [SerializeField] private Canvas _keepCanvas;
    [SerializeField] private float _revealDelay = 0.1f;
    [SerializeField] private float _revealDuration = 0.6f;

    public void LoadNextScene()
    {
        if (string.IsNullOrEmpty(_sceneName))
        {
            Debug.LogWarning("KTH_NextSceneSignal: 다음 씬이 비어있음", this);
            return;
        }

        if (_keepThroughLoad && _keepCanvas != null)
        {
            if (TryGetComponent(out PlayableDirector director))
            {
                director.Pause();
            }
            DontDestroyOnLoad(transform.root.gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.LoadScene(_sceneName);
            return;
        }

        SceneFade.LoadScene(_sceneName);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (_keepCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            _keepCanvas.worldCamera = Camera.main;
        }

        if (!_keepCanvas.TryGetComponent(out CanvasGroup group))
        {
            group = _keepCanvas.gameObject.AddComponent<CanvasGroup>();
        }

        GameObject root = transform.root.gameObject;
        group.DOFade(0f, _revealDuration)
            .SetDelay(_revealDelay)
            .SetUpdate(true)
            .SetLink(root)
            .OnComplete(() => Destroy(root));
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        _sceneName = _nextScene != null ? _nextScene.name : "";
    }
#endif
}
