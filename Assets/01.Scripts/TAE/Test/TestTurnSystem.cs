using _01.Scripts.TAE.Managers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _01.Scripts.TAE.Test
{
    public class TestTurnSystem : MonoBehaviour
    {
        [SerializeField] private BattleUnit enemy;

        private void Start()
        {
            TurnManager manager = TurnManager.Instance;
            manager.AddTurn(enemy);
            manager.StartTurn();
            Debug.Log("테스트 전투: Space 키로 적을 공격합니다.", this);
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame) return;

            TurnManager manager = TurnManager.Instance;
            if (manager.IsPlayerTurn)
                manager.PlayerAttack(manager.GetFirstLivingEnemy());
        }
    }
}
