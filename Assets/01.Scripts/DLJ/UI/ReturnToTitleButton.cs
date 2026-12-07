using UnityEngine;
using UnityEngine.UI;

// 설정창의 "타이틀로" 버튼에 붙이면 타이틀 씬으로 이동함.
[RequireComponent(typeof(Button))]
public sealed class ReturnToTitleButton : MonoBehaviour
{
    private Button button;

    private void Awake() => button = GetComponent<Button>();

    private void OnEnable() => button.onClick.AddListener(ReturnToTitle);

    private void OnDisable() => button.onClick.RemoveListener(ReturnToTitle);

    private void ReturnToTitle()
    {
        button.interactable = false;
        TitleReturn.Load();
    }
}
