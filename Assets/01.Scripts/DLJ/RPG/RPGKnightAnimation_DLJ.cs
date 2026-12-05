using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public sealed class RPGKnightAnimation_DLJ : MonoBehaviour
{
    private enum Facing { Down, Left, Right, Up }

    private static readonly int FacingParameter = Animator.StringToHash("Facing");
    private static readonly int MovingParameter = Animator.StringToHash("Moving");
    private const float MinimumMovingSpeed = 0.01f;

    private Rigidbody2D body;
    private Animator animator;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    private void Update()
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
}
