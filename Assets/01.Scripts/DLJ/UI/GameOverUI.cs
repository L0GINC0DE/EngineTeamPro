using _01.Scripts.TAE.Agents;
using DLJ.SceneTransitions;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameOverUI : MonoBehaviour
{
    [SerializeField] private HealthModule playerHealth;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button titleButton;

    public bool RetryRequested { get; private set; }

    private bool shown;

    // 씬에서 비활성으로 시작하면 Awake가 Show()의 SetActive(true) 시점에 처음 돌기 때문에, 그때는 숨기지 않음.
    private void Awake()
    {
        if (playerHealth != null) playerHealth.OnDead += Show;
        if (!shown) gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        retryButton.onClick.AddListener(Retry);
        titleButton.onClick.AddListener(ReturnToTitle);
    }

    private void OnDisable()
    {
        retryButton.onClick.RemoveListener(Retry);
        titleButton.onClick.RemoveListener(ReturnToTitle);
    }

    private void OnDestroy()
    {
        if (playerHealth != null) playerHealth.OnDead -= Show;
    }

    public void Show()
    {
        if (shown) return;
        shown = true;
        Time.timeScale = 0f;
        gameObject.SetActive(true);
        retryButton.Select();
    }

    private void Retry()
    {
        if (RetryRequested) return;
        RetryRequested = true;
        Time.timeScale = 1f;
        retryButton.interactable = false;
        titleButton.interactable = false;

        var flow = FindFirstObjectByType<StageFlow>();
        if (flow == null || flow.CurrentStage == null)
            SceneFade.LoadScene(gameObject.scene.path);
    }

    private void ReturnToTitle()
    {
        retryButton.interactable = false;
        titleButton.interactable = false;
        TitleReturn.Load();
    }
}
