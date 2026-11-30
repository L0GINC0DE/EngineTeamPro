using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [CreateAssetMenu(fileName = "RestSkill", menuName = "SO/Running Skills/Rest")]
    public sealed class RestSkill : SkillBase
    {
        [SerializeField, Min(0)] private int minimumHealing = 1;
        [SerializeField, Min(0)] private int maximumHealing = 3;
        [SerializeField, Min(0f)] private float minimumTemporaryHealth = 1f;
        [SerializeField, Min(0f)] private float maximumTemporaryHealth = 2f;

        public override bool TryActivate(RunPlayer player, float charge01)
        {
            int healing = Mathf.RoundToInt(Mathf.Lerp(minimumHealing, maximumHealing, charge01));
            float temporaryHealth = Mathf.Lerp(minimumTemporaryHealth, maximumTemporaryHealth, charge01);
            return player.HealthCompo.Recover(healing, temporaryHealth);
        }
    }
}
