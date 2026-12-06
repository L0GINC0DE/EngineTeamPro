using _01.Scripts.TAE.Agents;
using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어에 붙여두면 Q키로 보스에게 데미지를 넣음
public class KTH_QDamage : MonoBehaviour
{
    [SerializeField] private int damage = 10;
    [Tooltip("비워두면 씬에 있는 보스를 자동으로 찾음")]
    [SerializeField] private KTH_Boss boss;

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.qKey.wasPressedThisFrame) return;

        // 보스는 BattleSetup이 런타임에 생성하기도 해서 누를 때 찾음
        if (boss == null || !boss.isActiveAndEnabled) boss = FindFirstObjectByType<KTH_Boss>();
        if (boss == null || !boss.TryGetComponent(out HealthModule health) || health.IsDead) return;

        health.TakeDamage(damage, transform.position);
    }
}
