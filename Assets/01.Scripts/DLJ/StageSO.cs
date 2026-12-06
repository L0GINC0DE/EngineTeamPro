using csiimnida.CSILib.SoundManager.RunTime;
using UnityEngine;

[CreateAssetMenu(menuName = "DLJ/Stage", fileName = "Stage")]
public sealed class StageSO : ScriptableObject
{
    public string stageName;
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
