using System.Collections.Generic;
using _01.Scripts.TAE.Combat;
using _01.Scripts.TAE.Utils;
using UnityEngine;

namespace _01.Scripts.TAE.Agents
{
    public class AttackHitBox : MonoBehaviour
    {
        [SerializeField] private BoxCollider2D _hitCol;
        [SerializeField] private ContactFilter2D parryFilter;

        private readonly List<Collider2D> parryHits = new();

        private void Awake()
        {
            if (_hitCol == null)
                _hitCol = GetComponentInChildren<BoxCollider2D>();

            _hitCol.enabled = false;
        }

        public bool TryParry(Vector2 playerPosition, out Vector2 contact)
        {
            var (center, size, angle) = Utility.GetWorldBox(_hitCol);
            Physics2D.OverlapBox(center, size, angle, parryFilter, parryHits);
            Bullet closest = null;
            var closestDistance = float.MaxValue;

            foreach (Collider2D hit in parryHits)
            {
                if (!hit.TryGetComponent(out Bullet bullet) || !bullet.IsParryable) continue;

                Vector2 pos = bullet.transform.position;
                Vector2 local = (Vector2)_hitCol.transform.InverseTransformPoint(pos) - _hitCol.offset;

                float distance = (pos - playerPosition).sqrMagnitude;
                if (distance >= closestDistance || CheckBounds(_hitCol.size * 0.5f, local)) continue;

                closest = bullet;
                closestDistance = distance;
            }

            contact = closest != null ? (Vector2)closest.transform.position : playerPosition;
            return closest != null && closest.TryParry();
        }

        private bool CheckBounds(Vector2 halfSize, Vector2 local)
        {
            return Mathf.Abs(local.x) > halfSize.x || Mathf.Abs(local.y) > halfSize.y;
        }
        private void OnDrawGizmosSelected()
        {
            if (_hitCol == null)
                return;

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            Gizmos.matrix = _hitCol.transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(_hitCol.offset, _hitCol.size);
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}
