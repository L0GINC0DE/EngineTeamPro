using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Managers;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[CustomEditor(typeof(StageFlow))]
public sealed class StageFlowEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        HealthModule health = null;
        StageSO stage = ((StageFlow)target).CurrentStage;
        if (Application.isPlaying && stage != null && SceneManager.GetActiveScene().name == stage.battleScene)
        {
            TurnManager turns = TurnManager.Instance;
            if (turns != null && turns.isActiveAndEnabled && !turns.BattleEnded)
                health = turns.GetFirstLivingEnemy()?.HealthCompo;
        }

        if (GUILayout.Button("현재 보스 죽이기"))
            health.TakeDamage(health.CurrentHealth, Vector3.zero);
    }

    public override bool RequiresConstantRepaint() => EditorApplication.isPlaying;
}
