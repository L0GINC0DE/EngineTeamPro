using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public sealed class RPGKnightAnimation_DLJ : MonoBehaviour
{
    private enum Facing { Down, Left, Right, Up }

    private static readonly int FacingParameter = Animator.StringToHash("Facing");
    private static readonly int MovingParameter = Animator.StringToHash("Moving");
    private static readonly int GuardingParameter = Animator.StringToHash("Guarding");
    private static readonly int AttackingParameter = Animator.StringToHash("Attacking");
    private static readonly int AttackStateTag = Animator.StringToHash("Attack");
    private static readonly int GuardStateTag = Animator.StringToHash("Guard");
    private const float MinimumMovingSpeed = 0.01f;

    private Rigidbody2D body;
    private Animator animator;
    private RPGCMovement movement;
    private PlayerInput playerInput;
    private bool attacking;
    private bool guarding;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        movement = GetComponent<RPGCMovement>();
        playerInput = GetComponent<PlayerInput>();
    }

    private void Update()
    {
        if (attacking)
        {
            if (!HasFinished(AttackStateTag))
                return;

            FinishAttack();
        }

        var keyboard = Keyboard.current;
        bool canAct = playerInput != null && playerInput.inputIsActive;
        bool attackPressed = canAct && movement != null && keyboard?.jKey.wasPressedThisFrame == true;
        if (guarding)
        {
            if (canAct && !attackPressed && !HasFinished(GuardStateTag))
                return;

            FinishGuard();
        }

        UpdateLocomotion();
        if (attackPressed)
        {
            attacking = true;
            movement.SetMovementLocked(true);
            animator.SetBool(MovingParameter, false);
            animator.SetBool(AttackingParameter, true);
        }
        else if (canAct && keyboard?.kKey.wasPressedThisFrame == true)
        {
            guarding = true;
            animator.SetBool(GuardingParameter, true);
        }
    }

    private bool HasFinished(int tag)
    {
        var state = animator.GetCurrentAnimatorStateInfo(0);
        return state.tagHash == tag && state.normalizedTime >= 1f;
    }

    private void UpdateLocomotion()
    {
        Vector2 velocity = body.linearVelocity;
        bool moving = velocity.sqrMagnitude > MinimumMovingSpeed * MinimumMovingSpeed;
        animator.SetBool(MovingParameter, moving);
        if (!moving)
            return;

        Facing facing = Mathf.Abs(velocity.x) > Mathf.Abs(velocity.y)
            ? (velocity.x > 0f ? Facing.Right : Facing.Left)
            : (velocity.y > 0f ? Facing.Up : Facing.Down);
        animator.SetInteger(FacingParameter, (int)facing);
    }

    private void OnDisable()
    {
        FinishGuard();
        FinishAttack();
    }

    private void FinishGuard()
    {
        if (!guarding)
            return;

        guarding = false;
        if (animator != null)
            animator.SetBool(GuardingParameter, false);
    }

    private void FinishAttack()
    {
        if (!attacking)
            return;

        attacking = false;
        if (movement != null)
            movement.SetMovementLocked(false);
        if (animator != null)
            animator.SetBool(AttackingParameter, false);
    }
}
