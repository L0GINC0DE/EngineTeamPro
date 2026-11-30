using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [CreateAssetMenu(fileName = "TeleportSkill", menuName = "SO/Running Skills/Teleport")]
    public sealed class TeleportSkill : SkillBase
    {
        [SerializeField, Min(0f)] private float minimumDistance = 110f;
        [SerializeField, Min(0f)] private float maximumDistance = 340f;
        [SerializeField, Min(0f)] private float clearRadius = 30f;
        [SerializeField] private LayerMask projectileLayers;

        public override bool TryActivate(RunPlayer player, float charge01)
        {
            float upp = player.WorldUnitsPerPixel;
            if (upp <= 0f) return false;

            float distance = LerpWorld(minimumDistance, maximumDistance, charge01, upp);
            Vector2 destination = player.MoveCompo.TeleportTopDown(Vector2.right * distance);
            ProjectileQuery.ClearInCircle(destination, clearRadius * upp, projectileLayers);
            return true;
        }
    }
}
