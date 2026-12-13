using System.Collections;
using System.Collections.Generic;
using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Combat.Patterns;
using _01.Scripts.TAE.Managers;
using _01.Scripts.TAE.Players;
using _01.Scripts.TAE.Systems;
using Bchera;
using DLJ.SceneTransitions;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public sealed class StageFlow : MonoBehaviour, ISaveable
{
    [SerializeField] private StageSO[] stages;
    [SerializeField] private PlayableUISO[] startingUI;
    [SerializeField] private List<PlayableUISO> ownedUI = new();
    [SerializeField] private AudioMixerGroup bgmMixerGroup;

    public StageSO CurrentStage { get; private set; }
    internal BattleTutorialView.Progress TutorialProgress { get; private set; }
    public bool IsUIUnlocked(UIType type) => ownedUI.Exists(ui => ui != null && ui.uiType == type);

    private int entryHP;
    private int maxHP;
    private int stageIndex;
    private bool resumeTravel;
    private readonly Dictionary<PlayableUISO, int> owned = new();
    private SaveManager saveManager;
    private SceneFade.LoadRequest sceneLoad;
    private bool restoreTimeOnLoad;
    private StageAmbience ambience;
    private string externallyLoadedScene;
    private BattleRecord battleRecord;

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

#if UNITY_EDITOR
    public bool CanSkipCurrentStage => Application.isPlaying && isActiveAndEnabled
        && CurrentStage != null && sceneLoad != null && sceneLoad.Succeeded;

    public void SkipCurrentStage()
    {
        if (!CanSkipCurrentStage) return;

        StopAllCoroutines();
        if (!resumeTravel) UnlockStageRewards(CurrentStage);
        AdvanceStage();

        Time.timeScale = 1f;
        restoreTimeOnLoad = true;
        StartCoroutine(RunStages());
    }
#endif

    private IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        ambience = new StageAmbience(bgmMixerGroup);
        battleRecord = new BattleRecord();
        saveManager = SaveManager.Instance;
        DontDestroyOnLoad(saveManager.gameObject);
        saveManager.Register(this);
        ownedUI.Clear();
        foreach (PlayableUISO ui in startingUI)
            if (ui != null && owned.TryAdd(ui, 0)) ownedUI.Add(ui);

        if (continueRequested) saveManager.Load();
        else saveManager.ResetData();
        continueRequested = false;

        yield return RunStages();
    }

    private IEnumerator RunStages()
    {
        for (; stageIndex < stages.Length;)
        {
            StageSO stage = stages[stageIndex];
            CurrentStage = stage;
            if (!resumeTravel)
            {
                TutorialProgress = stage.Tutorial != null ? new BattleTutorialView.Progress() : null;
                yield return stage.isBattle ? Battle(owned) : PlayScene();
                UnlockStageRewards(stage);
                resumeTravel = true;
                saveManager.Save();
            }
            if (!string.IsNullOrEmpty(stage.travelScene))
                yield return Travel();
            AdvanceStage();
        }
        CurrentStage = null;
        Destroy(gameObject);
    }

    private void UnlockStageRewards(StageSO stage)
    {
        foreach (PlayableUISO reward in stage.rewards)
            if (reward != null && owned.TryAdd(reward, 0)) ownedUI.Add(reward);
    }

    private void AdvanceStage()
    {
        resumeTravel = false;
        stageIndex++;
        entryHP = maxHP;
        saveManager.Save();
    }

    private IEnumerator LoadScene(string sceneName, Vector2? heartViewport = null)
    {
        string alreadyLoaded = externallyLoadedScene;
        externallyLoadedScene = null;
        if (alreadyLoaded == sceneName) yield break;

        sceneLoad = SceneFade.LoadScene(sceneName, heartViewport: heartViewport);
        yield return sceneLoad;
        if (!sceneLoad.Succeeded)
        {
            CurrentStage = null;
            StopAllCoroutines();
            yield break;
        }
        if (restoreTimeOnLoad)
        {
            restoreTimeOnLoad = false;
            Time.timeScale = 1f;
        }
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
            UnlockStageRewards(stages[i]);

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
            yield return LoadScene(CurrentStage.battleScene);
            ambience.ApplyStage(CurrentStage);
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
            while (!turns.BattleEnded && !health.IsDead);
            if (!health.IsDead)
            {
                // 보스 사망 연출 KTH_Boss가 끝날 때까지 기다리기
                KTH_Boss dyingBoss = FindFirstObjectByType<KTH_Boss>();
                while (dyingBoss != null && dyingBoss.IsDying) yield return null;

                if (player.TryGetComponent(out BattleTutorialView tutorial) && tutorial.HasTutorial)
                    yield return tutorial.PlayVictory();
                SaveHealth(health);
                battleRecord.RecordWin(CurrentStage, health.CurrentHealth);
                foreach (PlayableUI ui in battleUI)
                    if (ui != null && ui.UISo != null && owned.ContainsKey(ui.UISo))
                        owned[ui.UISo] = ui.DestructionStacks;
                yield break;
            }

            battleRecord.RecordDefeat(CurrentStage);
            var gameOver = FindFirstObjectByType<GameOverUI>(FindObjectsInactive.Include);
            if (gameOver != null)
            {
                // GameOver 오브젝트가 비활성으로 배치돼 있으면 OnDead 구독이 안 되므로 직접 띄움.
                gameOver.Show();
                yield return new WaitUntil(() => gameOver.RetryRequested);
            }
        }
    }

    // 배틀이 아닌 스테이지: StageSceneComplete가 있으면 그 신호를, 없으면 씬이 스스로 다른 씬으로 넘어갈 때까지 대기.
    private IEnumerator PlayScene()
    {
        yield return LoadScene(CurrentStage.battleScene);
        ambience.ApplyStage(CurrentStage);
        Scene stageScene = SceneManager.GetActiveScene();
        StageSceneComplete complete = FindFirstObjectByType<StageSceneComplete>();
        if (complete != null)
        {
            yield return new WaitUntil(() => complete == null || complete.IsComplete);
            yield break;
        }

        yield return new WaitUntil(() => SceneManager.GetActiveScene() != stageScene);
        // 씬이 직접 다음 씬을 로드했으니, 다음 스테이지가 같은 씬이면 다시 로드하지 않음.
        externallyLoadedScene = SceneManager.GetActiveScene().name;
    }

    private IEnumerator Travel()
    {
        Vector2? heartViewport = null;
        if (FindFirstObjectByType<Player>() is Player battlePlayer && Camera.main is Camera camera)
        {
            var body = battlePlayer.GetComponentInChildren<SpriteRenderer>();
            Vector3 center = body != null ? body.bounds.center : battlePlayer.transform.position;
            // 카메라 뷰포트(레터박스 영역) 좌표를 화면 전체 기준 좌표로 변환. SceneFade는 전체 화면 Overlay라서.
            Vector2 viewport = camera.WorldToViewportPoint(center);
            Rect rect = camera.rect;
            heartViewport = rect.position + Vector2.Scale(viewport, rect.size);
        }

        while (true)
        {
            yield return LoadScene(CurrentStage.travelScene, heartViewport);
            heartViewport = null;
            ambience.ApplyTravel(CurrentStage);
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
