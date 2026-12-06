using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [CreateAssetMenu(fileName = "HealthBarSkill", menuName = "SO/Running Skills/Health Bar")]
    public sealed class HealthBarSkill : SkillBase
    {
        [SerializeField, Min(1f)] private float minimumLength = 150f;
        [SerializeField, Min(1f)] private float maximumLength = 350f;
        [SerializeField, Min(1f)] private float minimumDrop = 60f;
        [SerializeField, Min(1f)] private float maximumDrop = 115f;
        [SerializeField, Min(0.02f)] private float duration = 0.9f;
        [SerializeField] private LayerMask projectileLayers;
        [SerializeField] private Sprite barSprite;

        public override bool TryActivate(RunPlayer player, float charge01)
        {
            Camera cam = Camera.main;
            float upp = player.WorldUnitsPerPixel;
            if (cam == null || barSprite == null || upp <= 0f) return false;

            var effect = CreateEffect<HealthBarCompression>(
                "Health Bar Compression", player.transform, Vector3.zero, barSprite, new Color(1f, 0.38f, 0.67f));
            effect.Initialize(player, cam, effect.GetComponent<SpriteRenderer>(),
                LerpWorld(minimumLength, maximumLength, charge01, upp),
                LerpWorld(minimumDrop, maximumDrop, charge01, upp),
                duration, projectileLayers);
            return true;
        }
    }
}
