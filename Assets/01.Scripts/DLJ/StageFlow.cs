using System.Collections;
using System.Collections.Generic;
using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Managers;
using _01.Scripts.TAE.Players;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class StageFlow : MonoBehaviour
{
    [SerializeField] private StageSO[] stages;
    [SerializeField] private PlayableUISO[] startingUI;

    public StageSO CurrentStage { get; private set; }
    private int entryHP;
    private int maxHP;
    private string status;

    private IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        var owned = new HashSet<PlayableUISO>(startingUI);
        foreach (StageSO stage in stages)
        {
            CurrentStage = stage;
            yield return Battle(owned);
            owned.UnionWith(stage.rewards);
            if (!string.IsNullOrEmpty(stage.travelScene))
                yield return Travel();
        }
        status = "모든 스테이지 클리어";
    }

    private IEnumerator Battle(HashSet<PlayableUISO> owned)
    {
        while (true)
        {
            status = CurrentStage.stageName;
            yield return SceneManager.LoadSceneAsync(CurrentStage.battleScene);
            var player = FindFirstObjectByType<Player>();
            var health = player.BattleUnit.HealthCompo;
            if (maxHP == 0) SaveHealth(health);
            health.RestoreCheckpointHealth(maxHP, entryHP);
            foreach (var ui in FindObjectsByType<PlayableUI>(FindObjectsSortMode.None))
                if (!owned.Contains(ui.UISo)) ui.gameObject.SetActive(false);

            var turns = TurnManager.Instance;
            yield return new WaitUntil(() => turns.BattleEnded);
            if (!health.IsDead)
            {
                SaveHealth(health);
                yield break;
            }
        }
    }

    private IEnumerator Travel()
    {
        while (true)
        {
            status = "자동 횡스크롤";
            yield return SceneManager.LoadSceneAsync(CurrentStage.travelScene);
            var player = FindFirstObjectByType<PlatformPlayer>();
            // 몸의 기본 체력을 적용하는 PlatformPlayer.Start 이후에 복원.
            yield return null;
            var health = player.HealthCompo;
            health.RestoreCheckpointHealth(maxHP, entryHP);
            var cameraRig = FindFirstObjectByType<CinemachineCamera>();
            var view = Camera.main;
            transform.position = player.transform.position;
            cameraRig.Follow = transform;
            transform.DOMoveX(CurrentStage.exitX, CurrentStage.scrollSpeed)
                .SetSpeedBased().SetEase(Ease.Linear).SetLink(cameraRig.gameObject);

            while (!health.IsDead && player.transform.position.y > -9f &&
                   view.WorldToViewportPoint(player.transform.position).x >= 0f)
            {
                if (transform.position.x >= CurrentStage.exitX && player.transform.position.x >= CurrentStage.exitX)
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

    private void OnGUI() => GUI.Box(new Rect(12, 12, 190, 30), status);
}
