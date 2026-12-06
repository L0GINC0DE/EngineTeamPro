using System;
using _01.Scripts.TAE.Agents;
using DG.Tweening;
using UnityEngine;

[Serializable]
public class Pattern6Data
{
    public float chargeTime = 1.2f;
    public float beamDuration = 2.5f;
    public float beamWidth = 9f;
    public float tickInterval = 0.25f;
    public int tickDamage = 5;
    public LayerMask hitMask = ~0;
}

public class KTH_LastBossPattern6 : KTH_BossAction
{
    private const float Overreach = 16f;
    private const float GrowTime = 0.15f;
    private const float StartGrace = 0.15f;
    private const float HitShake = 0.35f;
    private const string ChargeTrigger = "IsLaserCharge";
    private const string FireBool = "IsLaser";
    [SerializeField] private Transform muzzle;
    [SerializeField] private KTH_LaserBeam laserPrefab;
    [SerializeField] private GameObject chargePrefab;
    [SerializeField] private Pattern6Data p6d = new();

    private KTH_LaserBeam beam;
    private GameObject charge;
    private Sequence seq;
    private Action endBeam;

    private void Awake()
    {
        if (laserPrefab != null) beam = Instantiate(laserPrefab);
    }

    private void OnDestroy()
    {
        if (beam != null) Destroy(beam.gameObject);
    }

    private void OnDisable()
    {
        seq?.Kill();
        endBeam?.Invoke();
        StopCharge();
        if (beam != null) beam.Stop();
    }

    public override void Execute(KTH_Boss kthBoss) => ExecuteTurn(kthBoss, false, null);

    // The turn ends when the beam stops.
    public override void ExecuteTurn(KTH_Boss kthBoss, bool enhanced, Action onComplete)
    {
        seq?.Kill();

        Animator animator = kthBoss.GetComponentInChildren<Animator>();
        SetTrigger(animator, ChargeTrigger);
        StartCharge(kthBoss);

        seq = DOTween.Sequence().SetLink(gameObject);
        seq.AppendInterval(p6d.chargeTime);
        seq.AppendCallback(() =>
        {
            StopCharge();
            SetBool(animator, FireBool, true);
            Fire(kthBoss, () =>
            {
                SetBool(animator, FireBool, false);
                onComplete?.Invoke();
            });
        });
    }

    private void StartCharge(KTH_Boss kthBoss)
    {
        StopCharge();
        if (chargePrefab == null) return;

        Transform at = muzzle != null ? muzzle : kthBoss.transform;
        charge = Instantiate(chargePrefab, at.position, Quaternion.identity, at);
        float speed = p6d.chargeTime > 0f ? 1f / p6d.chargeTime : 1f;
        foreach (ParticleSystem ps in charge.GetComponentsInChildren<ParticleSystem>())
        {
            var main = ps.main;
            main.simulationSpeed = speed;
        }
    }

    private void StopCharge()
    {
        if (charge != null) Destroy(charge);
        charge = null;
    }

    private void Fire(KTH_Boss kthBoss, Action onEnd)
    {
        Transform target = kthBoss.target;
        target.TryGetComponent(out HealthModule targetHm);

        float elapsed = 0f, tickTimer = 0f;
        bool ended = false;

        if (beam != null)
        {
            Shot first = Cast(kthBoss, target);
            beam.Aim(first.from, first.dir, first.maxDistance);
            beam.Fire();
        }

        void End()
        {
            if (ended) return;
            ended = true;
            endBeam = null;

            if (beam != null) beam.Stop();
            onEnd?.Invoke();
        }
        endBeam = End;

        seq = DOTween.Sequence().SetLink(gameObject);
        seq.AppendInterval(p6d.beamDuration);
        seq.OnUpdate(() =>
        {
            if (ended || target == null) return;
            float dt = Time.deltaTime;
            elapsed += dt;

            Shot shot = Cast(kthBoss, target);
            DrawBeam(shot, elapsed);

            tickTimer += dt;
            if (tickTimer < p6d.tickInterval) return;
            tickTimer -= p6d.tickInterval;

            if (!shot.hitTarget || elapsed <= StartGrace) return;

            Shake(HitShake);
            if (targetHm != null) targetHm.TakeDamage(p6d.tickDamage, shot.from);
        });
        seq.OnComplete(End);
        seq.OnKill(End);
    }

    private void DrawBeam(Shot shot, float elapsed)
    {
        if (beam == null) return;

        bool cut = shot.hit && !shot.hitTarget;
        beam.Aim(shot.from, shot.dir, cut ? shot.distance : shot.maxDistance);
        beam.SetImpact(cut);

        float grow = Mathf.Clamp01(Mathf.Min(elapsed, p6d.beamDuration - elapsed) / GrowTime);
        beam.SetWidth(p6d.beamWidth * grow);
    }

    private struct Shot
    {
        public Vector2 from;
        public Vector2 dir;
        public float maxDistance;
        public bool hit;
        public bool hitTarget;
        public float distance;
    }

    private Shot Cast(KTH_Boss kthBoss, Transform target)
    {
        Shot shot = new Shot { from = muzzle != null ? muzzle.position : kthBoss.transform.position };
        Vector2 toTarget = (Vector2)target.position - shot.from;
        float dist = toTarget.magnitude;
        shot.dir = dist > 0.001f ? toTarget / dist : Vector2.left;
        shot.maxDistance = dist + Overreach;

        RaycastHit2D[] hits = Physics2D.RaycastAll(shot.from, shot.dir, shot.maxDistance, p6d.hitMask);
        foreach (RaycastHit2D h in hits)
        {
            if (h.collider == null || h.collider.transform.IsChildOf(kthBoss.transform)) continue;

            shot.hit = true;
            shot.distance = h.distance;
            Transform t = h.collider.attachedRigidbody != null ? h.collider.attachedRigidbody.transform : h.collider.transform;
            shot.hitTarget = t == target || h.collider.transform.IsChildOf(target);
            break;
        }

        if (target.GetComponentInChildren<Collider2D>() == null && (!shot.hit || shot.distance > dist))
        {
            shot.hit = true;
            shot.hitTarget = true;
            shot.distance = dist;
        }
        return shot;
    }

    private static void Shake(float force)
    {
        if (force > 0f && KTH_DamageEffectManager.instance != null)
            KTH_DamageEffectManager.instance.CameraShake(force);
    }

    private static void SetTrigger(Animator animator, string name)
    {
        if (animator == null) return;
        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.name == name && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(name);
                return;
            }
    }

    private static void SetBool(Animator animator, string name, bool on)
    {
        if (animator == null) return;
        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.name == name && p.type == AnimatorControllerParameterType.Bool)
            {
                animator.SetBool(name, on);
                return;
            }
    }
}
