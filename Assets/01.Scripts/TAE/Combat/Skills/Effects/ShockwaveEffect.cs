using System.Collections.Generic;
using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [DefaultExecutionOrder(-5)]
    public sealed class ShockwaveEffect : MonoBehaviour
    {
        private const int ArcSegments = 24;
        private readonly List<Collider2D> hits = new();
        private readonly HashSet<Bullet> pushedBullets = new();

        private RunPlayer player;
        private ContactFilter2D filter;
        private Material outlineMaterial;
        private float radius, minimumDot, remaining, outwardSpeed, verticalSpeed;
        private bool active;

        public void Initialize(RunPlayer owner, float halfAngle, float range, float duration,
            float outward, float vertical, LayerMask projectileLayers)
        {
            player = owner;
            radius = range;
            minimumDot = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
            remaining = duration;
            outwardSpeed = outward;
            verticalSpeed = vertical;
            filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(projectileLayers);

            active = true;
            player.BeginSustainedSkill(Stop);
            DrawOutline(halfAngle);
        }

        private void FixedUpdate()
        {
            if (!active) return;

            if (player == null || player.HealthCompo.IsDead)
            {
                Stop();
                return;
            }

            float step = Mathf.Min(remaining, Time.fixedDeltaTime);
            PushProjectiles(step);
            remaining -= step;
            if (remaining <= 0f) Stop();
        }

        private void PushProjectiles(float step)
        {
            Vector2 origin = player.transform.position;
            Physics2D.SyncTransforms();
            Physics2D.OverlapCircle(origin, radius, filter, hits);
            pushedBullets.Clear();

            foreach (Collider2D hit in hits)
            {
                Bullet bullet = hit.GetComponentInParent<Bullet>();
                if (bullet == null || !pushedBullets.Add(bullet)) continue;

                Vector2 offset = (Vector2)bullet.transform.position - origin;
                float distance = offset.magnitude;
                if (distance > radius || offset.x < distance * minimumDot) continue;

                Vector2 dir = distance > 0f ? offset / distance : Vector2.right;
                Vector2 velocity = dir * outwardSpeed;
                velocity.y += Mathf.Sign(offset.y) * verticalSpeed * (1f - distance / radius);
                bullet.PushBySkill(velocity * step);
            }
        }

        private void DrawOutline(float halfAngle)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) return;

            outlineMaterial = new Material(shader);
            var line = gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = outlineMaterial;
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = ArcSegments + 2;
            line.widthMultiplier = 2f * player.WorldUnitsPerPixel;
            line.startColor = line.endColor = new Color(0.35f, 1f, 0.77f, 0.8f);
            line.sortingLayerName = "Agents";
            line.sortingOrder = 10;
            line.SetPosition(0, Vector3.zero);

            for (int i = 0; i <= ArcSegments; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)i / ArcSegments) * Mathf.Deg2Rad;
                line.SetPosition(i + 1, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        private void Stop()
        {
            if (!active) return;

            active = false;
            player?.EndSustainedSkill(Stop);
            Destroy(gameObject);
        }

        private void OnDisable() => Stop();

        private void OnDestroy()
        {
            if (outlineMaterial != null) Destroy(outlineMaterial);
        }
    }
}
