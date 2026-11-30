using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    public sealed class Bullet : MonoBehaviour
    {
        [SerializeField] private DamageCaster damageCaster;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private bool destructible = true;
        [SerializeField] private Color parryColor = Color.yellow;
        [SerializeField, Min(0f)] private float speed = 6.498333f;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0.1f)] private float lifetime = 5f;
        private Color normalColor;
        private bool parryable;
        private bool spent;

        public bool IsParryable => parryable && !spent;

        private void Awake()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);

            if (spriteRenderer != null)
                normalColor = spriteRenderer.color;
            else
                Debug.LogError("Bullet needs a SpriteRenderer to display its parry state.", this);
        }

        public void SetParryable(bool value)
        {
            parryable = value;
            if (spriteRenderer != null)
                spriteRenderer.color = value ? parryColor : normalColor;
        }

        public bool TryParry()
        {
            if (!IsParryable)
                return false;

            Consume();
            return true;
        }

        public void TryDestroyBySkill()
        {
            if (destructible && !spent)
                Consume();
        }

        public void PushBySkill(Vector2 displacement)
        {
            if (destructible && !spent)
                transform.position += (Vector3)displacement;
        }

        private void Consume()
        {
            spent = true;
            Destroy(gameObject);
        }

        private void Start() => Destroy(gameObject, lifetime);

        private void FixedUpdate()
        {
            if (spent)
                return;

            Vector2 displacement = Vector2.left * (speed * Time.fixedDeltaTime);
            if (damageCaster.CastProjectileDamage(displacement, damage))
            {
                Consume();
                return;
            }

            transform.position += (Vector3)displacement;
        }
    }
}
