using System.Collections.Generic;
using csiimnida.CSILib.SoundManager.RunTime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 씬 전환에도 유지되는 효과음 플레이어(DDOL). 게임 시작 시 자동 생성.
// 씬이 로드될 때마다 씬의 모든 Button에 클릭음을 붙임(남의 UI 스크립트를 건드리지 않기 위함).
public sealed class SfxPlayer : MonoBehaviour
{
    private static SfxPlayer instance;

    private readonly List<AudioSource> sources = new();
    private readonly HashSet<Button> boundButtons = new();
    private GameSfxSO settings;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        instance = new GameObject(nameof(SfxPlayer)).AddComponent<SfxPlayer>();
        DontDestroyOnLoad(instance.gameObject);
    }

    public static void Play(SfxType type)
    {
        if (instance == null) Create();
        instance.PlaySound(type);
    }

    private void Awake()
    {
        settings = Resources.Load<GameSfxSO>(GameSfxSO.ResourcePath);
        if (settings == null)
            Debug.LogWarning($"GameSfxSO not found at Resources/{GameSfxSO.ResourcePath}.", this);
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindButtons();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BindButtons();

    private void BindButtons()
    {
        boundButtons.RemoveWhere(button => button == null);
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (boundButtons.Add(button))
                button.onClick.AddListener(PlayClick);
    }

    private static void PlayClick() => Play(SfxType.Click);

    private void PlaySound(SfxType type)
    {
        SoundSo sound = settings != null ? settings.Get(type) : null;
        if (sound == null || sound.clip == null) return;

        AudioSource source = GetFreeSource();
        source.outputAudioMixerGroup = settings.MixerGroup;
        source.clip = sound.clip;
        source.loop = false;
        source.priority = sound.Priority;
        source.volume = sound.volume;
        source.pitch = sound.RandomPitch ? Random.Range(sound.MinPitch, sound.MaxPitch) : sound.pitch;
        source.panStereo = sound.stereoPan;
        source.spatialBlend = sound.SpatialBlend;
        source.Play();
    }

    private AudioSource GetFreeSource()
    {
        foreach (AudioSource source in sources)
            if (!source.isPlaying) return source;

        AudioSource created = gameObject.AddComponent<AudioSource>();
        created.playOnAwake = false;
        sources.Add(created);
        return created;
    }
}
