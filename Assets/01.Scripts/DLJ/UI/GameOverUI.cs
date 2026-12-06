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

    private void Awake()
    {
        playerHealth.OnDead += Show;
        gameObject.SetActive(false);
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

    private void Show()
    {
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
        Time.timeScale = 1f;
        retryButton.interactable = false;
        titleButton.interactable = false;
        var flow = FindFirstObjectByType<StageFlow>();
        if (flow != null) Destroy(flow.gameObject);
        SceneFade.LoadScene("title");
    }
}
