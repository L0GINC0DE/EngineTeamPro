using System;
using _01.Scripts.TAE.Systems;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    public abstract class Bullet : MonoBehaviour, IPoolable
    {
        [field: SerializeField] public PoolItemSO Item { get; private set; }
        [SerializeField] private DamageCaster damageCaster;
        [SerializeField, Min(0f)] protected float speed = 6.498333f;
        [SerializeField, Min(1)] protected int damage = 1;
        [SerializeField, Min(0.1f)] private float lifetime = 5f;
        [SerializeField] private Sprite[] flightFrames = Array.Empty<Sprite>();
        [SerializeField] private bool showEntryTrail;

        [Header("Optional vertical growth")]
        [SerializeField, Min(0f)] private float growthSeconds;
        [SerializeField, Min(1f)] private float maximumHeightMultiplier = 1f;

        private Vector3 startingScale;
        private SpriteRenderer flightRenderer;
        private TrailRenderer entryTrail;

        public GameObject GameObject => gameObject;
        public bool IsParryable => CanParry && !spent;

        protected virtual bool CanParry => false;
        protected virtual bool Destructible => true;

        private Vector2 direction = Vector2.left;
        private float speedMultiplier = 1f;
        private float travelRemaining;
        private Action<Vector2> onArrival;
        private bool impactOnly;
        private bool spent;
        private float lifeTimer;

        private void OnEnable() => ResetItem();

        public virtual void ResetItem()
        {
            direction = Vector2.left;
            speedMultiplier = 1f;
            spent = false;
            onArrival = null;
            impactOnly = false;
            lifeTimer = lifetime;
            if (entryTrail != null)
            {
                entryTrail.emitting = false;
                entryTrail.Clear();
            }
            if (flightFrames.Length > 0)
            {
                if (flightRenderer == null) flightRenderer = GetComponentInChildren<SpriteRenderer>();
                flightRenderer.sprite = flightFrames[0];
                flightRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            }
            if (startingScale == Vector3.zero) startingScale = transform.localScale;
            transform.localScale = startingScale;
        }

        public bool TryParry()
        {
            if (!IsParryable) return false;

            OnParried();
            Consume();
            return true;
        }

        public void TryDestroyBySkill()
        {
            if (Destructible && !spent)
                Consume();
        }

        public void PushBySkill(Vector2 displacement)
        {
            if (Destructible && !spent)
                transform.position += (Vector3)displacement;
        }

        public void ForceReturn() => Consume();

        protected virtual void OnParried() { }
        public void SetDirection(Vector2 value)
        {
            direction = value.normalized;
            if (flightRenderer != null && direction != Vector2.zero)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                flightRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        public void OnTravelComplete(float distance, Action<Vector2> callback, bool damageOnArrivalOnly = false)
        {
            travelRemaining = Mathf.Max(0f, distance);
            onArrival = callback;
            impactOnly = damageOnArrivalOnly;
        }

        public void SetSpeedMultiplier(float multiplier) => speedMultiplier = multiplier;

        protected virtual Vector2 GetVelocity() => direction * (speed * speedMultiplier);

        protected void Consume()
        {
            if (spent) return;
            spent = true;

            if (PoolManager.Instance != null && Item != null)
                PoolManager.Instance.Push(this);
            else
                Destroy(gameObject);
        }

        private void FixedUpdate()
        {
            if (spent) return;

            lifeTimer -= Time.fixedDeltaTime;
            if (lifeTimer <= 0f)
            {
                Consume();
                return;
            }

            if (flightRenderer != null)
            {
                int frameIndex = (int)((lifetime - lifeTimer) * 15f) % flightFrames.Length;
                flightRenderer.sprite = flightFrames[frameIndex];
            }

            if (growthSeconds > 0f)
            {
                Vector3 scale = startingScale;
                scale.y *= Mathf.Lerp(1f, maximumHeightMultiplier, (lifetime - lifeTimer) / growthSeconds);
                transform.localScale = scale;
            }

            const float easeTime = 0.55f;
            float step = Time.fixedDeltaTime;
            float elapsed = lifetime - lifeTimer;
            float t = Mathf.Clamp01(elapsed / easeTime);
            float previous = Mathf.Clamp01((elapsed - step) / easeTime);
            float launch = Mathf.Sqrt(t * (2f - t)) - Mathf.Sqrt(previous * (2f - previous));
            Vector2 displacement = GetVelocity() * (step * 1.12f + launch * easeTime * 0.22f);
            if (showEntryTrail)
                UpdateEntryTrail(elapsed < 0.19f);
            if (onArrival != null)
                displacement = Vector2.ClampMagnitude(displacement, travelRemaining);
            if (!impactOnly && damageCaster != null && damageCaster.CastProjectileDamage(displacement, damage))
            {
                Consume();
                return;
            }

            transform.position += (Vector3)displacement;
            if (onArrival == null) return;

            travelRemaining -= displacement.magnitude;
            if (travelRemaining > 0.001f) return;

            Action<Vector2> arrived = onArrival;
            onArrival = null;
            impactOnly = false;
            arrived(transform.position);
            Consume();
        }

        private void UpdateEntryTrail(bool emitting)
        {
            if (entryTrail == null)
            {
                entryTrail = gameObject.AddComponent<TrailRenderer>();
                entryTrail.sharedMaterial = GetComponentInChildren<SpriteRenderer>().sharedMaterial;
                entryTrail.time = 0.075f;
                entryTrail.minVertexDistance = 0.05f;
                entryTrail.startWidth = 0.075f;
                entryTrail.endWidth = 0f;
                entryTrail.startColor = new Color(0.75f, 0.88f, 1f, 0.55f);
                entryTrail.endColor = Color.clear;
            }
            entryTrail.emitting = emitting;
        }
    }
}
