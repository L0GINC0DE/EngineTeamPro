using _01.Scripts.TAE;
using _01.Scripts.TAE.Managers;
using UnityEngine;

public class BattleSetup : MonoBehaviour
{
    private TurnManager TurnManager => TurnManager.Instance;
    [SerializeField] private BattleUnit enemy;

    private void Start()
    {
        if (TurnManager == null) return;

        var flow = FindFirstObjectByType<StageFlow>();
        if (flow != null)
        {
            StageSO stage = flow.CurrentStage;
            if (stage.bossPrefab != null)
            {
                var spawn = enemy.transform;
                var boss = Instantiate(stage.bossPrefab, spawn.position, spawn.rotation);
                boss.transform.parent = TurnManager.GetComponent<PlayerTurnPresentation>().BattleUnits[1];
                spawn.gameObject.SetActive(false);
                if (!boss.TryGetComponent(out BattleUnit unit)) unit = boss.gameObject.AddComponent<BattleUnit>();
                unit.type = UnitType.Boss;
                boss.gameObject.SetActive(true);
                enemy = unit;
            }
            enemy.name = stage.stageName;
        }
        if (enemy != null && enemy.TryGetComponent(out KTH_Boss managedBoss))
            managedBoss.EnableManagedTurns();
        TurnManager.AddTurn(enemy);
        TurnManager.StartTurn();
    }
}
