using csiimnida.CSILib.SoundManager.RunTime;
using UnityEngine;

[CreateAssetMenu(menuName = "DLJ/Stage", fileName = "Stage")]
public sealed class StageSO : ScriptableObject
{
    public string stageName;
    [Tooltip("끄면 배틀 없이 battleScene을 로드하고, 씬의 StageSceneComplete가 완료될 때까지 대기.")]
    public bool isBattle = true;
    public string battleScene = "PlayerTest";
    public KTH_Boss bossPrefab;
    public PlayableUISO[] rewards;

    public string travelScene = string.Empty;

    [SerializeField] private BattleTutorialSO tutorial;

    [Header("Battle Ambience")]
    [SerializeField] private SoundSo bgm;
    [SerializeField] private SoundSo travelBgm;
    [Tooltip("Aseprite로 임포트된 배경 프리팹 (레이어 묶음 통째로).")]
    [SerializeField] private GameObject background;

    public BattleTutorialSO Tutorial => tutorial;
    public SoundSo Bgm => bgm;
    public SoundSo TravelBgm => travelBgm;
    public GameObject Background => background;
}
