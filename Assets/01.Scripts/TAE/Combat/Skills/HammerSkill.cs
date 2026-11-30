using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [CreateAssetMenu(fileName = "HammerSkill", menuName = "SO/Running Skills/Hammer")]
    public sealed class HammerSkill : SkillBase
    {
        [SerializeField, Min(0f)] private float minimumRadius = 65f;
        [SerializeField, Min(0f)] private float maximumRadius = 125f;
        [SerializeField, Min(0f)] private float frontOffset = 30f;
        [SerializeField] private LayerMask projectileLayers;

        public override bool TryActivate(RunPlayer player, float charge01)
        {
            float upp = player.WorldUnitsPerPixel;
            if (upp <= 0f) return false;

            float radius = LerpWorld(minimumRadius, maximumRadius, charge01, upp);
            Vector2 center = (Vector2)player.transform.position + Vector2.right * (frontOffset * upp + radius);

            Physics2D.SyncTransforms();
            ProjectileQuery.ClearInCircle(center, radius, projectileLayers, Camera.main);
            return true;
        }
    }
}
