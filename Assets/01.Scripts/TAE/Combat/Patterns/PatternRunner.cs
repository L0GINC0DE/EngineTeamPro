using System;
using System.Collections;
using System.Collections.Generic;
using _01.Scripts.TAE.Systems;
using UnityEngine;

namespace _01.Scripts.TAE.Combat.Patterns
{
    public sealed class PatternRunner : MonoBehaviour
    {
        [Serializable]
        private struct PatternSlot
        {
            [Min(0f)] public float delayAfterPrevious;
            public PatternBase pattern;
        }

        [SerializeField, Min(0.1f)] private float duration = 15f;
        [SerializeField, Min(0f)] private float spawnCutoffTime = 13.95f;
        [SerializeField] private PatternSlot[] slots = Array.Empty<PatternSlot>();
        [SerializeField] private Camera targetCamera;
        [SerializeField] private bool autoStart = true;

        private readonly List<Bullet> activeBullets = new();
        private float elapsed;
        private bool isRunning;

        public bool IsComplete => !isRunning && elapsed >= duration;
        public bool CanSpawn => isRunning && elapsed < spawnCutoffTime;

        private void Start()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;

            if (autoStart)
                StartPhase();
        }

        public void StartPhase()
        {
            EndPhase();
            elapsed = 0f;
            isRunning = true;
            StartCoroutine(RunSlotsRoutine());
        }

        private void Update()
        {
            if (!isRunning) return;

            elapsed += Time.deltaTime;
            if (elapsed >= duration)
                EndPhase();
        }

        private IEnumerator RunSlotsRoutine()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].delayAfterPrevious > 0f)
                    yield return new WaitForSeconds(slots[i].delayAfterPrevious);

                if (!CanSpawn) yield break;

                PatternBase pattern = slots[i].pattern;
                if (pattern == null) continue;

                Debug.Log($"[PatternRunner] 슬롯 {i} 시작 ({elapsed:F2}s)");
                yield return StartCoroutine(pattern.Execute(this));
            }
        }

        public Bullet SpawnBullet(PoolItemSO item, Vector3 position)
        {
            if (!CanSpawn || item == null)
            {
                if (isRunning && elapsed >= spawnCutoffTime)
                    Debug.Log($"[PatternRunner] 컷오프({spawnCutoffTime:F2}s) 이후 생성 차단 ({elapsed:F2}s)");
                return null;
            }

            Bullet bullet = PoolManager.Instance.Pop(item.ItemName) as Bullet;
            if (bullet == null) return null;

            bullet.transform.SetPositionAndRotation(position, item.Prefab.transform.rotation);
            activeBullets.Add(bullet);
            return bullet;
        }

        public Vector3 GetRightSpawnPosition(float yOffset = 0f)
        {
            if (targetCamera == null) return new Vector3(0f, yOffset, 0f);

            float halfWidth = targetCamera.orthographicSize * targetCamera.aspect;
            return new Vector3(targetCamera.transform.position.x + halfWidth + 0.1f, yOffset, 0f);
        }

        public void EndPhase()
        {
            if (isRunning)
                Debug.Log($"[PatternRunner] 구간 종료 정리 ({elapsed:F2}s)");

            isRunning = false;
            StopAllCoroutines();

            for (int i = 0; i < activeBullets.Count; i++)
            {
                if (activeBullets[i] != null && activeBullets[i].gameObject.activeSelf)
                    activeBullets[i].ForceReturn();
            }
            activeBullets.Clear();
        }
    }
}
