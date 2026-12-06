using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class RPGCMovement : MonoBehaviour
{
    [SerializeField] private float speed;
    
    private Vector2 dir;
    private Rigidbody2D rb;
    private bool movementLocked;
    private Vector2 walkDirection;
    private float remainingWalkDistance;
    private float walkSpeed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // FixedUpdate 이동 + LateUpdate 카메라(Damping) 사이의 떨림 방지.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void FixedUpdate()
    {
        if (!movementLocked && remainingWalkDistance > 0f)
        {
            float step = Mathf.Min(remainingWalkDistance, walkSpeed * Time.fixedDeltaTime);
            rb.linearVelocity = walkDirection * (step / Time.fixedDeltaTime);
            remainingWalkDistance -= step;
            return;
        }

        rb.linearVelocity = movementLocked ? Vector2.zero : dir * speed;
    }

    internal void WalkDistance(Vector2 direction, float distance, float speed)
    {
        if (direction.sqrMagnitude == 0f || distance <= 0f || speed <= 0f)
            return;

        walkDirection = direction.normalized;
        remainingWalkDistance = distance;
        walkSpeed = speed;
    }

    internal void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
        if (locked)
            rb.linearVelocity = Vector2.zero;
    }

    public void OnMove(InputValue value)
    {
        dir = value.Get<Vector2>();
    }
}
