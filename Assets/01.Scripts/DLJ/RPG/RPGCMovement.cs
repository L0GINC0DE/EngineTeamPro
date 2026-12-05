using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class RPGCMovement : MonoBehaviour
{
    [SerializeField] private float speed;
    
    private Vector2 dir;
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = dir * speed;
    }

    public void OnMove(InputValue value)
    {
        dir = value.Get<Vector2>();
    }
}
