using DG.Tweening;
using DLJ.SceneTransitions;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class KTH_NextSceneSignal : MonoBehaviour
{
#if UNITY_EDITOR
    // 씬 파일을 드래그해서 넣으면 이름이 자동으로 저장됨 (SceneAsset은 에디터 전용이라 빌드엔 이름만 들어감)
    [SerializeField] private UnityEditor.SceneAsset _nextScene;
#endif
    [SerializeField] private string _sceneName;

    [Header("Keep Through Load")]
    [Tooltip("켜면 컷씬 오브젝트를 다음 씬까지 들고 가서, 새 씬 위에서 컷씬 화면을 서서히 걷어내고 삭제함")]
    [SerializeField] private bool _keepThroughLoad;
    [Tooltip("새 씬에서 걷어낼 컷씬 캔버스")]
    [SerializeField] private Canvas _keepCanvas;
    [SerializeField] private float _revealDelay = 0.1f;
    [SerializeField] private float _revealDuration = 0.6f;

    // 시그널 리시버에서 호출
    public void LoadNextScene()
    {
        if (string.IsNullOrEmpty(_sceneName))
        {
            Debug.LogWarning("KTH_NextSceneSignal: 다음 씬이 비어있음", this);
            return;
        }

        if (_keepThroughLoad && _keepCanvas != null)
        {
            // 타임라인은 지금 화면 그대로 멈춰둠 (Stop하면 애니메이션 값이 되돌아감)
            if (TryGetComponent(out PlayableDirector director))
            {
                director.Pause();
            }
            DontDestroyOnLoad(transform.root.gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            // 컷씬이 직접 화면을 걷어내므로 SceneFade 없이 바로 로드
            SceneManager.LoadScene(_sceneName);
            return;
        }

        SceneFade.LoadScene(_sceneName);
    }

    // 새 씬 카메라에 캔버스 다시 붙이고 → 컷씬 화면 서서히 걷어냄 → 삭제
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
