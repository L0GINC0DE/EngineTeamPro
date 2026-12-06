using System.Collections;
using System.Collections.Generic;
using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Combat.Patterns;
using _01.Scripts.TAE.Managers;
using _01.Scripts.TAE.Players;
using _01.Scripts.TAE.Systems;
using Bchera;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class StageFlow : MonoBehaviour, ISaveable
{
    [SerializeField] private StageSO[] stages;
    [SerializeField] private PlayableUISO[] startingUI;
    [SerializeField] private List<PlayableUISO> ownedUI = new();

    public StageSO CurrentStage { get; private set; }
    internal BattleTutorialView_DLJ.Progress TutorialProgress { get; private set; }
    public bool IsUIUnlocked(UIType type) => ownedUI.Exists(ui => ui != null && ui.uiType == type);

    private int entryHP;
    private int maxHP;
    private int stageIndex;
    private bool resumeTravel;
    private readonly Dictionary<PlayableUISO, int> owned = new();
    private SaveManager saveManager;

    private static bool continueRequested;
    public UIType EquippedUI { get; private set; } = UIType.HealthBar;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConnectTitle()
    {
        continueRequested = false;
        TitleUI.CheckContinueAvailable = () =>
        {
            SaveManager manager = SaveManager.Instance;
            manager.ResetData();
            manager.Load();
            return manager.CurrentData.Has("stageIndex") && !manager.CurrentData.Get("flowComplete", false);
        };
        TitleUI.SelectContinueMode = value => continueRequested = value;
    }

    public void SelectUI(UIType type)
    {
        EquippedUI = type;
        saveManager.Save();
    }

    private IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        saveManager = SaveManager.Instance;
        DontDestroyOnLoad(saveManager.gameObject);
        saveManager.Register(this);
        ownedUI.Clear();
        foreach (PlayableUISO ui in startingUI)
            if (ui != null && owned.TryAdd(ui, 0)) ownedUI.Add(ui);

        if (continueRequested) saveManager.Load();
        else saveManager.ResetData();
        continueRequested = false;

        for (; stageIndex < stages.Length;)
        {
            StageSO stage = stages[stageIndex];
            CurrentStage = stage;
            if (!resumeTravel)
            {
                TutorialProgress = stage.Tutorial != null ? new BattleTutorialView_DLJ.Progress() : null;
                yield return Battle(owned);
                foreach (PlayableUISO reward in stage.rewards)
                    if (reward != null && owned.TryAdd(reward, 0)) ownedUI.Add(reward);
                resumeTravel = true;
                saveManager.Save();
            }
            if (!string.IsNullOrEmpty(stage.travelScene))
                yield return Travel();
            resumeTravel = false;
            stageIndex++;
            saveManager.Save();
        }
        Destroy(gameObject);
    }

    public void Save(SaveData data)
    {
        data.Set("stageIndex", stageIndex);
        data.Set("resumeTravel", resumeTravel);
        data.Set("entryHP", entryHP);
        data.Set("maxHP", maxHP);
        data.Set("equippedUI", EquippedUI);
        data.Set("flowComplete", stageIndex >= stages.Length);
        var stacks = new Dictionary<UIType, int>();
        foreach (var item in owned)
            stacks[item.Key.uiType] = item.Value;
        data.Set("ownedUI", stacks);
    }

    public void Load(SaveData data)
    {
        stageIndex = Mathf.Clamp(data.Get("stageIndex", 0), 0, stages.Length);
        resumeTravel = data.Get("resumeTravel", false);
        entryHP = data.Get("entryHP", 0);
        maxHP = data.Get("maxHP", 0);
        EquippedUI = data.Get("equippedUI", UIType.HealthBar);
        var stacks = data.Get<Dictionary<UIType, int>>("ownedUI");
        if (stacks == null) return;

        for (int i = 0; i < stageIndex + (resumeTravel && stageIndex < stages.Length ? 1 : 0); i++)
            foreach (PlayableUISO reward in stages[i].rewards)
                if (reward != null && owned.TryAdd(reward, 0)) ownedUI.Add(reward);

        foreach (PlayableUISO ui in ownedUI)
            if (stacks.TryGetValue(ui.uiType, out int count)) owned[ui] = count;
    }

    private void OnDestroy()
    {
        if (saveManager != null) saveManager.Unregister(this);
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
