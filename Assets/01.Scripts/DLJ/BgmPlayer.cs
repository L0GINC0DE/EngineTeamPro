using csiimnida.CSILib.SoundManager.RunTime;
using UnityEngine;
using UnityEngine.Audio;

// 씬 전환에도 유지되는 BGM 전용 플레이어. 필요할 때 자동 생성(DDOL).
// SoundManager.PlaySound는 정지/교체가 없어서 BGM은 여기서 관리.
public sealed class BgmPlayer : MonoBehaviour
{
    private static BgmPlayer instance;

    private AudioSource source;
    private SoundSo current;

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
    }

    private void OnDestroy()
    {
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
        // 같은 BGM이면 재시작하지 않음 (패배 후 재도전 등).
        if (sound == current && source.isPlaying) return;

        current = sound;
        source.clip = sound.clip;
        source.loop = true;
        source.priority = sound.Priority;
        source.volume = sound.volume;
        source.pitch = sound.pitch;
        source.panStereo = sound.stereoPan;
        source.spatialBlend = sound.SpatialBlend;
        source.Play();
    }

    public void Stop()
    {
        current = null;
        source.Stop();
    }
}
