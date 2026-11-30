using _01.Scripts.TAE.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _01.Scripts.TAE.Test
{
    [RequireComponent(typeof(Camera))]
    public sealed class TestBulletFire : MonoBehaviour
    {
        [SerializeField] private Bullet bulletPrefab;
        [SerializeField] private Transform fireHeight;
        private Camera testCamera;
        private Bullet lastBullet;

        private void Awake() => testCamera = GetComponent<Camera>();

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.rKey.wasPressedThisFrame)
                Fire();
            if (keyboard.tKey.wasPressedThisFrame && lastBullet != null)
                lastBullet.SetParryable(true);
        }

        private void Fire()
        {
            if (bulletPrefab == null)
                return;

            float halfWidth = testCamera.orthographicSize * testCamera.aspect;
            Vector3 spawn = fireHeight != null ? fireHeight.position : Vector3.zero;
            spawn.x = testCamera.transform.position.x + halfWidth + 0.1f;
            lastBullet = Instantiate(bulletPrefab, spawn, bulletPrefab.transform.rotation);
        }
    }
}
