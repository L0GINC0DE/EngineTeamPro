using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class StageTravelExit : MonoBehaviour
{
    private BoxCollider2D area;

    private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

    private void Awake() => area = GetComponent<BoxCollider2D>();

    public bool Contains(Vector2 position) =>
        isActiveAndEnabled && area.enabled && area.OverlapPoint(position);
}
