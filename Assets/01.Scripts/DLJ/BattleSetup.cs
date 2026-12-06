using System.Collections;
using _01.Scripts.TAE;
using _01.Scripts.TAE.Managers;
using UnityEngine;

public class BattleSetup : MonoBehaviour
{
    private TurnManager TurnManager => TurnManager.Instance;
    [SerializeField] private BattleUnit enemy;
    [SerializeField] private BattleTutorialView tutorialView;
    [SerializeField] private EnemyHealthBar enemyHealthBar;
    [SerializeField] private FinalBossVictoryView finalBossVictory;
    [SerializeField] private FinalBossDialogueView finalBossDialogue;

    private IEnumerator Start()
    {
        if (TurnManager == null) yield break;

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
            // Every phase of the boss must follow the turn order, not just the first one.
            KTH_Boss managedBoss = null;
            foreach (KTH_Boss phase in enemy.GetComponents<KTH_Boss>())
            {
                phase.EnableManagedTurns();
                managedBoss ??= phase;
            }

            if ((managedBoss != null || enemy.type == UnitType.Boss) && !enemy.TryGetComponent<BossHitShake>(out _))
                enemy.gameObject.AddComponent<BossHitShake>();
            enemy.HealthCompo.OnHitEvent.AddListener(() => SfxPlayer.Play(SfxType.EnemyHit));
        }
        if (tutorialView != null && stage != null && stage.Tutorial != null)
        {
            tutorialView.SetTutorial(stage.Tutorial, flow.TutorialProgress);
            TurnManager.BeforeEnemyAttack = tutorialView.PlayParryLeadIn;
            TurnManager.AfterEnemyTurn = tutorialView.PlayFirstTurnEnd;
        }
        if (enemy != null && enemyHealthBar != null) enemyHealthBar.Bind(enemy.HealthCompo);
        if (enemy != null && finalBossVictory != null) finalBossVictory.Bind(enemy.HealthCompo, flow);
        TurnManager.AddTurn(enemy);
        while (finalBossDialogue != null && finalBossDialogue.IsPlayingOpening) yield return null;
        TurnManager.StartTurn();
    }
}
