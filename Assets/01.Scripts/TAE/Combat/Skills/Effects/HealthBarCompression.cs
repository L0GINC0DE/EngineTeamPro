using System.Collections.Generic;
using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [DefaultExecutionOrder(-5)]
    public sealed class HealthBarCompression : MonoBehaviour
    {
        private const float ThicknessPixels = 6f;
        private readonly List<Collider2D> hits = new();
        private RunPlayer player;
        private Camera viewCamera;
        private SpriteRenderer bar;
        private ContactFilter2D filter;
        private float length;
        private float drop;
        private float duration;
        private float elapsed;

        public void Initialize(RunPlayer owner, Camera camera, SpriteRenderer renderer,
            float barLength, float dropDistance, float seconds, LayerMask projectileLayers)
        {
            player = owner;
            viewCamera = camera;
            bar = renderer;
            length = barLength;
            drop = dropDistance;
            duration = seconds;
            filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(projectileLayers);
            MoveBar(out _);
        }

        private void FixedUpdate()
        {
            if (player == null || !player.isActiveAndEnabled || player.HealthCompo.IsDead || viewCamera == null)
            {
                Destroy(gameObject);
                return;
            }

            elapsed = Mathf.Min(elapsed + Time.fixedDeltaTime, duration);
            Rect sweptArea = MoveBar(out float thickness);
            if (sweptArea.height > 0f)
                PushProjectiles(sweptArea, thickness * 0.5f);

            if (elapsed >= duration)
                Destroy(gameObject);
        }

        private Rect MoveBar(out float thickness)
        {
            Vector3 origin = player.transform.position;
            float depth = viewCamera.WorldToViewportPoint(origin).z;
            Vector2 viewMin = viewCamera.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
            Vector2 viewMax = viewCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
            float width = Mathf.Min(length, viewMax.x - viewMin.x);
            thickness = ThicknessPixels * player.WorldUnitsPerPixel;
            float left = Mathf.Clamp(origin.x, viewMin.x, viewMax.x - width);
            float top = Mathf.Clamp(origin.y, viewMin.y + thickness * 0.5f, viewMax.y - thickness * 0.5f);
            float bottom = Mathf.Max(viewMin.y + thickness * 0.5f, top - drop * (elapsed / duration));

            transform.position = new Vector3(left + width * 0.5f, bottom, origin.z);
            Vector2 spriteSize = bar.sprite.bounds.size;
            transform.localScale = new Vector3(width / spriteSize.x, thickness / spriteSize.y, 1f);
            return Rect.MinMaxRect(left, bottom, left + width, top);
        }

        private void PushProjectiles(Rect area, float clearance)
        {
            Physics2D.SyncTransforms();
            Physics2D.OverlapBox(area.center, area.size, 0f, filter, hits);
            foreach (Collider2D hit in hits)
            {
                Bullet bullet = hit.GetComponentInParent<Bullet>();
                if (bullet == null)
                    continue;

                Vector2 position = bullet.transform.position;
                if (position.x >= area.xMin && position.x <= area.xMax &&
                    position.y >= area.yMin && position.y <= area.yMax)
                {
                    bullet.PushBySkill(new Vector2(0f, area.yMin - clearance - position.y));
                }
            }
        }
    }
}
