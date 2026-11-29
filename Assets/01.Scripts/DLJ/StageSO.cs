using UnityEngine;

[CreateAssetMenu(menuName = "DLJ/Stage", fileName = "Stage")]
public sealed class StageSO : ScriptableObject
{
    public string stageName;
    public string battleScene = "PlayerTest";
    public KTH_Boss bossPrefab;
    public PlayableUISO[] rewards;

    public string travelScene = "TestMove";
    public float exitX = 22f;
    [Min(0.1f)] public float scrollSpeed = 2f;
}
