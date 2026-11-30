using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    public sealed class ParryBullet : Bullet
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color parryColor = Color.yellow;

        protected override bool CanParry => true;

        private void Awake()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);

            if (spriteRenderer != null)
                spriteRenderer.color = parryColor;
        }
    }
}
