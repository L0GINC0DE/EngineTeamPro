using System.Collections;
using _01.Scripts.TAE.Agents;
using DG.Tweening;
using DLJ.SceneTransitions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FinalBossVictoryView : MonoBehaviour
{
    private const string EndingScene = "Assets/00.Scenes/Bchera/00.Scene/ending.unity";
    private const float WhiteHoldSeconds = 2f;
    private const float DarkenSeconds = 3f;
    private const float MessageSeconds = 3f;

    [SerializeField] private Canvas overlay;
    [SerializeField] private Image background;
    [SerializeField] private TMP_Text message;
    [SerializeField] private HealthModule playerHealth;

    private HealthModule bossHealth;
    private StageFlow campaign;
    private bool started;

    internal void Bind(HealthModule health, StageFlow flow)
    {
        if (bossHealth != null) bossHealth.OnDead -= Begin;
        bossHealth = health;
        campaign = flow;
        if (bossHealth != null) bossHealth.OnDead += Begin;
    }

    private void OnDestroy() => Bind(null, null);

    private void Begin()
    {
        if (started || !isActiveAndEnabled || playerHealth == null || playerHealth.IsDead) return;

        started = true;
        StartCoroutine(Play());
    }

    private IEnumerator Play()
    {
        background.color = Color.white;
        message.gameObject.SetActive(false);
        overlay.enabled = true;
        yield return new WaitForSecondsRealtime(WhiteHoldSeconds);

        yield return background.DOColor(Color.black, DarkenSeconds).SetEase(Ease.Linear)
            .SetUpdate(true).SetLink(gameObject).WaitForCompletion();

        message.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(MessageSeconds);

        while (campaign != null && campaign.CurrentStage != null && playerHealth != null && !playerHealth.IsDead)
            yield return null;

        if (playerHealth == null || playerHealth.IsDead)
        {
            overlay.enabled = false;
            yield break;
        }

        var ending = SceneFade.LoadScene(EndingScene);
        yield return ending;
        if (!ending.Succeeded) overlay.enabled = false;
    }
}
