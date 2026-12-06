using System;
using System.Collections;
using _01.Scripts.TAE.Managers;
using UnityEngine;

namespace _01.Scripts.TAE.Players
{
    public class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private BattleUnit target;

        public void Attack() => TryAttack();

        public bool TryAttack() => TryAttack(null);

        public bool TryAttack(Func<BattleUnit, Func<bool>, IEnumerator> playAnimation,
            Func<BattleUnit, bool> executeAttack = null, Action<BattleUnit, ParticleSystem> onDamage = null)
        {
            TurnManager manager = TurnManager.Instance;
            if (manager == null) return false;

            BattleUnit attackTarget = target != null ? target : manager.GetFirstLivingEnemy();
            return manager.PlayerAttack(attackTarget, playAnimation, executeAttack, onDamage);
        }
    }
}
