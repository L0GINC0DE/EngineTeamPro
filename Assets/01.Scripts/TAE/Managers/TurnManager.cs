using System;
using System.Collections;
using System.Collections.Generic;
using _01.Scripts.TAE.CoreLib;
using UnityEngine;

namespace _01.Scripts.TAE.Managers
{
    public class TurnManager : MonoSingleton<TurnManager>
    {
        private enum BattleState { Ready, PlayerTurn, Processing, Ended }

        private BattleState state;
        
        [SerializeField] private BattleUnit player;
        [SerializeField] private float turnDelay = 0.8f;

        private readonly List<BattleUnit> enemies = new();
        private bool isProcessing;

        public BattleUnit CurrentUnit { get; private set; }
        public bool BattleEnded { get; private set; }
        public bool IsPlayerTurn => CurrentUnit != null && CurrentUnit == player;
        public bool CanPlayerAct => IsPlayerTurn && !isProcessing;

        private void LateUpdate()
        {
            if (CurrentUnit != null && !isProcessing) CheckBattleEnd();
        }

        public void AddTurn(IEnumerable<BattleUnit> units)
        {
            if (isProcessing) return;

            CurrentUnit = null;
            enemies.Clear();
            BattleEnded = false;

            if (units != null) enemies.AddRange(units);
        }

        public void StartTurn()
        {
            if (!isActiveAndEnabled || isProcessing) return;
            if (CurrentUnit != null || BattleEnded) return;
            if (player == null) return;
            BeginPlayerTurn();
        }

        public bool PlayerAttack(BattleUnit target) => PlayerAttack(target, null);

        public bool PlayerAttack(BattleUnit target, Func<BattleUnit, Func<bool>, IEnumerator> playAnimation)
        {
            if (!isActiveAndEnabled || !CanPlayerAct) return false;
            if (target == null || !enemies.Contains(target) || !IsAlive(target)) return false;
            if (!IsAlive(player) || player == target || player.AttackCompo == null || !player.AttackCompo.CanAttack)
                return false;

            isProcessing = true;
            state = BattleState.Processing;
            var attack = new AttackCommand(player, target);
            bool ApplyHit()
            {
                if (!attack.Execute()) return false;
                Debug.Log($"플레이어가 적 [{target.name}]을 공격", target);
                return true;
            }

            IEnumerator animation = playAnimation?.Invoke(target, ApplyHit);
            if (animation == null) ApplyHit();
            StartCoroutine(EnemyRoutine(animation));
            return true;
        }


        public void EndTurn()
        {
            if (!isActiveAndEnabled || !CanPlayerAct) return;

            isProcessing = true;
            StartCoroutine(EnemyRoutine());
        }

        private void BeginPlayerTurn()
        {
            if (CheckBattleEnd()) return;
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

        public BattleUnit GetFirstLivingEnemy() => enemies.Find(IsAlive);

        

        private IEnumerator EnemyRoutine(IEnumerator playerAnimation = null)
        {
            if (playerAnimation != null) yield return playerAnimation;

            foreach (var enemy in enemies)
            {
                if (CheckBattleEnd()) break;
                if (!IsAlive(enemy)) continue;

                CurrentUnit = enemy;
                Debug.Log($"적 턴: {enemy.name}", enemy);
                yield return new WaitForSeconds(turnDelay);

                if (CheckBattleEnd()) break;
                if (!IsAlive(enemy)) continue;

                if (enemy.TryGetComponent(out KTH_Boss boss) && boss.isActiveAndEnabled
                    && boss.UsesManagedTurns && boss.target != null)
                {
                    bool completed = false;
                    boss.TakeTurn(() => completed = true);
                    while (!completed && IsAlive(player) && IsAlive(enemy) && boss != null && boss.isActiveAndEnabled)
                        yield return null;
                }
                else if (new AttackCommand(enemy, player).Execute())
                {
                    Debug.Log("적 공격", enemy);
                }
            }

            isProcessing = false;
            BeginPlayerTurn();
        }

        private static bool IsAlive(BattleUnit unit) => unit != null && unit.IsAlive;
    }
}
