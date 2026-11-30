using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [CreateAssetMenu(fileName = "ShockwaveSkill", menuName = "SO/Running Skills/Shockwave")]
    public sealed class ShockwaveSkill : SkillBase
    {
        [SerializeField, Range(0f, 180f)] private float minimumAngle = 60f;
        [SerializeField, Range(0f, 180f)] private float maximumAngle = 95f;
        [SerializeField, Min(1f)] private float minimumDistance = 90f;
        [SerializeField, Min(1f)] private float maximumDistance = 190f;
        [SerializeField, Min(0.02f)] private float minimumDuration = 0.8f;
        [SerializeField, Min(0.02f)] private float maximumDuration = 1.8f;
        [SerializeField, Min(0f)] private float outwardSpeed = 300f;
        [SerializeField, Min(0f)] private float closeVerticalSpeed = 240f;
        [SerializeField] private LayerMask projectileLayers;

        public override bool TryActivate(RunPlayer player, float charge01)
        {
            float upp = player.WorldUnitsPerPixel;
            if (upp <= 0f || player.SkillCompo.IsSustaining) return false;

            var effect = CreateEffect<ShockwaveEffect>("Sustained Shockwave", player.transform, Vector3.zero);
            effect.Initialize(player,
                Mathf.Lerp(minimumAngle, maximumAngle, charge01) * 0.5f,
                LerpWorld(minimumDistance, maximumDistance, charge01, upp),
                Mathf.Lerp(minimumDuration, maximumDuration, charge01),
                outwardSpeed * upp, closeVerticalSpeed * upp, projectileLayers);
            return true;
        }
    }
}
