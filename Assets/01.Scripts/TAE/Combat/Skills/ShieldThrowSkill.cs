using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [CreateAssetMenu(fileName = "ShieldThrowSkill", menuName = "SO/Running Skills/Shield Throw")]
    public sealed class ShieldThrowSkill : SkillBase
    {
        [SerializeField, Min(0f)] private float minimumDistance = 170f;
        [SerializeField, Min(0f)] private float maximumDistance = 420f;
        [SerializeField, Min(1f)] private float outboundSpeed = 650f;
        [SerializeField, Min(1f)] private float returnSpeed = 900f;
        [SerializeField, Min(1f)] private float contactRadius = 18f;
        [SerializeField] private Sprite shieldSprite;
        [SerializeField] private LayerMask projectileLayers;

        public override bool TryActivate(RunPlayer player, float charge01)
        {
            float upp = player.WorldUnitsPerPixel;
            if (upp <= 0f || shieldSprite == null) return false;

            float radius = contactRadius * upp;
            var shield = CreateEffect<ThrownShield>(
                "Thrown Shield", null, player.transform.position, shieldSprite);

            Vector2 size = shieldSprite.bounds.size;
            float scale = 2f * radius / Mathf.Max(size.x, size.y);
            shield.transform.localScale = new Vector3(scale, scale, 1f);

            shield.Initialize(player, LerpWorld(minimumDistance, maximumDistance, charge01, upp),
                outboundSpeed * upp, returnSpeed * upp, radius, projectileLayers);
            return true;
        }
    }
}
