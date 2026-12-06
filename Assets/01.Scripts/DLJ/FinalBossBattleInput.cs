using _01.Scripts.TAE.Managers;
using UnityEngine;
using UnityEngine.InputSystem;

// Final boss scene: no battle UI. Pressing J on the player's turn attacks with the given weapon data,
// and any canvas left in the scene is kept from drawing.
public class FinalBossBattleInput : MonoBehaviour
{
    [SerializeField] private Player player;
    [Tooltip("Weapon data used for the J attack (damage, timing multiplier, attack motion).")]
    [SerializeField] private PlayableUISO weaponStats;
    [SerializeField] private Canvas battleCanvas;
    [SerializeField] private PlayerUIManager uiManager;

    [Header("Rear-view stand-in")]
    [Tooltip("The visible player. The battle Player is moved onto it and its own sprites are hidden.")]
    [SerializeField] private SpriteRenderer playerStandIn;

    private readonly AttackAction attack = new();
    private Canvas[] canvases;
    private SpriteRenderer[] playerSprites;

    private void Start()
    {
        if (uiManager != null) uiManager.enabled = false;
        if (battleCanvas != null) canvases = battleCanvas.GetComponentsInChildren<Canvas>(true);

        if (player != null && playerStandIn != null)
        {
            Vector3 center = playerStandIn.bounds.center;
            player.transform.position = new Vector3(center.x, center.y, player.transform.position.z);
        }
    }

    private void Update()
    {
        if (player == null || weaponStats == null || !player.CanAct) return;
        if (Keyboard.current?.jKey.wasPressedThisFrame != true) return;

        player.DefenseStats.isDefending = false;
        attack.PlayAction(player, weaponStats);
    }

    private void LateUpdate()
    {
        // Equipment entrances and cooldown overlays can add canvases or re-enable them, so keep them off.
        if (canvases != null)
            foreach (Canvas canvas in canvases)
                if (canvas != null) canvas.enabled = false;

        if (player != null && playerStandIn != null)
        {
            playerSprites = player.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer sprite in playerSprites)
                if (sprite != null) sprite.forceRenderingOff = true;
        }
    }
}
