using DG.Tweening;
using TMPro;
using UnityEngine;

public sealed class PlayerStatsView_DLJ : MonoBehaviour
{
    [SerializeField] private TMP_Text attackValue;
    [SerializeField] private TMP_Text defenseValue;
    [SerializeField] private TMP_Text utilityValue;

    private (int Attack, int Defense, int Utility)? displayedStats;
    private CanvasGroup canvasGroup;
    private float visibleAlpha;
    private Tween fadeIn;

    private void Awake()
    {
        if (!TryGetComponent(out canvasGroup)) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        visibleAlpha = canvasGroup.alpha;
    }

    private void OnEnable()
    {
        canvasGroup.alpha = 0f;
        fadeIn = canvasGroup.DOFade(visibleAlpha, PlayerUIManager.EquipmentRevealDuration)
            .SetUpdate(UpdateType.Late, true).SetEase(Ease.OutSine).OnKill(() => fadeIn = null);
    }

    private void OnDisable() => fadeIn?.Kill();

    internal void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
    }

    internal void SetEquipment(PlayableUI body, PlayableUI weapon)
    {
        int attack = weapon != null ? weapon.Attack : 0;
        int defense = (body != null ? body.Defend : 0) + (weapon != null ? weapon.Defend : 0);
        int utility = body != null && body.UISo != null ? body.UISo.utility : 0;
        var stats = (attack, defense, utility);
        if (displayedStats == stats) return;

        displayedStats = stats;
        if (attackValue != null) attackValue.text = $": {attack}";
        if (defenseValue != null) defenseValue.text = $": {defense}";
        if (utilityValue != null) utilityValue.text = $": {utility}";
    }
}
