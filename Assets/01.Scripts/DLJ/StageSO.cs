using UnityEngine;

[CreateAssetMenu(menuName = "DLJ/Stage", fileName = "Stage")]
public sealed class StageSO : ScriptableObject
{
    public string stageName;
    public string battleScene = "PlayerTest";
    public KTH_Boss bossPrefab;
    public PlayableUISO[] rewards;

    public string travelScene = string.Empty;

    [SerializeField] private BattleTutorialSO_DLJ tutorial;

    public BattleTutorialSO_DLJ Tutorial => tutorial;
}
