using System;
using UnityEngine;

[RequireComponent(typeof(RPGCMovement))]
public sealed class RPGBoundaryReaction_DLJ : MonoBehaviour
{
    [SerializeField] private RPGDialogueView_DLJ dialogueView;
    [SerializeField] private RPGDialogueSO_DLJ boundaryDialogue;
    [SerializeField] private Collider2D[] mapBoundaries = Array.Empty<Collider2D>();
    [SerializeField, Min(0.01f)] private float retreatDistance = 0.75f;
    [SerializeField, Min(0.01f)] private float retreatSpeed = 2.2f;

    private RPGCMovement movement;
    private Collider2D playerCollider;

    private void Awake()
    {
        movement = GetComponent<RPGCMovement>();
        playerCollider = GetComponent<Collider2D>();
    }

    private void OnTriggerEnter2D(Collider2D boundary)
    {
        if (playerCollider == null || dialogueView == null || Array.IndexOf(mapBoundaries, boundary) < 0)
            return;

        var separation = boundary.Distance(playerCollider);
        if (!separation.isValid || !dialogueView.TryBeginDialogue(boundaryDialogue))
            return;

        Vector2 inward = separation.normal;
        if (Vector2.Dot(inward, playerCollider.bounds.center - boundary.bounds.center) < 0f)
            inward = -inward;

        movement.WalkDistance(inward, retreatDistance, retreatSpeed);
    }
}
