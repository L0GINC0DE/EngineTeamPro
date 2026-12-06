using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

// 스테이지 BGM과 배경을 담당. BGM은 BgmPlayer로 재생하고,
// 배틀 씬 로드 후 배경 프리팹을 카메라에 맞춰 생성.
public sealed class StageAmbience
{
    private const int BackgroundSortingOrder = -1000;

    private readonly AudioMixerGroup bgmGroup;

    public StageAmbience(AudioMixerGroup bgmGroup)
    {
        this.bgmGroup = bgmGroup;
    }

    public void ApplyStage(StageSO stage)
    {
        BgmPlayer.Instance.Play(stage.Bgm, bgmGroup);
        SpawnBackground(stage.Background);
    }

    public void ApplyTravel(StageSO stage)
    {
        BgmPlayer.Instance.Play(stage.TravelBgm, bgmGroup);
    }

    // Aseprite 프리팹은 레이어마다 자식 SpriteRenderer가 있으므로 SortingGroup으로 묶어서 통째로 맨 뒤에 둠.
    private static void SpawnBackground(GameObject prefab)
    {
        if (prefab == null) return;

        Camera view = Camera.main;
        if (view == null)
        {
            Debug.LogWarning("Stage background needs a main camera.");
            return;
        }

        GameObject background = Object.Instantiate(prefab);
        background.name = "StageBackground";
        if (!background.TryGetComponent(out SortingGroup group))
            group = background.AddComponent<SortingGroup>();
        group.sortingOrder = BackgroundSortingOrder;

        Vector3 cameraPosition = view.transform.position;
        Transform root = background.transform;
        root.position = new Vector3(cameraPosition.x, cameraPosition.y, 0f);

        if (!view.orthographic || !TryGetBounds(background, out Bounds bounds)) return;

        // 화면을 꽉 채우도록 비율 유지 확대 후, 묶음 중심을 카메라 중심에 맞춤.
        // AspectRatioKeeper가 아직 카메라 크기를 안 키웠을 수 있어서 배율을 미리 반영 (커버용이라 조금 커도 무방).
        float viewHeight = view.orthographicSize * 2f * AspectRatioKeeper.SizeFactor;
        float viewWidth = viewHeight * view.aspect;
        float scale = Mathf.Max(viewWidth / bounds.size.x, viewHeight / bounds.size.y);
        root.localScale = Vector3.Scale(root.localScale, new Vector3(scale, scale, 1f));

        TryGetBounds(background, out bounds);
        Vector3 offset = root.position - bounds.center;
        root.position = new Vector3(cameraPosition.x + offset.x, cameraPosition.y + offset.y, 0f);
    }

    private static bool TryGetBounds(GameObject target, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (SpriteRenderer renderer in target.GetComponentsInChildren<SpriteRenderer>())
        {
            if (renderer.sprite == null) continue;
            if (found) bounds.Encapsulate(renderer.bounds);
            else bounds = renderer.bounds;
            found = true;
        }
        return found;
    }
}
