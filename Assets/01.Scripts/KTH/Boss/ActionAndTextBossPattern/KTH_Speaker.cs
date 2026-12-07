using System;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class KTH_ShoutStyle
{
    public float travelTime = 0.4f; 
    public float ringInterval = 0.15f;
    public float extraRadius = 4f;   
    public float width = 0.12f;
    public Color color = Color.white;
    public float shakeForce;
}

public class KTH_Speaker : MonoBehaviour
{
    private const float SingWindupTime = 0.11f;
    private const float SingReleaseDelay = 0.195f;

    [SerializeField] private float rotateTime = 0.25f;
    [SerializeField] private float shoutDelay = 0.45f;
    [SerializeField] private Vector3 mouthOffset;
    [SerializeField] private CinemachineImpulseSource impulse;
    [SerializeField] private UnityEvent onShoutWindup;
    [SerializeField] private UnityEvent onShoutFinished;

    private Vector3 original;
    private Vector3 originalScale;
    private Sequence seq;

    private void Awake()
    {
        original = transform.localEulerAngles;
        originalScale = transform.localScale;
    }
    
    public void Use(KTH_Boss boss, KTH_AttackBundle bundle, int count, KTH_ShoutStyle style, Action onComplete = null)
    {
        int contacts = Mathf.Max(1, bundle.inputCount);
        float interval = shoutDelay + (contacts - 1) * style.ringInterval;
        int pendingShouts = Mathf.Max(0, count);
        int pendingRings = pendingShouts * contacts;
        bool finishedAnimating = false;
        bool singing = false;

        void FinishSinging()
        {
            if (!singing) return;
            singing = false;
            onShoutFinished?.Invoke();
        }

        void FinishIfReady()
        {
            if (finishedAnimating && pendingShouts == 0 && pendingRings == 0) onComplete?.Invoke();
        }

        void OnShoutResolved()
        {
            pendingShouts--;
            FinishIfReady();
        }

        void OnRingFinished()
        {
            pendingRings--;
            FinishIfReady();
        }

        seq?.Kill();
        transform.localScale = originalScale;
        seq = DOTween.Sequence().SetLink(gameObject);
        seq.Append(transform.DOLocalRotate(new Vector3(original.x, original.y, 0), rotateTime));
        if (count > 0)
        {
            float windup = Mathf.Clamp(shoutDelay, 0f, SingWindupTime);
            seq.AppendInterval(shoutDelay - windup);
            seq.AppendCallback(() =>
            {
                singing = true;
                onShoutWindup?.Invoke();
            });
            seq.AppendInterval(windup);
        }

        for (int i = 0; i < count; i++)
        {
            if (i > 0) seq.AppendInterval(interval);
            seq.AppendCallback(() => Shout(boss, bundle, count, contacts, style, OnShoutResolved, OnRingFinished));
        }

        float lastShoutTime = seq.Duration(false);
        seq.AppendInterval(interval);
        if (count > 0)
        {
            float releaseDelay = Mathf.Clamp(interval - shoutDelay + SingReleaseDelay, 0f, Mathf.Max(0f, interval));
            seq.InsertCallback(lastShoutTime + releaseDelay, FinishSinging);
            seq.OnKill(FinishSinging);
        }
        seq.Append(transform.DOLocalRotate(original, rotateTime));
        seq.OnComplete(() =>
        {
            finishedAnimating = true;
            FinishIfReady();
        });
    }

    private void Shout(KTH_Boss boss, KTH_AttackBundle bundle, int count, int contacts,
        KTH_ShoutStyle style, Action onResolved, Action onRingFinished)
    {
        Transform target = boss.target;
        Vector3 mouth = transform.TransformPoint(mouthOffset);

        Action hit = KTH_Throw.Judge(boss, bundle, mouth, count, _ => onResolved(), contacts);

        transform.localScale = originalScale;
        transform.DOPunchScale(originalScale * 0.2f, 0.25f, 6);
        if (style.shakeForce > 0)
            KTH_CameraShake.Shake(impulse, style.shakeForce);

        for (int i = 0; i < contacts; i++)
        {
            DOVirtual.DelayedCall(i * style.ringInterval, () =>
            {
                KTH_SonicRing ring = new GameObject("SonicRing").AddComponent<KTH_SonicRing>();
                ring.transform.position = mouth;
                // 음파 하나(입력 하나)마다 플레이어 패링 타이밍 원 (DLJ)
                FinalBossParryTimingView.Cue cue = null;
                ring.Launch(target.position, style, () =>
                {
                    cue?.Contact();
                    hit();
                }, onRingFinished);
                cue = FinalBossParryTimingView.Begin(target, bundle, this, ring.HitTime);
            }).SetLink(gameObject);
        }
    }
}
