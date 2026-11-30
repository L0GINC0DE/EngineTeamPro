using System;
using System.Collections.Generic;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    public static class ProjectileQuery
    {
        public static void ClearInCircle(
            Vector2 center, float radius, LayerMask layers,
            Camera camera = null, Predicate<Vector2> includesOffset = null)
        {
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(layers);

            var hits = new List<Collider2D>();
            Physics2D.OverlapCircle(center, radius, filter, hits);

            float radiusSquared = radius * radius;
            foreach (Collider2D hit in hits)
            {
                Bullet bullet = hit.GetComponentInParent<Bullet>();
                if (bullet == null)
                    continue;

                Vector3 position = bullet.transform.position;
                Vector2 offset = (Vector2)position - center;
                if (offset.sqrMagnitude > radiusSquared ||
                    includesOffset?.Invoke(offset) == false ||
                    (camera != null && !IsVisible(camera, position)))
                    continue;

                bullet.TryDestroyBySkill();
            }
        }

        private static bool IsVisible(Camera camera, Vector3 position)
        {
            Vector3 point = camera.WorldToViewportPoint(position);
            return point.z > 0f &&
                   point.x >= 0f && point.x <= 1f &&
                   point.y >= 0f && point.y <= 1f;
        }
    }
}
