using Bchera;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 설정창(Bchera.SettingsPanel)이 다른 UI 밑에 깔리지 않도록, 씬이 로드될 때 최상단 Overlay 캔버스로 옮김.
// 씬 전환 페이드(SceneFade, 32767)보다는 아래.
public static class SettingsTopLayer
{
    private const int SortingOrder = 32000;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Canvas layer = null;
        foreach (SettingsPanel settings in Object.FindObjectsByType<SettingsPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (settings.gameObject.scene != scene) continue;
            if (layer == null) layer = CreateLayer(scene);

            settings.transform.SetParent(layer.transform, false);
            // 중첩 캔버스의 개별 정렬은 끄고 최상단 캔버스 순서를 따르게 함.
            if (settings.TryGetComponent(out Canvas nested)) nested.overrideSorting = false;
        }
    }

    private static Canvas CreateLayer(Scene scene)
    {
        var root = new GameObject("Settings Top Layer", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(root, scene);
        root.layer = LayerMask.NameToLayer("UI");

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        root.AddComponent<GraphicRaycaster>();
        return canvas;
    }
}
