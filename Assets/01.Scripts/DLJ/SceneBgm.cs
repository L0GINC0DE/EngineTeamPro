using csiimnida.CSILib.SoundManager.RunTime;
using UnityEngine;
using UnityEngine.Audio;

// 씬에 배치하면 시작할 때 지정한 BGM을 BgmPlayer로 재생. (title, ending 등 스테이지 밖 씬용)
public sealed class SceneBgm : MonoBehaviour
{
    [SerializeField] private SoundSo bgm;
    [SerializeField] private AudioMixerGroup mixerGroup;

    private void Start() => BgmPlayer.Instance.Play(bgm, mixerGroup);
}
