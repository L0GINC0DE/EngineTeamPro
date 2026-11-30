using UnityEngine;
using UnityEngine.U2D.Animation;

public class PlayerAppearance : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private PlayerWeaponAnimation weapon;

    [SerializeField] private Vector2 attackOffset;
    [SerializeField] private Vector2 defendOffset;
    [SerializeField] private Vector2 actOffset;
    [SerializeField] private Vector2 healOffset;
    [SerializeField] private Vector2 healthbarOffset;
    [SerializeField] private Vector2 settingOffset;
    [SerializeField] private Vector2 textbarOffset;

    private Animator bodyAnimator;
    private UIType? selectedBody;
    private string capeState;
    public PlayerWeaponAnimation Weapon => weapon;
    internal bool IsCapePlaying => capeState != null;

    private void Awake()
    {
        if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
        bodyAnimator = bodyRenderer.GetComponent<Animator>();
    }

    public void ShowBody(UIType type)
    {
        Sprite sprite = GetComponent<SpriteLibrary>().GetSprite("Body", type.ToString());
        if (sprite == null) return;
        selectedBody = type;
        if (capeState == null && !SpriteAnimation.PlayState(bodyAnimator, "Base Layer." + type))
            SpriteAnimation.ShowSprite(bodyRenderer, bodyAnimator, sprite);
    }

    public void ShowWeapon(UIType type)
    {
        if (Weapon == null) return;
        Sprite sprite = GetComponent<SpriteLibrary>().GetSprite("Weapon", type.ToString());
        if (sprite == null) return;
        Vector2 offset = type switch
        {
            UIType.Attack => attackOffset,
            UIType.Defend => defendOffset,
            UIType.Act => actOffset,
            UIType.Heal => healOffset,
            UIType.HealthBar => healthbarOffset,
            UIType.Setting => settingOffset,
            UIType.TextBar => textbarOffset,
            _ => Vector2.zero
        };
        Weapon.Equip(type, sprite, offset);
    }

    public void HideSelection()
    {
        selectedBody = null;
        if (capeState == null) SpriteAnimation.ShowSprite(bodyRenderer, bodyAnimator, null);
        if (Weapon != null) Weapon.HideSelection();
    }

    internal bool PlayCape()
    {
        string state = selectedBody.HasValue && selectedBody != UIType.Attack
            ? "Base Layer.CapeFlare_" + selectedBody : "Base Layer.CapeFlare";
        if (!SpriteAnimation.PlayState(bodyAnimator, state)) return false;
        capeState = state;
        return true;
    }

    private void LateUpdate()
    {
        if (capeState != null && (bodyAnimator == null || !bodyAnimator.isActiveAndEnabled ||
            !bodyAnimator.GetCurrentAnimatorStateInfo(0).IsName(capeState)))
            RestoreBody();
    }

    private void RestoreBody()
    {
        capeState = null;
        if (selectedBody is UIType type) ShowBody(type);
        else SpriteAnimation.ShowSprite(bodyRenderer, bodyAnimator, null);
    }

    private void OnDisable()
    {
        if (Weapon != null) Weapon.CancelAttack();
        if (capeState != null) RestoreBody();
    }
}

internal static class SpriteAnimation
{
    internal static void ShowSprite(SpriteRenderer renderer, Animator animator, Sprite sprite)
    {
        if (animator != null) animator.enabled = false;
        if (renderer != null) renderer.sprite = sprite;
    }

    internal static bool PlayState(Animator animator, string stateName)
    {
        if (animator == null || !animator.gameObject.activeInHierarchy || animator.runtimeAnimatorController == null)
            return false;

        int hash = Animator.StringToHash(stateName);
        bool wasEnabled = animator.enabled;
        animator.enabled = true;
        if (!animator.HasState(0, hash))
        {
            animator.enabled = wasEnabled;
            return false;
        }
        animator.Play(hash, 0, 0f);
        animator.Update(0f);
        return true;
    }
}
