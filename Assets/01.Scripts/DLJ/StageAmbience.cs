using csiimnida.CSILib.SoundManager.RunTime;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

// 스테이지 BGM과 배경을 담당. StageFlow(DDOL) 오브젝트에 붙은 AudioSource로 BGM을 유지하고,
// 씬 로드 후 배경 스프라이트를 카메라에 맞춰 생성.
public sealed class StageAmbience
{
    private const int BackgroundSortingOrder = -1000;

    private readonly AudioSource bgmSource;
    private SoundSo currentBgm;

    public StageAmbience(GameObject owner, AudioMixerGroup bgmGroup)
    {
        bgmSource = owner.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.outputAudioMixerGroup = bgmGroup;
    }

    public void Apply(StageSO stage)
    {
        PlayBgm(stage.Bgm);
        SpawnBackground(stage.Background);
    }

    public void PlayBgm(SoundSo sound)
    {
        if (sound == null || sound.clip == null)
        {
            StopBgm();
            return;
        }
        // 같은 BGM이면 재시작하지 않음 (패배 후 재도전 등).
        if (sound == currentBgm && bgmSource.isPlaying) return;

        currentBgm = sound;
        bgmSource.clip = sound.clip;
        bgmSource.loop = sound.loop;
        bgmSource.priority = sound.Priority;
        bgmSource.volume = sound.volume;
        bgmSource.pitch = sound.pitch;
        bgmSource.panStereo = sound.stereoPan;
        bgmSource.spatialBlend = sound.SpatialBlend;
        bgmSource.Play();
    }

    public void StopBgm()
    {
        currentBgm = null;
        bgmSource.Stop();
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
        float viewHeight = view.orthographicSize * 2f;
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
