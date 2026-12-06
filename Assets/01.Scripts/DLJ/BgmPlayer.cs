using csiimnida.CSILib.SoundManager.RunTime;
using DLJ.SceneTransitions;
using UnityEngine;
using UnityEngine.Audio;

// 씬 전환에도 유지되는 BGM 전용 플레이어. 필요할 때 자동 생성(DDOL).
// SoundManager.PlaySound는 정지/교체가 없어서 BGM은 여기서 관리.
// 씬 전환(SceneFade)이 시작되면 페이드 아웃, 새 BGM은 페이드 인.
public sealed class BgmPlayer : MonoBehaviour
{
    private const float FadeInSeconds = 1f;
    private const float FadeOutSeconds = 0.5f;

    private static BgmPlayer instance;

    private AudioSource source;
    private SoundSo current;
    private SoundSo next;
    private float targetVolume;
    private float fadeSpeed;
    private bool switching;

    public static BgmPlayer Instance
    {
        get
        {
            if (instance != null) return instance;
            instance = new GameObject(nameof(BgmPlayer)).AddComponent<BgmPlayer>();
            DontDestroyOnLoad(instance.gameObject);
            return instance;
        }
    }

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        SceneFade.TransitionStarted += OnTransitionStarted;
    }

    private void OnDestroy()
    {
        SceneFade.TransitionStarted -= OnTransitionStarted;
        if (instance == this) instance = null;
    }

    // mixerGroup이 null이면 기존 출력 그룹 유지.
    public void Play(SoundSo sound, AudioMixerGroup mixerGroup = null)
    {
        if (sound == null || sound.clip == null)
        {
            Stop();
            return;
        }
        if (mixerGroup != null) source.outputAudioMixerGroup = mixerGroup;

        // 같은 BGM이면 처음부터 다시 틀지 않고 이어서 볼륨만 복구 (패배 후 재도전 등).
        if (sound == current && source.isPlaying)
        {
            switching = false;
            next = null;
            FadeTo(sound.volume, FadeInSeconds);
            return;
        }

        next = sound;
        if (source.isPlaying && source.volume > 0.001f)
        {
            // 이전 곡을 줄인 뒤 교체.
            switching = true;
            FadeTo(0f, FadeOutSeconds);
        }
        else
        {
            StartNext();
        }
    }

    public void Stop()
    {
        next = null;
        switching = false;
        current = null;
        FadeTo(0f, FadeOutSeconds);
    }

    private void OnTransitionStarted(float seconds)
    {
        if (!source.isPlaying) return;
        switching = false;
        next = null;
        FadeTo(0f, Mathf.Max(0.05f, seconds));
    }

    private void StartNext()
    {
        current = next;
        next = null;
        switching = false;
        source.clip = current.clip;
        source.priority = current.Priority;
        source.pitch = current.pitch;
        source.panStereo = current.stereoPan;
        source.spatialBlend = current.SpatialBlend;
        source.volume = 0f;
        source.Play();
        FadeTo(current.volume, FadeInSeconds);
    }

    private void FadeTo(float volume, float seconds)
    {
        targetVolume = volume;
        fadeSpeed = Mathf.Abs(source.volume - volume) / Mathf.Max(0.01f, seconds);
    }

    // 일시정지(timeScale 0) 중에도 페이드되도록 unscaled 시간 사용.
    private void Update()
    {
        if (!Mathf.Approximately(source.volume, targetVolume))
            source.volume = Mathf.MoveTowards(source.volume, targetVolume, fadeSpeed * Time.unscaledDeltaTime);

        if (source.volume > 0f || targetVolume > 0f) return;
        if (switching && next != null) StartNext();
        else if (source.isPlaying && current == null) source.Stop();
    }
}
