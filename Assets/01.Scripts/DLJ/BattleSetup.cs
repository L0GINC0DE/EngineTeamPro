using System.Collections.Generic;
using _01.Scripts.TAE;
using _01.Scripts.TAE.Managers;
using UnityEngine;

public class BattleSetup : MonoBehaviour
{
    private TurnManager TurnManager => TurnManager.Instance;
    [SerializeField] private List<BattleUnit> enemies = new();

    private void Start()
    {
        if (TurnManager == null) return;

        var flow = FindFirstObjectByType<StageFlow>();
        if (flow != null)
        {
            StageSO stage = flow.CurrentStage;
            if (stage.bossPrefab != null)
            {
                var spawn = enemies[0].transform;
                var boss = Instantiate(stage.bossPrefab, spawn.position, spawn.rotation);
                boss.EnableManagedTurns();
                foreach (var enemy in enemies) enemy.gameObject.SetActive(false);
                enemies.Clear();
                if (!boss.TryGetComponent(out BattleUnit unit)) unit = boss.gameObject.AddComponent<BattleUnit>();
                unit.type = UnitType.Boss;
                boss.gameObject.SetActive(true);
                enemies.Add(unit);
            }
            enemies[0].name = stage.stageName;
        }
        TurnManager.AddTurn(enemies);
        TurnManager.StartTurn();
    }
}
