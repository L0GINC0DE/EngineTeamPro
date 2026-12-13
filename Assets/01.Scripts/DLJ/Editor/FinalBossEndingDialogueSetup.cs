using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// FinalBoss 씬에 RPG 씬의 대사창을 복사해 엔딩 대사용으로 연결하는 1회성 세팅 도구.
public static class FinalBossEndingDialogueSetup
{
    private const string FinalBossScene = "Assets/00.Scenes/DLJ/FinalBoss.unity";
    private const string RPGScene = "Assets/00.Scenes/DLJ/RPGScene.unity";
    private const string DialogueAsset = "Assets/04.So/DLJ/FinalBossEndingDialogue.asset";
    private const string CopyName = "Ending Dialogue Canvas";

    [MenuItem("DLJ/Setup/FinalBoss Ending Dialogue")]
    private static void Setup()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene finalBoss = EditorSceneManager.OpenScene(FinalBossScene, OpenSceneMode.Single);
        Scene rpg = EditorSceneManager.OpenScene(RPGScene, OpenSceneMode.Additive);
        try
        {
            var victory = FindIn<FinalBossVictoryView>(finalBoss);
            var source = FindIn<RPGDialogueView>(rpg);
            if (victory == null || source == null)
            {
                Debug.LogError("[DLJ] FinalBossVictoryView 또는 RPGDialogueView를 찾지 못했어.");
                return;
            }

            var old = finalBoss.GetRootGameObjects().FirstOrDefault(go => go.name == CopyName);
            if (old != null) Object.DestroyImmediate(old);

            var copy = Object.Instantiate(source.gameObject);
            copy.name = CopyName;
            SceneManager.MoveGameObjectToScene(copy, finalBoss);
            var view = copy.GetComponent<RPGDialogueView>();
            ConfigureView(view, finalBoss);
            ConfigureCanvas(copy, victory);
            WireVictory(victory, view, LoadOrCreateDialogue());

            EditorSceneManager.MarkSceneDirty(finalBoss);
            EditorSceneManager.SaveScene(finalBoss);
            Debug.Log("[DLJ] FinalBoss 엔딩 대사 세팅 완료.", copy);
        }
        finally
        {
            EditorSceneManager.CloseScene(rpg, true);
        }
    }

    private static void ConfigureView(RPGDialogueView view, Scene scene)
    {
        var so = new SerializedObject(view);
        so.FindProperty("dialogue").objectReferenceValue = null; // 씬 시작 시 자동 재생 방지
        so.FindProperty("playerInput").objectReferenceValue = FindIn<PlayerInput>(scene);
        so.ApplyModifiedPropertiesWithoutUndo();

        var window = (RectTransform)so.FindProperty("dialogueWindow").objectReferenceValue;
        var keep = new[]
        {
            window,
            so.FindProperty("portrait").objectReferenceValue as Component,
            so.FindProperty("speakerText").objectReferenceValue as Component,
            so.FindProperty("bodyText").objectReferenceValue as Component,
        }.Where(c => c != null).Select(c => c.transform).ToArray();

        // 대사창과 관계없는 RPG 씬 UI는 제거.
        foreach (Transform child in view.transform.Cast<Transform>().ToArray())
            if (!keep.Any(k => k.IsChildOf(child)))
                Object.DestroyImmediate(child.gameObject);

        window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0f);
        window.gameObject.SetActive(false);
    }

    private static void ConfigureCanvas(GameObject copy, FinalBossVictoryView victory)
    {
        var overlay = (Canvas)new SerializedObject(victory).FindProperty("overlay").objectReferenceValue;
        var canvas = copy.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = Mathf.Min(short.MaxValue, (overlay != null ? overlay.sortingOrder : 0) + 1);
    }

    private static void WireVictory(FinalBossVictoryView victory, RPGDialogueView view, RPGDialogueSO dialogue)
    {
        var so = new SerializedObject(victory);
        so.FindProperty("dialogueView").objectReferenceValue = view;
        so.FindProperty("endingDialogue").objectReferenceValue = dialogue;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RPGDialogueSO LoadOrCreateDialogue()
    {
        var asset = AssetDatabase.LoadAssetAtPath<RPGDialogueSO>(DialogueAsset);
        if (asset != null) return asset;

        asset = ScriptableObject.CreateInstance<RPGDialogueSO>();
        AssetDatabase.CreateAsset(asset, DialogueAsset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    private static T FindIn<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<T>(true)).FirstOrDefault();
}
