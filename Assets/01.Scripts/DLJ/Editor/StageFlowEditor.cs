using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(StageFlow))]
public sealed class StageFlowEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var flow = (StageFlow)target;
        using (new EditorGUI.DisabledScope(!flow.CanSkipCurrentStage))
        {
            if (GUILayout.Button("현재 스테이지 넘기기"))
                flow.SkipCurrentStage();
        }
    }

    public override bool RequiresConstantRepaint() => EditorApplication.isPlaying;
}
