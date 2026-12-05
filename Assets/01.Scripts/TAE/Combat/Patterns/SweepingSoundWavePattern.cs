using System.Collections;
using _01.Scripts.TAE.Systems;
using UnityEngine;

namespace _01.Scripts.TAE.Combat.Patterns
{
    [CreateAssetMenu(menuName = "SO/Running Patterns/Sweeping Sound Waves")]
    public sealed class SweepingSoundWavePattern : PatternBase
    {
        [SerializeField] private PoolItemSO bulletItem;
        [SerializeField] private PoolItemSO thrownSpeaker;
        [SerializeField] private float spawnY;
        [SerializeField, Min(0.01f)] private float roundTripSeconds = 4f;
        [SerializeField, Min(0.01f)] private float shotInterval = 0.08f;
        [SerializeField, Range(0f, 89f)] private float halfAngle = 30f;

        public override IEnumerator Execute(PatternRunner runner)
        {
            Vector3 origin = runner.GetRightSpawnPosition(spawnY);
            float startedAt = Time.time;
            float duration = roundTripSeconds * 2f;
            int intervals = Mathf.Max(1, Mathf.RoundToInt(duration / shotInterval));

            for (int shot = 0; shot <= intervals; shot++)
            {
                float scheduledTime = duration * shot / intervals;
                while (Time.time - startedAt < scheduledTime)
                    yield return null;

                if (!runner.CanSpawn) yield break;

                float sweep = Mathf.PingPong(scheduledTime / roundTripSeconds * 2f, 1f);
                float angle = Mathf.Lerp(-halfAngle, halfAngle, sweep);
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector2.left;
                runner.SpawnBullet(bulletItem, origin, direction);
            }

            if (thrownSpeaker != null)
                runner.SpawnBullet(thrownSpeaker, origin, Vector2.left);
        }
    }
}
