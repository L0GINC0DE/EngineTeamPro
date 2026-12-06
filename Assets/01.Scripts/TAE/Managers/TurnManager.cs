using System;
using System.Collections;
using _01.Scripts.TAE.CoreLib;
using UnityEngine;

namespace _01.Scripts.TAE.Managers
{
    public class TurnManager : MonoSingleton<TurnManager>
    {
        [SerializeField] private BattleUnit player;
        [SerializeField] private float turnDelay = 0.8f;
        [SerializeField] private ParticleSystem enemyHitParticles;

        private BattleUnit enemy;
        private bool isProcessing;

        public BattleUnit CurrentUnit { get; private set; }
        internal int PlayerTurnNumber { get; private set; }
        public bool BattleEnded { get; private set; }
        public bool IsPlayerTurn => CurrentUnit != null && CurrentUnit == player;
        public bool CanPlayerAct => IsPlayerTurn && !isProcessing;
        internal Func<IEnumerator> BeforeEnemyAttack { private get; set; }
        internal Func<IEnumerator> AfterEnemyTurn { private get; set; }

        private void LateUpdate()
        {
            if (CurrentUnit != null && !isProcessing) CheckBattleEnd();
        }

        public void AddTurn(BattleUnit unit)
        {
            if (isProcessing) return;

            CurrentUnit = null;
            enemy = unit;
            BattleEnded = false;
        }

        public void StartTurn()
        {
            if (!isActiveAndEnabled || isProcessing) return;
            if (CurrentUnit != null || BattleEnded) return;
            if (player == null) return;
            BeginPlayerTurn();
        }

        public bool PlayerAttack(BattleUnit target) => PlayerAttack(target, null);

        public bool PlayerAttack(BattleUnit target, Func<BattleUnit, Func<bool>, IEnumerator> playAnimation,
            Func<BattleUnit, bool> executeAttack = null, Action<BattleUnit, ParticleSystem> onDamage = null)
        {
            if (!isActiveAndEnabled || !CanPlayerAct) return false;
            if (target != enemy || !IsAlive(target)) return false;
            if (!IsAlive(player) || player == target) return false;
            var attacker = player.AttackCompo;
            if (executeAttack == null && (attacker == null || !attacker.CanAttack)) return false;

            isProcessing = true;
            bool ApplyHit()
            {
                if (!IsAlive(player) || !IsAlive(target)) return false;
                var health = target.HealthCompo;
                int previousHealth = health.CurrentHealth;
                Vector3 hitPosition = target.transform.position;
                bool applied = executeAttack?.Invoke(target) ?? new AttackCommand(player, target).Execute();
                if (!applied) return false;
                if (health.CurrentHealth < previousHealth)
                {
                    var particles = SpawnHitParticles(hitPosition);
                    onDamage?.Invoke(target, particles);
                }
                Debug.Log($"플레이어가 적 [{target.name}]을 공격", target);
                return true;
            }

            IEnumerator animation = playAnimation?.Invoke(target, ApplyHit);
            if (animation == null) ApplyHit();
            StartCoroutine(EnemyRoutine(animation));
            return true;
        }

        internal ParticleSystem SpawnHitParticles(Vector3 position) => enemyHitParticles != null
            ? Instantiate(enemyHitParticles, position, Quaternion.identity) : null;

        public void EndTurn()
        {
            if (!isActiveAndEnabled || !CanPlayerAct) return;

            isProcessing = true;
            StartCoroutine(EnemyRoutine());
        }

        private void BeginPlayerTurn()
        {
            if (CheckBattleEnd()) return;
            PlayerTurnNumber++;
            CurrentUnit = player;
            Debug.Log("플레이어 턴", player);
        }

        private bool CheckBattleEnd()
        {
            if (BattleEnded) return true;
            if (IsAlive(player) && GetFirstLivingEnemy() != null) return false;

            BattleEnded = true;
            CurrentUnit = null;
            Debug.Log(IsAlive(player) ? "승리" : "패배", this);
            return true;
        }

        public BattleUnit GetFirstLivingEnemy() => IsAlive(enemy) ? enemy : null;

        private IEnumerator EnemyRoutine(IEnumerator playerAnimation = null)
        {
            if (playerAnimation != null) yield return playerAnimation;

            if (!CheckBattleEnd())
            {
                CurrentUnit = enemy;
                Debug.Log($"적 턴: {enemy.name}", enemy);
                yield return new WaitForSeconds(turnDelay);

                if (!CheckBattleEnd())
                {
                    // A boss can carry one KTH_Boss per phase; only the enabled one is the current phase.
                    KTH_Boss boss = ActiveBoss(enemy);
                    if (boss != null && boss.UsesManagedTurns && boss.target != null)
                    {
                        if (BeforeEnemyAttack != null) yield return BeforeEnemyAttack();
                        if (!CheckBattleEnd() && boss != null && boss.isActiveAndEnabled && boss.target != null)
                        {
                            bool completed = false;
                            boss.TakeTurn(() => completed = true);
                            while (!completed && IsAlive(player) && IsAlive(enemy) && boss != null && boss.isActiveAndEnabled)
                                yield return null;
                        }
                    }
                    else if (new AttackCommand(enemy, player).Execute())
                    {
                        Debug.Log("적 공격", enemy);
                    }
                }
            }

            if (AfterEnemyTurn != null && !CheckBattleEnd()) yield return AfterEnemyTurn();

            isProcessing = false;
            BeginPlayerTurn();
        }

        private static bool IsAlive(BattleUnit unit) => unit != null && unit.IsAlive;

        private static KTH_Boss ActiveBoss(BattleUnit unit)
        {
            foreach (KTH_Boss boss in unit.GetComponents<KTH_Boss>())
                if (boss.isActiveAndEnabled) return boss;
            return null;
        }
    }
}
