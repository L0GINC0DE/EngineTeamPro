using UnityEngine;
using UnityEngine.SceneManagement;

public class KTH_NextSceneSignal : MonoBehaviour
{
#if UNITY_EDITOR
    // 씬 파일을 드래그해서 넣으면 이름이 자동으로 저장됨 (SceneAsset은 에디터 전용이라 빌드엔 이름만 들어감)
    [SerializeField] private UnityEditor.SceneAsset _nextScene;
#endif
    [SerializeField] private string _sceneName;

    // 시그널 리시버에서 호출
    public void LoadNextScene()
    {
        if (string.IsNullOrEmpty(_sceneName))
        {
            Debug.LogWarning("KTH_NextSceneSignal: 다음 씬이 비어있음", this);
            return;
        }
        SceneManager.LoadScene(_sceneName);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        _sceneName = _nextScene != null ? _nextScene.name : "";
    }
#endif
}
