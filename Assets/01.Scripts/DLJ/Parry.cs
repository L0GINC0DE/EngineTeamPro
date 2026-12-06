using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class Parry : MonoBehaviour
{
    // 시네머신 임펄스에 연결해서 사용
    public UnityEvent OnParryEvent = new();
    public event Action OnPressed;
    internal event Action OnPrepared;
    internal Func<bool> InterceptPress { private get; set; }
    internal Func<Action<bool>, bool> InterceptContact { private get; set; }

    [SerializeField] private KeyCode parryKey = KeyCode.J;
    [SerializeField, Min(0)] private float whiffLockout = 0.3f;
    [SerializeField, Min(0)] private float whiffWindow = 0.2f;
    [SerializeField] private KTH_ParryEffectSO parryEffect;
    [SerializeField, Min(0f)] private float parryShakeStrength = 0.08f;

    private static readonly CinemachineImpulseDefinition ParryShake = new()
    {
        ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
        ImpulseDuration = 0.14f,
        ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Custom,
        CustomImpulseShape = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(.25f, 1f),
            new Keyframe(.65f, -.7f), new Keyframe(1f, 0f))
    };

    private const float NoPress = float.NegativeInfinity;
    private float storedPress = NoPress;
    private float lockedUntil;
    private float bufferWindow;
    private int mashDepth;

    private readonly List<(float expiresAt, Action<bool> judge)> pending = new();

    public bool IsHolding => parryKey != KeyCode.None && Input.GetKey(parryKey);

    protected virtual void OnEnable() => OnParryEvent.AddListener(PlaySuccessFeedback);

    private void PlaySuccessFeedback()
    {
        SfxPlayer.Play(SfxType.Parry);
        if (parryShakeStrength > 0f)
            ParryShake.CreateEvent(transform.position, Vector3.right * parryShakeStrength);

        if (!TryGetComponent(out Player player)) return;
        player.PlayParryHitFeedback();
        var appearance = player.GetComponentInChildren<PlayerAppearance>();
        if (appearance != null && appearance.Weapon != null &&
            appearance.Weapon.TryGetComponent(out SpriteRenderer weapon))
            ParrySuccessOrb.Spawn(weapon);
    }

    protected virtual void Update()
    {
        if (parryKey != KeyCode.None && Input.GetKeyDown(parryKey)
            && (parryKey != KeyCode.J || !TryGetComponent(out Player player) || !player.IsOwnTurn))
            Press();

        ExpireContacts(Time.time);
        ExpirePress(Time.time);
    }

    protected virtual void OnDisable()
    {
        OnParryEvent.RemoveListener(PlaySuccessFeedback);
        storedPress = NoPress;
        lockedUntil = 0;
        bufferWindow = 0;
        mashDepth = 0;

        while (pending.Count > 0)
            ResolveContact(0, false);
    }

    public void Press()
    {
        if (!isActiveAndEnabled || InterceptPress?.Invoke() == true || Time.timeScale == 0) return;
        float now = Time.time;
        ExpireContacts(now);
        ExpirePress(now);
        if (!isActiveAndEnabled || now < lockedUntil) return;

        bool mashing = mashDepth > 0;
        NotifyPress();
        if (mashing || !isActiveAndEnabled) return;

        if (pending.Count > 0)
            ResolveContact(0, true);
        else if (storedPress != NoPress)
        {
            Whiff(now);
        }
        else
        {
            storedPress = now;
        }
    }

    private void NotifyPress()
    {
        if (TryGetComponent(out Player player) && player.isActiveAndEnabled && !player.IsOwnTurn
            && player.BattleUnit != null && player.BattleUnit.IsAlive)
            player.GetComponentInChildren<PlayerAppearance>()?.PlayCape();

        OnPressed?.Invoke();
    }

    // 예고 시점에 등록하면 기본 입력 보관 시간보다 긴 판정 창도 사용할 수 있음
    public void Prepare(ParryProfile profile)
    {
        if (!profile.CanParry) return;

        bufferWindow = Mathf.Max(bufferWindow, profile.Window);
        OnPrepared?.Invoke();
    }

    public void JudgeContact(ParryProfile profile, bool allowLate, Action<bool> judge)
    {
        if (this == null || !isActiveAndEnabled || !profile.CanParry)
        {
            judge(false);
            return;
        }

        if (InterceptContact != null && InterceptContact(succeeded =>
        {
            if (succeeded && isActiveAndEnabled)
            {
                storedPress = NoPress;
                lockedUntil = 0f;
                NotifyPress();
            }
            judge(succeeded && isActiveAndEnabled);
        })) return;

        float now = Time.time;
        float window = profile.Window;
        if (storedPress != NoPress && now - storedPress <= window)
        {
            storedPress = NoPress;
            judge(true);
        }
        else if (allowLate && window > 0)
        {
            pending.Add((now + window, judge));
        }
        else
        {
            judge(false);
        }
    }

    public void BeginMash()
    {
        mashDepth++;
        storedPress = NoPress;
        lockedUntil = 0;
    }

    public void EndMash() => mashDepth = Mathf.Max(0, mashDepth - 1);

    public void PlaySuccess()
    {
        if (KTH_DamageEffectManager.instance != null && parryEffect != null)
        {
            KTH_DamageEffectManager.instance.CameraShake(parryEffect.shakeForce);
            KTH_DamageEffectManager.instance.HitStop(parryEffect.hitStopTime);
        }

        OnParryEvent?.Invoke();
    }

    private void ExpireContacts(float now)
    {
        for (int i = 0; i < pending.Count;)
        {
            if (now <= pending[i].expiresAt) i++;
            else ResolveContact(i, false);
        }
    }

    private void ResolveContact(int index, bool succeeded)
    {
        var hit = pending[index];
        pending.RemoveAt(index);
        hit.judge(succeeded);
    }

    private void ExpirePress(float now)
    {
        if (storedPress != NoPress && now - storedPress > Mathf.Max(whiffWindow, bufferWindow))
            Whiff(now);
    }

    private void Whiff(float now)
    {
        storedPress = NoPress;
        lockedUntil = now + whiffLockout;
    }
}
