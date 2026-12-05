using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

public sealed class PlayerWeaponAnimation : MonoBehaviour
{
    internal const float AttackDelay = 0.3f;
    private const float HoverAmplitude = 0.06f;
    private const float HoverPeriod = 1.8f;
    private const float SwordFadeInDuration = 0.16f;
    private const float SwordWindupDuration = 0.15f;
    private const float SwordTravelDuration = 0.28f;
    private const float SwordImpactDelay = 0.02f;
    private const float SwordFadeOutDuration = 0.12f;
    private const float HammerDropDuration = 0.2f;
    //private const float HammerImpactHold = 0.05f;
    private const float HammerExitDuration = 0.34f;
    private const float RestFlameViewportMargin = 0.055f;

    [SerializeField] private Transform swordAttackPos;
    [SerializeField] private Transform swordAttackEndPos;
    [SerializeField] private Animator swordSlashEffect;
    [SerializeField] private Transform hammerAttackPos;
    [SerializeField] private Animator hammerCrackEffect;
    [SerializeField] private ActVoiceEffect_DLJ actVoiceEffect;
    [SerializeField] private Animator restFlameEffect;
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
    private Sequence swordTravel;
    private Sequence hammerDrop;
    private Color weaponRestColor;
    private Vector3 summonOrigin;
    private Vector3 equippedPosition;
    private float hoverElapsed;

    internal bool IsPlaying => attack != null;

    private void Awake()
    {
        weaponAnimator = GetComponent<Animator>();
        weaponRenderer = GetComponent<SpriteRenderer>();
        summonOrigin = transform.localPosition;
    }

    internal void Equip(UIType type, Sprite sprite, Vector2 offset)
    {
        if (restPose.HasValue) CancelAttack();
        idleSprite = sprite;
        swordIdle = type == UIType.Attack;
        equippedPosition = summonOrigin + (Vector3)offset;
        transform.localPosition = equippedPosition;
        hoverElapsed = 0f;
        ShowIdle();
    }

    internal void HideSelection()
    {
        ResetHover();
        idleSprite = null;
        swordIdle = false;
        if (!restPose.HasValue) ShowIdle();
    }

    private void LateUpdate()
    {
        if (idleSprite == null || IsPlaying) return;

        hoverElapsed = Mathf.Repeat(hoverElapsed + Time.deltaTime, HoverPeriod);
        float height = Mathf.Sin(hoverElapsed * (2f * Mathf.PI / HoverPeriod)) * HoverAmplitude;
        transform.localPosition = equippedPosition + Vector3.up * height;
    }

    private void ResetHover()
    {
        if (idleSprite == null || IsPlaying) return;
        transform.localPosition = equippedPosition;
        hoverElapsed = 0f;
    }

    private void ShowIdle()
    {
        if (!swordIdle || !SpriteAnimation.PlayState(weaponAnimator, "Base Layer.SwordIdle"))
            SpriteAnimation.ShowSprite(weaponRenderer, weaponAnimator, idleSprite);
    }

    internal void PlayAttack(UIType? type, Transform target, Func<bool> applyHit, bool waitForBody)
    {
        CancelAttack();
        ResetHover();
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
        Sprite swordSprite = type == UIType.Attack && swordIdle ? idleSprite : null;
        Sprite hammerSprite = type == UIType.TextBar ? idleSprite : null;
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
            if (type == UIType.Act && actVoiceEffect != null && weaponRenderer != null && target != null)
                actVoiceEffect.Spawn(weaponRenderer, target);
            if (type == UIType.Heal && restFlameEffect != null && target != null)
                PlayRestFlame(target);
            if (applyHit?.Invoke() != true) return;
            ShakeOnce();
            onAttackImpact.Invoke();
        };

        if (type is UIType.Attack or UIType.TextBar)
        {
            if (weaponRenderer != null)
            {
                weaponRestColor = weaponRenderer.color;
                if (swordSprite != null && swordAttackPos != null && swordAttackEndPos != null)
                    swordTravel = StartSwordTravel(swordSprite);
                else if (hammerSprite != null && hammerAttackPos != null && target != null)
                    hammerDrop = StartHammerDrop(hammerSprite, target);
            }

            Sequence motion = swordTravel ?? hammerDrop;
            if (motion != null)
            {
                restPose = rest;
                yield return motion.WaitForCompletion();
                HideSelection();
            }
            else OnWeaponImpact();
            FinishAttack();
            yield break;
        }

        if (weaponRenderer == null || !SpriteAnimation.PlayState(weaponAnimator, "Base Layer.Attack_" + type))
        {
            attack = null;
            flight = null;
            OnWeaponImpact();
            yield break;
        }

        restPose = rest;
        if (flight != null)
            yield return flight.Play(weaponAnimator, weaponRenderer, rest.position, type == UIType.Setting, ShakeOnce);
        while (weaponRenderer != null && weaponAnimator != null && weaponAnimator.isActiveAndEnabled &&
            !weaponAnimator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Ready"))
            yield return null;
        FinishAttack();
    }

    private Sequence StartHammerDrop(Sprite sprite, Transform target)
    {
        transform.SetPositionAndRotation(hammerAttackPos.position, Quaternion.Euler(0f, 0f, -180f));
        SpriteAnimation.ShowSprite(weaponRenderer, weaponAnimator, sprite);
        float dropDistance = Mathf.Max(0f, weaponRenderer.bounds.min.y - target.position.y + 1f);
        return DOTween.Sequence().SetAutoKill(false)
            .Append(transform.DOMoveY(transform.position.y - dropDistance, HammerDropDuration).SetEase(Ease.OutCirc))
            .AppendCallback(PlayHammerImpact)
            //.AppendInterval(HammerImpactHold)
            .Append(transform.DOMove(new Vector3(0.9f, 0.75f, 0f), HammerExitDuration)
                .SetRelative().SetEase(Ease.OutQuad))
            .Join(transform.DORotate(new Vector3(0f, 0f, -220f), HammerExitDuration, RotateMode.WorldAxisAdd)
                .SetEase(Ease.OutSine))
            .Join(weaponRenderer.DOFade(0f, HammerExitDuration).SetEase(Ease.InQuad));
    }

    private void PlayHammerImpact()
    {
        if (hammerCrackEffect != null)
        {
            Bounds bounds = weaponRenderer.bounds;
            var contact = new Vector3(bounds.center.x, bounds.min.y, transform.position.z);
            PlayImpactEffect(hammerCrackEffect, contact, Quaternion.identity);
        }
        OnWeaponImpact();
    }

    private Sequence StartSwordTravel(Sprite sprite)
    {
        transform.SetPositionAndRotation(swordAttackPos.position, Quaternion.Euler(new Vector3(0, 0, -80f)));
        SpriteAnimation.ShowSprite(weaponRenderer, weaponAnimator, sprite);
        weaponRenderer.color = new Color(weaponRestColor.r, weaponRestColor.g, weaponRestColor.b, 0f);

        return DOTween.Sequence().SetAutoKill(false)
            .Append(weaponRenderer.DOFade(weaponRestColor.a, SwordFadeInDuration).SetEase(Ease.OutSine))
            .AppendInterval(SwordWindupDuration)
            .Append(transform.DOMove(swordAttackEndPos.position, SwordTravelDuration).SetEase(Ease.OutCirc))
            .Append(weaponRenderer.DOFade(0f, SwordFadeOutDuration).SetEase(Ease.InSine))
            .InsertCallback(SwordFadeInDuration + SwordWindupDuration + SwordImpactDelay, PlaySwordImpact);
    }

    private void PlaySwordImpact()
    {
        if (swordSlashEffect != null)
        {
            Vector2 direction = swordAttackEndPos.position - swordAttackPos.position;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, direction);
            PlayImpactEffect(swordSlashEffect, transform.position, rotation);
        }
        OnWeaponImpact();
    }

    private void PlayImpactEffect(Animator prefab, Vector3 position, Quaternion rotation)
    {
        Animator effect = Instantiate(prefab, position, rotation);
        effect.Update(0f);
        Destroy(effect.gameObject, effect.GetCurrentAnimatorStateInfo(0).length);
    }

    private void PlayRestFlame(Transform target)
    {
        Vector3 position = target.position;
        var visual = target.GetComponentInChildren<SpriteRenderer>();
        if (visual != null && visual.sprite != null)
        {
            Bounds bounds = visual.bounds;
            position.x = bounds.center.x;
            position.y = bounds.min.y;

            var camera = Camera.main;
            if (camera != null)
            {
                Vector3 viewport = camera.WorldToViewportPoint(position);
                float visibleX = Mathf.Clamp(viewport.x, RestFlameViewportMargin, 1f - RestFlameViewportMargin);
                if (visibleX != viewport.x)
                {
                    viewport.x = visibleX;
                    position.x = Mathf.Clamp(camera.ViewportToWorldPoint(viewport).x, bounds.min.x, bounds.max.x);
                }
            }
        }
        PlayImpactEffect(restFlameEffect, position, Quaternion.identity);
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
        if (swordTravel != null || hammerDrop != null)
        {
            swordTravel?.Kill();
            hammerDrop?.Kill();
            swordTravel = null;
            hammerDrop = null;
            if (weaponRenderer != null) weaponRenderer.color = weaponRestColor;
        }
        if (restPose is not Pose rest) return;
        restPose = null;
        transform.SetLocalPositionAndRotation(rest.position, rest.rotation);
        ShowIdle();
    }

    private void OnDisable()
    {
        CancelAttack();
        ResetHover();
    }
}
