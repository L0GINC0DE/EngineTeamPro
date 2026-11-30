using System.Collections.Generic;
using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    [DefaultExecutionOrder(-5)]
    public sealed class ThrownShield : MonoBehaviour
    {
        private readonly List<RaycastHit2D> hits = new();
        private readonly List<Collider2D> overlaps = new();
        private RunPlayer player;
        private ContactFilter2D filter;
        private float outboundRemaining;
        private float outboundSpeed;
        private float returnSpeed;
        private float radius;
        private Vector2 position;
        private bool finished;

        public void Initialize(RunPlayer owner, float distance, float outward, float returning,
            float contactRadius, LayerMask projectileLayers)
        {
            player = owner;
            position = owner.transform.position;
            outboundRemaining = distance;
            outboundSpeed = outward;
            returnSpeed = returning;
            radius = contactRadius;
            filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(projectileLayers);
        }

        private void FixedUpdate()
        {
            if (finished)
                return;

            if (player == null || !player.isActiveAndEnabled || player.HealthCompo.IsDead)
            {
                Finish();
                return;
            }

            Physics2D.SyncTransforms();
            float step = Time.fixedDeltaTime;
            if (outboundRemaining > 0f)
            {
                float distance = Mathf.Min(outboundRemaining, outboundSpeed * step);
                MoveShield(position + Vector2.right * distance);
                outboundRemaining -= distance;
                step -= distance / outboundSpeed;
                if (outboundRemaining > 0f || step <= 0f)
                    return;
            }

            Vector2 target = player.transform.position;
            Vector2 next = Vector2.MoveTowards(position, target, returnSpeed * step);
            MoveShield(next);
            if (next == target)
            {
                player.HealthCompo.GrantReturnedShield();
                Finish();
            }
        }

        private void MoveShield(Vector2 next)
        {
            Vector2 travel = next - position;
            Physics2D.OverlapCircle(position, radius, filter, overlaps);
            foreach (Collider2D overlap in overlaps)
                overlap.GetComponentInParent<Bullet>()?.TryDestroyBySkill();

            if (travel.sqrMagnitude > 0f)
            {
                Physics2D.CircleCast(position, radius, travel.normalized, filter, hits, travel.magnitude);
                foreach (RaycastHit2D hit in hits)
                    hit.collider.GetComponentInParent<Bullet>()?.TryDestroyBySkill();
            }

            position = next;
            transform.position = new Vector3(next.x, next.y, transform.position.z);
        }

        private void Finish()
        {
            finished = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
