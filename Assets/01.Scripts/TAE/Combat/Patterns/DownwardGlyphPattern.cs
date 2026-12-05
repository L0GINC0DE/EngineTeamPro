using System.Collections;
using _01.Scripts.TAE.Systems;
using UnityEngine;

namespace _01.Scripts.TAE.Combat.Patterns
{
    [CreateAssetMenu(menuName = "SO/Running Patterns/Downward Glyphs")]
    public sealed class DownwardGlyphPattern : PatternBase
    {
        [SerializeField] private PoolItemSO normalBullet;
        [SerializeField] private PoolItemSO parryBullet;
        [SerializeField, Min(0.1f)] private float duration = 4f;
        [SerializeField, Min(0.01f)] private float minInterval = 0.15f;
        [SerializeField, Min(0.01f)] private float maxInterval = 0.25f;
        [SerializeField, Range(0f, 90f)] private float halfAngle = 25f;
        [SerializeField, Min(1)] private int parryEvery = 3;

        public override IEnumerator Execute(PatternRunner runner)
        {
            float startedAt = Time.time;
            float nextShot = 0f;
            int shot = 0;
            while (nextShot < duration && runner.CanSpawn)
            {
                if (Time.time - startedAt < nextShot)
                {
                    yield return null;
                    continue;
                }

                PoolItemSO item = ++shot % parryEvery == 0 ? parryBullet : normalBullet;
                Vector3 position = runner.GetTopSpawnPosition(Random.Range(0.15f, 0.85f));
                Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-halfAngle, halfAngle)) * Vector2.down;
                runner.SpawnBullet(item, position, direction);
                nextShot += Random.Range(minInterval, maxInterval);
            }
        }
    }
}
