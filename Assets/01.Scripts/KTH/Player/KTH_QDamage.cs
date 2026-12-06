using _01.Scripts.TAE.Agents;
using UnityEngine;
using UnityEngine.InputSystem;

public class KTH_QDamage : MonoBehaviour
{
    [SerializeField] private int damage = 10;
    [SerializeField] private KTH_Boss boss;

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.qKey.wasPressedThisFrame) return;

        if (boss == null || !boss.isActiveAndEnabled) boss = FindFirstObjectByType<KTH_Boss>();
        if (boss == null || !boss.TryGetComponent(out HealthModule health) || health.IsDead) return;

        health.TakeDamage(damage, transform.position);
    }
}
