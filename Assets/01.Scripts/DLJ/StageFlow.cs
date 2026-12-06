using System.Collections;
using System.Collections.Generic;
using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Combat.Patterns;
using _01.Scripts.TAE.Managers;
using _01.Scripts.TAE.Players;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class StageFlow : MonoBehaviour
{
    [SerializeField] private StageSO[] stages;
    [SerializeField] private PlayableUISO[] startingUI;
    [SerializeField] private List<PlayableUISO> ownedUI = new();

    public StageSO CurrentStage { get; private set; }
    internal BattleTutorialView_DLJ.Progress TutorialProgress { get; private set; }
    public bool IsUIUnlocked(UIType type) => ownedUI.Exists(ui => ui != null && ui.uiType == type);

    private int entryHP;
    private int maxHP;

    private IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        var owned = new Dictionary<PlayableUISO, int>();
        ownedUI.Clear();
        foreach (PlayableUISO ui in startingUI)
            if (ui != null && owned.TryAdd(ui, 0)) ownedUI.Add(ui);
        foreach (StageSO stage in stages)
        {
            CurrentStage = stage;
            TutorialProgress = stage.Tutorial != null ? new BattleTutorialView_DLJ.Progress() : null;
            yield return Battle(owned);
            foreach (PlayableUISO reward in stage.rewards)
                if (reward != null && owned.TryAdd(reward, 0)) ownedUI.Add(reward);
            if (!string.IsNullOrEmpty(stage.travelScene))
                yield return Travel();
        }
    }

    private IEnumerator Battle(Dictionary<PlayableUISO, int> owned)
    {
        while (true)
        {
            yield return SceneManager.LoadSceneAsync(CurrentStage.battleScene);
            Player player = FindFirstObjectByType<Player>();
            HealthModule health = player.BattleUnit.HealthCompo;
            if (maxHP == 0) SaveHealth(health);
            health.RestoreCheckpointHealth(maxHP, entryHP);
            PlayableUI[] battleUI = FindObjectsByType<PlayableUI>(FindObjectsSortMode.None);
            foreach (PlayableUI ui in battleUI)
            {
                if (ui.UISo != null && owned.TryGetValue(ui.UISo, out int stacks))
                    ui.SetDestructionStacks(stacks);
                else ui.gameObject.SetActive(false);
            }

            TurnManager turns = TurnManager.Instance;
            do { yield return null; }
            while (!turns.BattleEnded);
            if (!health.IsDead)
            {
                if (player.TryGetComponent(out BattleTutorialView_DLJ tutorial) && tutorial.HasTutorial)
                    yield return tutorial.PlayVictory();
                SaveHealth(health);
                foreach (PlayableUI ui in battleUI)
                    if (ui != null && ui.UISo != null && owned.ContainsKey(ui.UISo))
                        owned[ui.UISo] = ui.DestructionStacks;
                yield break;
            }
        }
    }

    private IEnumerator Travel()
    {
        while (true)
        {
            yield return SceneManager.LoadSceneAsync(CurrentStage.travelScene);
            if (FindFirstObjectByType<RunPlayer>() is RunPlayer runner)
            {
                PatternManager patterns = FindFirstObjectByType<PatternManager>();
                if (patterns == null)
                {
                    Debug.LogError($"Travel scene '{CurrentStage.travelScene}' is missing a PatternManager.", this);
                    yield break;
                }

                yield return null;
                yield return new WaitUntil(() => runner.HealthCompo.IsDead || patterns.IsComplete);
                if (!runner.HealthCompo.IsDead)
                    yield break;

                Time.timeScale = 1f;
                continue;
            }

            PlatformPlayer player = FindFirstObjectByType<PlatformPlayer>();
            // 플레이어 기본 체력을 적용하는 PlatformPlayer.Start 이후에 복원.
            yield return null;
            HealthModule health = player.HealthCompo;
            health.RestoreCheckpointHealth(maxHP, maxHP);
            Camera view = Camera.main;
            Transform playerTransform = player.transform;
            StageTravelExit exit = FindFirstObjectByType<StageTravelExit>();
            if (exit == null)
                Debug.LogWarning($"Travel scene '{CurrentStage.travelScene}' is missing a StageTravelExit.", this);

            while (!health.IsDead)
            {
                Vector3 position = playerTransform.position;
                if (position.y <= -9f || view.WorldToViewportPoint(position).x < 0f)
                    break;

                if (exit != null && exit.Contains(position))
                {
                    SaveHealth(health);
                    yield break;
                }
                yield return null;
            }
            Time.timeScale = 1f;
        }
    }

    private void SaveHealth(HealthModule health)
    {
        maxHP = health.MaxHealth;
        entryHP = health.CurrentHealth;
    }
}
