using _01.Scripts.TAE;
using _01.Scripts.TAE.Managers;
using UnityEngine;

// Lights whoever's turn it is: the player's spotlight brightens on the player's turn and the boss's on
// the boss's turn, while the other one dims. Both dim when the battle is over.
public class TurnSpotlight : MonoBehaviour
{
    [SerializeField] private SpriteRenderer playerSpotlight;
    [SerializeField] private SpriteRenderer bossSpotlight;
    [SerializeField] private BattleUnit boss;
    [SerializeField, Range(0f, 1f)] private float litAlpha = 1f;
    [SerializeField, Range(0f, 1f)] private float dimAlpha = .12f;
    [SerializeField, Min(0.01f)] private float fadeDuration = .25f;

    private void Start()
    {
        SetAlpha(playerSpotlight, dimAlpha);
        SetAlpha(bossSpotlight, dimAlpha);
    }

    private void LateUpdate()
    {
        TurnManager turns = TurnManager.Instance;
        BattleUnit current = turns != null && turns.isActiveAndEnabled && !turns.BattleEnded ? turns.CurrentUnit : null;
        bool bossTurn = current != null && current == boss;
        bool playerTurn = current != null && turns.IsPlayerTurn;

        float step = Time.deltaTime / fadeDuration;
        Fade(playerSpotlight, playerTurn ? litAlpha : dimAlpha, step);
        Fade(bossSpotlight, bossTurn ? litAlpha : dimAlpha, step);
    }

    private static void Fade(SpriteRenderer sprite, float target, float step)
    {
        if (sprite == null) return;
        Color color = sprite.color;
        color.a = Mathf.MoveTowards(color.a, target, step);
        sprite.color = color;
    }

    private static void SetAlpha(SpriteRenderer sprite, float alpha)
    {
        if (sprite == null) return;
        Color color = sprite.color;
        color.a = alpha;
        sprite.color = color;
    }
}
