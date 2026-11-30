using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    public abstract class Bullet : MonoBehaviour
    {
        [SerializeField] private DamageCaster damageCaster;
        [SerializeField, Min(0f)] protected float speed = 6.498333f;
        [SerializeField, Min(1)] protected int damage = 1;
        [SerializeField, Min(0.1f)] private float lifetime = 5f;

        private bool spent;

        protected virtual bool CanParry => false;
        protected virtual bool Destructible => true;

        public bool IsParryable => CanParry && !spent;

        protected virtual void Start() => Destroy(gameObject, lifetime);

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

        protected virtual void OnParried() { }

        protected virtual Vector2 GetVelocity() => Vector2.left * speed;

        protected void Consume()
        {
            if (spent) return;
            spent = true;
            Destroy(gameObject);
        }

        private void FixedUpdate()
        {
            if (spent) return;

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
