using System.Collections.Generic;
using UnityEngine;

// 게임은 16:9 기준으로 제작됨. 화면을 꽉 채우되, 16:9보다 세로가 긴 화면(16:10 등)에서는
// 직교 카메라 크기를 키워서 16:9 기준 가로 범위가 잘리지 않게 함(대신 위아래가 조금 더 보임).
// 16:9보다 넓은 화면은 기본 동작(양옆이 더 보임) 그대로.
// 게임 시작 시 자동 생성(DDOL)되므로 씬에 배치할 필요 없음.
[DefaultExecutionOrder(10000)] // CinemachineBrain(LateUpdate)이 렌즈를 쓴 뒤에 적용.
public sealed class AspectRatioKeeper : MonoBehaviour
{
    public const float TargetAspect = 16f / 9f;

    private static AspectRatioKeeper instance;

    // 카메라별로 마지막에 적용한 크기. 값이 바뀌어 있으면 다른 곳(Cinemachine 등)에서 새로 쓴 기준값으로 봄.
    private readonly Dictionary<Camera, (float baseSize, float applied)> sizes = new();
    private readonly List<Camera> stale = new();
    private Camera[] cameraBuffer = new Camera[8];

    // 16:9 대비 직교 크기 배율(1 이상).
    public static float SizeFactor
    {
        get
        {
            float screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            return Mathf.Max(1f, TargetAspect / screenAspect);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        instance = new GameObject(nameof(AspectRatioKeeper)).AddComponent<AspectRatioKeeper>();
        DontDestroyOnLoad(instance.gameObject);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void LateUpdate()
    {
        float factor = SizeFactor;
        int count = Camera.allCamerasCount;
        if (cameraBuffer.Length < count) cameraBuffer = new Camera[count * 2];
        Camera.GetAllCameras(cameraBuffer);

        for (int i = 0; i < count; i++)
        {
            Camera view = cameraBuffer[i];
            if (!view.orthographic || view.targetTexture != null) continue;

            float size = view.orthographicSize;
            float baseSize = sizes.TryGetValue(view, out var entry) && Mathf.Approximately(size, entry.applied)
                ? entry.baseSize
                : size;
            float applied = baseSize * factor;
            if (!Mathf.Approximately(size, applied)) view.orthographicSize = applied;
            sizes[view] = (baseSize, applied);
        }
        System.Array.Clear(cameraBuffer, 0, count);

        foreach (Camera view in sizes.Keys)
            if (view == null) stale.Add(view);
        foreach (Camera view in stale) sizes.Remove(view);
        stale.Clear();
    }
}
