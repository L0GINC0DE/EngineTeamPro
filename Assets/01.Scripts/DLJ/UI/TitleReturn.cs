using DLJ.SceneTransitions;
using UnityEngine;

// 어디서든 타이틀로 돌아갈 때 쓰는 공용 진입점.
public static class TitleReturn
{
    public const string TitleScene = "title";

    public static void Load()
    {
        Time.timeScale = 1f;
        var flow = Object.FindFirstObjectByType<StageFlow>();
        if (flow != null) Object.Destroy(flow.gameObject);
        SceneFade.LoadScene(TitleScene);
    }
}
