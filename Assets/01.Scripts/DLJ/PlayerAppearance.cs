using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.U2D.Animation;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteLibrary), typeof(SpriteRenderer))]
public class PlayerAppearance : MonoBehaviour
{
    private const float WeaponAttackDelay = 0.3f;
    private const float SettingFlightEndNormalizedTime = 0.3f;
    private const float SettingReturnStartNormalizedTime = 0.7f;
    private static readonly int ReadyHash = Animator.StringToHash("Base Layer.Ready");
    private static readonly int CapeFlareHash = Animator.StringToHash("Base Layer.CapeFlare");
    private static readonly int SwordIdleHash = Animator.StringToHash("Base Layer.SwordIdle");
    private static readonly int SettingAttackHash = Animator.StringToHash("Base Layer.Attack_Setting");
    private static readonly int ShieldThrowHash = Animator.StringToHash("Base Layer.ShieldThrow");
    private static readonly int ShieldHitHash = Animator.StringToHash("Base Layer.ShieldHit");
    private static readonly int ShieldReturnHash = Animator.StringToHash("Base Layer.ShieldReturn");

    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private SpriteRenderer weaponRenderer;
    [SerializeField] private Vector2 swordAttackOffset;
    [SerializeField] private UnityEvent onAttackShake = new();
    [SerializeField] private UnityEvent onAttackImpact = new();

    [SerializeField] private Vector2 attackOffset;
    [SerializeField] private Vector2 defendOffset;
    [SerializeField] private Vector2 actOffset;
    [SerializeField] private Vector2 healOffset;
    [SerializeField] private Vector2 healthbarOffset;
    [SerializeField] private Vector2 settingOffset;
    [SerializeField] private Vector2 textbarOffset;

    private SpriteLibrary spriteLibrary;
    private Animator bodyAnimator;
    private Animator weaponAnimator;
    private UIType? selectedBody;
    private int bodyAttackStateHash;
    private UIType? selectedWeapon;
    private Sprite selectedWeaponSprite;
    private Coroutine pendingWeaponAttack;
    private Pose? weaponRestPose;
    private (Transform target, Vector3 lastPosition, Vector3 origin)? weaponFlight;
    private Func<bool> applyAttackHit;
    private bool attackImpactQueued;
    private bool attackShakePlayed;

    private void Awake()
    {
        spriteLibrary = GetComponent<SpriteLibrary>();
        if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();

        bodyAnimator = bodyRenderer.GetComponent<Animator>();
        if (weaponRenderer != null)
            weaponAnimator = weaponRenderer.GetComponent<Animator>();
    }

    private void LateUpdate()
    {
        if (bodyAttackStateHash != 0 && (bodyAnimator == null || !bodyAnimator.isActiveAndEnabled ||
            bodyAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash != bodyAttackStateHash))
            StopBodyAttack();

        if (weaponRestPose is not Pose restPose) return;
        if (weaponRenderer == null || weaponAnimator == null || !weaponAnimator.isActiveAndEnabled)
        {
            StopWeaponAttack();
            return;
        }

        AnimatorStateInfo state = weaponAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != ReadyHash) UpdateWeaponFlight(state, restPose.position);

        // Animation Events run before the weapon's world position is updated.
        if (attackImpactQueued) PlayAttackImpact();
        if (state.fullPathHash == ReadyHash) StopWeaponAttack();
    }

    public void QueueAttackImpact()
    {
        if (applyAttackHit != null) attackImpactQueued = true;
    }

    private void PlayAttackImpact()
    {
        attackImpactQueued = false;
        Func<bool> hit = applyAttackHit;
        applyAttackHit = null;
        if (hit?.Invoke() != true) return;
        PlayAttackShake();
        onAttackImpact.Invoke();
    }

    private void PlayAttackShake()
    {
        if (attackShakePlayed) return;
        attackShakePlayed = true;
        onAttackShake.Invoke();
    }

    private void UpdateWeaponFlight(AnimatorStateInfo state, Vector3 restPosition)
    {
        if (weaponFlight is not { } flight) return;

        int stateHash = state.fullPathHash;
        float time = state.normalizedTime;
        bool returning = stateHash == ShieldReturnHash
            || (stateHash == SettingAttackHash && time >= SettingReturnStartNormalizedTime);
        if (!returning && flight.target != null) flight.lastPosition = flight.target.position;
        weaponFlight = flight;

        float progress = 0f;
        if (stateHash == SettingAttackHash)
            progress = returning ? (1f - time) / (1f - SettingReturnStartNormalizedTime) : time / SettingFlightEndNormalizedTime;
        else if (stateHash == ShieldThrowHash) progress = time;
        else if (stateHash == ShieldHitHash) progress = 1f;
        else if (stateHash == ShieldReturnHash) progress = 1f - time;

        Transform weapon = weaponRenderer.transform;
        Vector3 origin = flight.origin;
        if (returning)
            origin = weapon.parent != null ? weapon.parent.TransformPoint(restPosition) : restPosition;
        Vector3 destination = flight.lastPosition;
        destination.z = origin.z;
        weapon.position = Vector3.Lerp(origin, destination, progress);
        if (stateHash == SettingAttackHash && !returning && progress >= 0.5f && applyAttackHit != null)
            PlayAttackShake();
    }

    private void OnDisable()
    {
        CancelPendingWeaponAttack();
        StopBodyAttack();
        StopWeaponAttack();
        applyAttackHit = null;
        attackImpactQueued = false;
    }

    public void ShowBody(UIType type)
    {
        Sprite sprite = spriteLibrary.GetSprite("Body", type.ToString());
        if (sprite == null || bodyRenderer == null) return;

        selectedBody = type;
        if (bodyAttackStateHash == 0 && !PlayState(bodyAnimator, Animator.StringToHash($"Base Layer.{type}")))
            ShowStaticSprite(bodyRenderer, bodyAnimator, sprite);
    }

    public void ShowWeapon(UIType type)
    {
        Sprite sprite = spriteLibrary.GetSprite("Weapon", type.ToString());
        if (sprite == null || weaponRenderer == null) return;

        RestoreWeaponPose();
        selectedWeapon = type;
        selectedWeaponSprite = sprite;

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
        weaponRenderer.transform.localPosition += (Vector3)offset;
        ShowSelectedWeapon();
    }

    public void HideSelection()
    {
        selectedBody = null;
        if (bodyAttackStateHash == 0) ShowStaticSprite(bodyRenderer, bodyAnimator, null);

        selectedWeapon = null;
        selectedWeaponSprite = null;
        if (!weaponRestPose.HasValue) ShowSelectedWeapon();
    }

    public IEnumerator PlayAttack(UIType? weaponType, Transform target, Func<bool> applyHit)
    {
        if (!isActiveAndEnabled) return null;

        CancelPendingWeaponAttack();
        StopWeaponAttack();
        applyAttackHit = applyHit;
        attackImpactQueued = false;
        attackShakePlayed = false;
        int attackStateHash = selectedBody is UIType body && body != UIType.Attack
            ? Animator.StringToHash($"Base Layer.CapeFlare_{body}")
            : CapeFlareHash;
        bool startedBody = PlayState(bodyAnimator, attackStateHash);
        if (startedBody) bodyAttackStateHash = attackStateHash;

        if (weaponType is UIType type)
        {
            (Transform target, Vector3 position)? flightTarget = null;
            if ((type is UIType.Setting or UIType.Defend) && target != null)
                flightTarget = (target, target.position);

            if (startedBody)
                pendingWeaponAttack = StartCoroutine(PlayWeaponAttackAfterDelay(type, flightTarget));
            else
                PlayWeaponAttack(type, flightTarget);
        }
        else
        {
            PlayAttackImpact();
        }

        return WaitForAttack();
    }

    private IEnumerator WaitForAttack()
    {
        while (bodyAttackStateHash != 0 || pendingWeaponAttack != null || weaponRestPose.HasValue || Time.timeScale == 0f)
            yield return null;
    }

    private IEnumerator PlayWeaponAttackAfterDelay(UIType type, (Transform target, Vector3 position)? flightTarget)
    {
        yield return new WaitForSeconds(WeaponAttackDelay);
        pendingWeaponAttack = null;
        PlayWeaponAttack(type, flightTarget);
    }

    private void CancelPendingWeaponAttack()
    {
        if (pendingWeaponAttack == null) return;
        StopCoroutine(pendingWeaponAttack);
        pendingWeaponAttack = null;
    }

    private void StopBodyAttack()
    {
        if (bodyAttackStateHash == 0) return;
        bodyAttackStateHash = 0;
        if (selectedBody is UIType type)
            ShowBody(type);
        else
            ShowStaticSprite(bodyRenderer, bodyAnimator, null);
    }

    private void PlayWeaponAttack(UIType type, (Transform target, Vector3 position)? flightTarget)
    {
        if (!isActiveAndEnabled) return;
        if (weaponRenderer == null)
        {
            PlayAttackImpact();
            return;
        }

        Transform weapon = weaponRenderer.transform;
        var restPose = new Pose(weapon.localPosition, weapon.localRotation);
        if (!PlayState(weaponAnimator, Animator.StringToHash($"Base Layer.Attack_{type}")))
        {
            PlayAttackImpact();
            return;
        }

        weaponRestPose = restPose;
        if (flightTarget is { } aim)
            weaponFlight = (aim.target, aim.position, weapon.position);
        if (type == UIType.Attack)
            weapon.localPosition += (Vector3)swordAttackOffset;
    }

    private void StopWeaponAttack()
    {
        if (RestoreWeaponPose()) ShowSelectedWeapon();
    }

    private bool RestoreWeaponPose()
    {
        if (weaponRestPose is not Pose restPose) return false;
        weaponRestPose = null;
        weaponFlight = null;
        applyAttackHit = null;
        attackImpactQueued = false;
        if (weaponRenderer != null)
            weaponRenderer.transform.SetLocalPositionAndRotation(restPose.position, restPose.rotation);
        return true;
    }

    private void ShowSelectedWeapon()
    {
        if (selectedWeapon != UIType.Attack || !PlayState(weaponAnimator, SwordIdleHash))
            ShowStaticSprite(weaponRenderer, weaponAnimator, selectedWeaponSprite);
    }

    private static void ShowStaticSprite(SpriteRenderer renderer, Animator animator, Sprite sprite)
    {
        if (animator != null) animator.enabled = false;
        if (renderer != null) renderer.sprite = sprite;
    }

    private static bool PlayState(Animator animator, int state)
    {
        if (animator == null || !animator.gameObject.activeInHierarchy || animator.runtimeAnimatorController == null)
            return false;

        bool wasEnabled = animator.enabled;
        animator.enabled = true;
        if (!animator.HasState(0, state))
        {
            animator.enabled = wasEnabled;
            return false;
        }

        animator.Play(state, 0, 0f);
        animator.Update(0f);
        return true;
    }
}
