using csiimnida.CSILib.SoundManager.RunTime;
using UnityEngine;
using UnityEngine.Audio;

public enum SfxType
{
    Click,
    Hit,
    Parry,
    EnemyHit
}

// 게임 공용 효과음 목록. Resources/GameSfx 에 두면 SfxPlayer가 자동으로 불러옴.
[CreateAssetMenu(menuName = "DLJ/Game Sfx", fileName = "GameSfx")]
public sealed class GameSfxSO : ScriptableObject
{
    public const string ResourcePath = "GameSfx";

    [SerializeField] private AudioMixerGroup mixerGroup;
    [SerializeField] private SoundSo click;
    [SerializeField] private SoundSo hit;
    [SerializeField] private SoundSo parry;
    [SerializeField] private SoundSo enemyHit;

    public AudioMixerGroup MixerGroup => mixerGroup;

    public SoundSo Get(SfxType type) => type switch
    {
        SfxType.Click => click,
        SfxType.Hit => hit,
        SfxType.Parry => parry,
        SfxType.EnemyHit => enemyHit,
        _ => null
    };
}
