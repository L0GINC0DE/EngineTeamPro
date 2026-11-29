using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class Parry : MonoBehaviour
{
    public UnityEvent OnParryEvent = new();
    public event Action OnPressed;

    [SerializeField] private KeyCode parryKey = KeyCode.F;
    [SerializeField, Min(0)] private float whiffLockout = 0.3f;
    [Tooltip("예고 없이 들어오는 공격에 대비해 입력을 보관하는 최대 시간")]
    [SerializeField, Min(0)] private float whiffWindow = 0.2f;
    [SerializeField] private KTH_ParryEffectSO parryEffect;

    private const float NoPress = float.NegativeInfinity;
    private float storedPress = NoPress;
    private float lockedUntil;
    private float bufferWindow;
    private int mashDepth;

    private readonly List<(float expiresAt, Action<bool> judge)> pending = new();

    /// <summary>패리 키를 누르고 있는지 (홀딩 패턴용)</summary>
    public bool IsHolding => parryKey != KeyCode.None && Input.GetKey(parryKey);

    protected virtual void Update()
    {
        if (parryKey != KeyCode.None && Input.GetKeyDown(parryKey))
            Press();

        ExpireContacts(Time.time);
        ExpirePress(Time.time);
    }

    protected virtual void OnDisable()
    {
        storedPress = NoPress;
        lockedUntil = 0;
        bufferWindow = 0;
        mashDepth = 0;

        while (pending.Count > 0)
            ResolveContact(0, false);
    }

    public void Press()
    {
        if (!isActiveAndEnabled || Time.timeScale == 0) return;
        float now = Time.time;
        ExpireContacts(now);
        ExpirePress(now);
        if (!isActiveAndEnabled || now < lockedUntil) return;

        bool mashing = mashDepth > 0;
        OnPressed?.Invoke();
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

    // 예고 시점에 등록하면 기본 입력 보관 시간보다 긴 판정 창도 사용할 수 있다.
    public void Prepare(ParryProfile profile)
    {
        if (profile.CanParry)
            bufferWindow = Mathf.Max(bufferWindow, profile.Window);
    }

    public void JudgeContact(ParryProfile profile, bool allowLate, Action<bool> judge)
    {
        if (this == null || !isActiveAndEnabled || !profile.CanParry)
        {
            judge(false);
            return;
        }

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
