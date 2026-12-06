using _01.Scripts.TAE;
using _01.Scripts.TAE.Managers;
using UnityEngine;

public class BattleSetup : MonoBehaviour
{
    private TurnManager TurnManager => TurnManager.Instance;
    [SerializeField] private BattleUnit enemy;
    [SerializeField] private BattleTutorialView_DLJ tutorialView;

    private void Start()
    {
        if (TurnManager == null) return;

        var flow = FindFirstObjectByType<StageFlow>();
        StageSO stage = flow != null ? flow.CurrentStage : null;
        if (stage != null)
        {
            if (stage.bossPrefab != null)
            {
                var spawn = enemy.transform;
                var boss = Instantiate(stage.bossPrefab, spawn.position, spawn.rotation);
                boss.transform.parent = TurnManager.GetComponent<PlayerTurnPresentation>().BattleUnits[1];
                spawn.gameObject.SetActive(false);
                if (!boss.TryGetComponent(out BattleUnit unit)) 
                    unit = boss.gameObject.AddComponent<BattleUnit>();
                unit.type = UnitType.Boss;
                boss.gameObject.SetActive(true);
                enemy = unit;
            }
            enemy.name = stage.stageName;
        }
        if (enemy != null)
        {
            if (enemy.TryGetComponent(out KTH_Boss managedBoss))
                managedBoss.EnableManagedTurns();

            if ((managedBoss != null || enemy.type == UnitType.Boss) && !enemy.TryGetComponent<BossHitShake_DLJ>(out _))
                enemy.gameObject.AddComponent<BossHitShake_DLJ>();
        }
        if (tutorialView != null && stage != null && stage.Tutorial != null)
        {
            tutorialView.SetTutorial(stage.Tutorial, flow.TutorialProgress);
            TurnManager.BeforeEnemyAttack = tutorialView.PlayParryLeadIn;
            TurnManager.AfterEnemyTurn = tutorialView.PlayFirstTurnEnd;
        }
        TurnManager.AddTurn(enemy);
        TurnManager.StartTurn();
    }
}
