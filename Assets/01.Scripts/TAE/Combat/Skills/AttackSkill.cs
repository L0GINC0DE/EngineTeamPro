using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [CreateAssetMenu(fileName = "AttackSkill", menuName = "SO/Running Skills/Attack")]
    public sealed class AttackSkill : SkillBase
    {
        [SerializeField, Range(0f, 180f)] private float minimumAngle = 16f;
        [SerializeField, Range(0f, 180f)] private float maximumAngle = 38f;
        [SerializeField, Min(0f)] private float minimumDistance = 90f;
        [SerializeField, Min(0f)] private float maximumDistance = 165f;
        [SerializeField] private LayerMask projectileLayers;
        [SerializeField, Min(0)] private int followUpUses = 2;
        [SerializeField, Min(0f)] private float followUpWindow = 5f;

        public override int FollowUpUses => followUpUses;
        public override float FollowUpWindow => followUpWindow;

        public override bool TryActivate(RunPlayer player, float charge01)
        {
            if (player.WorldUnitsPerPixel <= 0f) return false;

            float distance = LerpWorld(minimumDistance, maximumDistance, charge01, player.WorldUnitsPerPixel);
            float minimumDot = Mathf.Cos(Mathf.Lerp(minimumAngle, maximumAngle, charge01) * 0.5f * Mathf.Deg2Rad);

            Physics2D.SyncTransforms();
            ProjectileQuery.ClearInCircle(player.transform.position, distance, projectileLayers, Camera.main,
                offset => offset.x >= offset.magnitude * minimumDot);
            return true;
        }
    }
}
