using UnityEngine;

// Plays the rear-view knight's slash whenever a player starts a battle attack.
[RequireComponent(typeof(Animator))]
public class PlayerRearAttackAnimation : MonoBehaviour
{
    private static readonly int AttackTrigger = Animator.StringToHash("Attack");

    private Animator animator;

    private void Awake() => animator = GetComponent<Animator>();

    private void OnEnable() => AttackAction.AttackMotionStarted += PlayAttack;

    private void OnDisable() => AttackAction.AttackMotionStarted -= PlayAttack;

    private void PlayAttack(Player attacker)
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.ResetTrigger(AttackTrigger);
        animator.SetTrigger(AttackTrigger);
    }
}
