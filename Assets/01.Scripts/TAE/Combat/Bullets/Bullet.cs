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

        public GameObject GameObject => gameObject;
        public bool IsParryable => CanParry && !spent;

        protected virtual bool CanParry => false;
        protected virtual bool Destructible => true;

        private bool spent;
        private float lifeTimer;

        private void OnEnable() => ResetItem();

        public virtual void ResetItem()
        {
            spent = false;
            lifeTimer = lifetime;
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
        protected virtual Vector2 GetVelocity() => Vector2.left * speed;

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

            Vector2 displacement = GetVelocity() * Time.fixedDeltaTime;
            if (damageCaster != null && damageCaster.CastProjectileDamage(displacement, damage))
            {
                Consume();
                return;
            }

            transform.position += (Vector3)displacement;
        }
    }
}
