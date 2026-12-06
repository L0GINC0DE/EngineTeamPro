using UnityEngine;

// 배틀이 아닌 스테이지 씬에 선택적으로 배치. Complete()가 호출되면 StageFlow가 다음으로 진행.
// 이 컴포넌트가 없으면 StageFlow는 씬이 스스로 다른 씬을 로드할 때까지 기다림.
public sealed class StageSceneComplete : MonoBehaviour
{
    [Tooltip("켜면 씬 시작 후 이 시간(초)이 지나면 자동으로 완료. 0 이하면 사용 안 함.")]
    [SerializeField] private float autoCompleteAfter;

    public bool IsComplete { get; private set; }

    private void Start()
    {
        if (autoCompleteAfter > 0f) Invoke(nameof(Complete), autoCompleteAfter);
    }

    public void Complete() => IsComplete = true;
}
