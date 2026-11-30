using System.Collections;
using _01.Scripts.TAE.Combat;
using UnityEngine;

namespace _01.Scripts.TAE.Test
{
    [RequireComponent(typeof(Camera))]
    public sealed class TestBulletFire : MonoBehaviour
    {
        [SerializeField] private Bullet[] bulletPrefabs;
        [SerializeField] private Transform fireHeight;
        [SerializeField, Min(0.1f)] private float fireInterval = 1.5f;

        private Camera testCamera;
        private int nextIndex;

        private void Awake() => testCamera = GetComponent<Camera>();

        private IEnumerator Start()
        {
            var wait = new WaitForSeconds(fireInterval);
            while (true)
            {
                FireNext();
                yield return wait;
            }
        }

        private void FireNext()
        {
            if (bulletPrefabs == null || bulletPrefabs.Length == 0) return;

            Bullet prefab = bulletPrefabs[nextIndex % bulletPrefabs.Length];
            nextIndex++;
            if (prefab == null) return;

            float halfWidth = testCamera.orthographicSize * testCamera.aspect;
            Vector3 spawn = fireHeight != null ? fireHeight.position : Vector3.zero;
            spawn.x = testCamera.transform.position.x + halfWidth + 0.1f;

            Instantiate(prefab, spawn, prefab.transform.rotation);
        }
    }
}
