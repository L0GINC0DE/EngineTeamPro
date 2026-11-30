using System;
using System.Collections.Generic;
using System.Linq;
using _01.Scripts.TAE.Managers;
using _01.Scripts.TAE.Players;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class CampaignValidation
{
    private static IEnumerator<bool> checks;
    private static double deadline;

    static CampaignValidation()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("DLJ.StageTest", false)) return;
            SessionState.EraseBool("DLJ.StageTest");
            Application.runInBackground = true;
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            checks = Run();
            deadline = EditorApplication.timeSinceStartup + 120;
            EditorApplication.update += Tick;
        };
    }

    public static void Test()
    {
        EditorSceneManager.OpenScene("Assets/00.Scenes/DLJ/MainGameFlow.unity");
        SessionState.SetBool("DLJ.StageTest", true);
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.isPaused) EditorApplication.isPaused = false;
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.timeSinceStartup >= deadline)
            {
                var runner = Object.FindFirstObjectByType<PlatformPlayer>();
                throw new TimeoutException($"Scene {SceneManager.GetActiveScene().name}, frame {Time.frameCount}, "
                    + $"position {runner?.transform.position}, HP {runner?.HealthCompo.CurrentHealth}");
            }
            if (checks.MoveNext()) return;
            Debug.Log("DLJ_STAGE_FLOW_PASS");
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    private static IEnumerator<bool> Run()
    {
        int expectedHP = 50;
        var owned = new HashSet<UIType> { UIType.Attack, UIType.Setting, UIType.HealthBar };
        foreach (string stageName in new[] { "방어", "휴식", "행동 · 대사창", "최종 보스" })
        {
            var flow = Object.FindFirstObjectByType<StageFlow>();
            Player player;
            do { yield return true; player = Object.FindFirstObjectByType<Player>(); }
            while (player == null || !player.CanAct || flow.CurrentStage.stageName != stageName);
            // Allow the scene-loading coroutine to apply the checkpoint.
            int frame = Time.frameCount;
            while (Time.frameCount <= frame + 2) yield return true;
            var enemy = TurnManager.Instance.GetFirstLivingEnemy();
            Require(enemy.name == stageName, "Wrong boss: " + enemy.name);
            Debug.Log("Checking stage: " + stageName);
            var buttons = Object.FindObjectsByType<PlayableUI>(FindObjectsSortMode.None);
            Require(owned.SetEquals(buttons.Select(b => b.UISo.uiType)), "Wrong inventory: " + stageName);
            var health = player.BattleUnit.HealthCompo;
            Require(health.CurrentHealth == expectedHP, "Battle checkpoint HP: " + stageName);
            if (stageName == "방어")
            {
                health.TakeDamage(health.MaxHealth, Vector3.zero);
                while (player != null) yield return true;
                do { yield return true; player = Object.FindFirstObjectByType<Player>(); }
                while (player == null || !player.CanAct);
                health = player.BattleUnit.HealthCompo;
                Require(health.CurrentHealth == expectedHP, "Battle retry lost entry HP");
                enemy = TurnManager.Instance.GetFirstLivingEnemy();
            }
            health.TakeDamage(1, Vector3.zero);
            expectedHP--;
            int travelMaxHP = health.MaxHealth;
            enemy.HealthCompo.TakeDamage(enemy.HealthCompo.MaxHealth, Vector3.zero);
            var stage = flow.CurrentStage;
            foreach (var reward in stage.rewards) owned.Add(reward.uiType);
            if (string.IsNullOrEmpty(stage.travelScene))
            {
                frame = Time.frameCount;
                while (Time.frameCount <= frame + 3) yield return true;
                Require(TurnManager.Instance.BattleEnded && health.CurrentHealth > 0, "Final clear failed");
                continue;
            }
            PlatformPlayer runner;
            do { yield return true; runner = Object.FindFirstObjectByType<PlatformPlayer>(); }
            while (runner == null);
            frame = Time.frameCount;
            while (Time.frameCount <= frame + 2) yield return true;
            Require(runner.HealthCompo.CurrentHealth == travelMaxHP, "Travel entry should start at full HP");
            Debug.Log("Travel checkpoint: " + stageName);
            if (stageName == "방어")
            {
                runner.HealthCompo.TakeDamage(travelMaxHP, Vector3.zero);
                while (runner != null) yield return true;
                do { yield return true; runner = Object.FindFirstObjectByType<PlatformPlayer>(); }
                while (runner == null);
                frame = Time.frameCount;
                while (Time.frameCount <= frame + 2) yield return true;
                Require(runner.HealthCompo.CurrentHealth == travelMaxHP, "Travel retry should start at full HP");
                Debug.Log("Travel retry restored");
            }
            var body = runner.GetComponent<Rigidbody2D>();
            var rig = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineCamera>();
            Require(rig == null || rig.Follow != flow.transform, "Travel scene should control its camera");
            runner.HealthCompo.TakeDamage(2, Vector3.zero);
            expectedHP = travelMaxHP - 2;
            var exit = Object.FindFirstObjectByType<StageTravelExit>();
            Require(exit != null, "Missing travel exit: " + stageName);
            body.position = exit.GetComponent<BoxCollider2D>().bounds.center;
            while (runner != null) yield return true;
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
