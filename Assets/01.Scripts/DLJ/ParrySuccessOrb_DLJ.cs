using DG.Tweening;
using UnityEngine;

internal static class ParrySuccessOrb_DLJ
{
    private const float RiseDuration = 0.55f;
    private const float TopMargin = 0.02f;
    private const float SwayAmplitude = 0.018f;
    private static Sprite sprite;

    internal static void Spawn(SpriteRenderer weapon)
    {
        Camera camera = Camera.main;
        if (camera == null) return;

        Vector3 origin = weapon.sprite != null ? weapon.bounds.center : weapon.transform.position;
        Vector3 start = camera.WorldToViewportPoint(origin);
        if (start.z <= 0f) return;

        if (sprite == null) sprite = Resources.Load<Sprite>(nameof(ParrySuccessOrb_DLJ));
        if (sprite == null) return;

        var orb = new GameObject("Parry Success Orb (DLJ)", typeof(SpriteRenderer));
        orb.layer = weapon.gameObject.layer;
        orb.transform.SetPositionAndRotation(origin, camera.transform.rotation);

        var renderer = orb.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = weapon.sortingLayerID;
        renderer.sortingOrder = weapon.sortingOrder + 1;

        Vector3 exit = new(start.x, Mathf.Max(1f, start.y) + TopMargin, start.z);
        float radius = sprite.bounds.extents.y;
        DOVirtual.Float(0f, 1f, RiseDuration, progress =>
        {
            if (camera == null)
            {
                Object.Destroy(orb);
                return;
            }

            float riseProgress = progress * progress;
            Vector3 viewportPosition = Vector3.LerpUnclamped(start, exit, riseProgress);
            viewportPosition.x += Mathf.Sin(progress * (2f * Mathf.PI)) * SwayAmplitude;
            Vector3 position = camera.ViewportToWorldPoint(viewportPosition) + camera.transform.up * (radius * riseProgress);
            orb.transform.SetPositionAndRotation(position, camera.transform.rotation);
        })
            .SetEase(Ease.Linear)
            .SetUpdate(UpdateType.Late, isIndependentUpdate: true)
            .SetAutoKill(true)
            .SetLink(orb)
            .OnKill(() => Object.Destroy(orb));
    }
}
