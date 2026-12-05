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

        [Serializable]
        private struct CycleOption
        {
            public PatternBase pattern;
            [Min(0.01f)] public float cycleSeconds;
        }

        [SerializeField] private bool useFixedSequence;
        [SerializeField] private CycleOption[] candidates = Array.Empty<CycleOption>();
        [SerializeField, Min(0f)] private float firstAttackDelay;
        [SerializeField, Min(0.1f)] private float duration = 15f;
        [SerializeField, Min(0f)] private float spawnCutoffTime = 13.95f;
        [SerializeField] private PatternSlot[] slots = Array.Empty<PatternSlot>();
        [SerializeField] private Camera targetCamera;
        [SerializeField] private bool autoStart = true;

        private readonly List<Bullet> activeBullets = new();
        private float elapsed;
        private bool isRunning;
        private bool managed;
        private Coroutine cycle;
        private Sprite markerSprite;

        public bool IsComplete => !isRunning && elapsed >= duration;
        public bool CanSpawn => managed || (isRunning && elapsed < spawnCutoffTime);

        private void Start()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;

            if (autoStart)
                StartPhase();
        }

        public void StartCycle(float startWindow)
        {
            StopCycle();
            managed = true;
            if (targetCamera == null) targetCamera = Camera.main;
            if (useFixedSequence)
                cycle = StartCoroutine(RunSlotsRoutine());
            else if (candidates.Length > 0)
                cycle = StartCoroutine(RunCycle(Time.time + startWindow));
        }

        public void StopSpawning()
        {
            StopCycle();
            managed = false;
        }

        public void StopCycle()
        {
            if (cycle != null) StopCoroutine(cycle);
            cycle = null;
        }

        private IEnumerator RunCycle(float stopStartingAt)
        {
            float nextAttack = Time.time + firstAttackDelay;
            while (nextAttack < stopStartingAt)
            {
                while (Time.time < nextAttack)
                    yield return null;

                if (Time.time >= stopStartingAt) yield break;

                CycleOption option = candidates[UnityEngine.Random.Range(0, candidates.Length)];
                if (option.pattern != null)
                    StartCoroutine(option.pattern.Execute(this));

                nextAttack = Time.time + Mathf.Max(0.01f, option.cycleSeconds);
            }
        }

        public void StartPhase()
        {
            EndPhase();
            managed = false;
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

        public Bullet SpawnBullet(PoolItemSO item, Vector3 position, Vector2? direction = null)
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
            if (direction.HasValue) bullet.SetDirection(direction.Value);
            if (!managed) activeBullets.Add(bullet);
            return bullet;
        }

        public Vector2 ViewportPoint(float x, float y)
        {
            return targetCamera.ViewportToWorldPoint(new Vector3(x, y, 0f));
        }

        public SpriteRenderer CreateMarker(Vector2 position, Vector2 size, Color color)
        {
            if (markerSprite == null)
                markerSprite = Sprite.Create(Texture2D.whiteTexture,
                    new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0.5f, 0.5f), Texture2D.whiteTexture.width);

            var marker = new GameObject("Pattern marker").AddComponent<SpriteRenderer>();
            marker.transform.SetParent(transform, false);
            marker.transform.position = position;
            marker.transform.localScale = size;
            marker.sprite = markerSprite;
            marker.color = color;
            marker.sortingOrder = 1;
            return marker;
        }

        private void OnDestroy()
        {
            if (markerSprite != null) Destroy(markerSprite);
        }

        public Vector3 GetTopSpawnPosition(float viewportX)
        {
            Vector3 top = targetCamera.ViewportToWorldPoint(new Vector3(viewportX, 1f, 0f));
            return new Vector3(top.x, top.y + 0.2f, 0f);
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
