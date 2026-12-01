using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public sealed class PlayerWeaponAnimation : MonoBehaviour
{
    internal const float AttackDelay = 0.3f;

    [SerializeField] private Vector2 swordAttackOffset;
    [SerializeField] private UnityEvent onAttackShake = new();
    [SerializeField] private UnityEvent onAttackImpact = new();

    private Animator weaponAnimator;
    private SpriteRenderer weaponRenderer;
    private Sprite idleSprite;
    private bool swordIdle;
    private IEnumerator attack;
    private Pose? restPose;
    private Action impact;
    private WeaponFlight flight;

    internal bool IsPlaying => attack != null;

    private void Awake()
    {
        weaponAnimator = GetComponent<Animator>();
        weaponRenderer = GetComponent<SpriteRenderer>();
    }

    internal void Equip(UIType type, Sprite sprite, Vector2 offset)
    {
        if (restPose.HasValue) CancelAttack();
        idleSprite = sprite;
        swordIdle = type == UIType.Attack;
        transform.localPosition += (Vector3)offset;
        ShowIdle();
    }

    internal void HideSelection()
    {
        idleSprite = null;
        swordIdle = false;
        if (!restPose.HasValue) ShowIdle();
    }

    private void ShowIdle()
    {
        if (!swordIdle || !SpriteAnimation.PlayState(weaponAnimator, "Base Layer.SwordIdle"))
            SpriteAnimation.ShowSprite(weaponRenderer, weaponAnimator, idleSprite);
    }

    internal void PlayAttack(UIType? type, Transform target, Func<bool> applyHit, bool waitForBody)
    {
        CancelAttack();
        if (type is UIType weaponType && isActiveAndEnabled)
        {
            attack = Play(weaponType, target, applyHit, waitForBody);
            StartCoroutine(attack);
        }
        else if (applyHit?.Invoke() == true)
        {
            onAttackShake.Invoke();
            onAttackImpact.Invoke();
        }
    }

    private IEnumerator Play(UIType type, Transform target, Func<bool> applyHit, bool waitForBody)
    {
        flight = target != null && (type == UIType.Defend || type == UIType.Setting)
            ? new WeaponFlight(target) : null;
        if (waitForBody) yield return new WaitForSeconds(AttackDelay);

        var rest = new Pose(transform.localPosition, transform.localRotation);
        bool shook = false;
        void ShakeOnce()
        {
            if (shook || applyHit == null) return;
            shook = true;
            onAttackShake.Invoke();
        }

        impact = () =>
        {
            if (flight != null) flight.PlaceAtTarget(transform);
            if (applyHit?.Invoke() != true) return;
            ShakeOnce();
            onAttackImpact.Invoke();
        };
        if (weaponRenderer == null || !SpriteAnimation.PlayState(weaponAnimator, "Base Layer.Attack_" + type))
        {
            attack = null;
            flight = null;
            OnWeaponImpact();
            yield break;
        }

        restPose = rest;
        if (type == UIType.Attack) transform.localPosition += (Vector3)swordAttackOffset;
        if (flight != null)
            yield return flight.Play(weaponAnimator, weaponRenderer, rest.position, type == UIType.Setting, ShakeOnce);
        while (weaponRenderer != null && weaponAnimator != null && weaponAnimator.isActiveAndEnabled &&
            !weaponAnimator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Ready"))
            yield return null;
        FinishAttack();
    }

    public void OnWeaponImpact()
    {
        Action hit = impact;
        impact = null;
        hit?.Invoke();
    }

    internal void CancelAttack()
    {
        if (attack == null) return;
        StopCoroutine(attack);
        FinishAttack();
    }

    private void FinishAttack()
    {
        attack = null;
        impact = null;
        flight?.Stop();
        flight = null;
        if (restPose is not Pose rest) return;
        restPose = null;
        transform.SetLocalPositionAndRotation(rest.position, rest.rotation);
        ShowIdle();
    }

    private void OnDisable() => CancelAttack();
}
