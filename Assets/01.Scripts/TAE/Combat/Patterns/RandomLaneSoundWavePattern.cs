using System.Collections;
using _01.Scripts.TAE.Systems;
using UnityEngine;

namespace _01.Scripts.TAE.Combat.Patterns
{
    [CreateAssetMenu(menuName = "SO/Running Patterns/Random Lane Sound Waves")]
    public sealed class RandomLaneSoundWavePattern : PatternBase
    {
        [SerializeField] private PoolItemSO bulletItem;
        [SerializeField] private float upperY = 2f;
        [SerializeField] private float lowerY = -2f;
        [SerializeField, Min(1)] private int shotCount = 6;
        [SerializeField, Min(0.01f)] private float interval = 0.85f;

        public override IEnumerator Execute(PatternRunner runner)
        {
            float startedAt = Time.time;
            for (int shot = 0; shot < shotCount; shot++)
            {
                while (Time.time - startedAt < shot * interval)
                    yield return null;

                if (!runner.CanSpawn) yield break;

                float y = Random.Range(0, 2) == 0 ? upperY : lowerY;
                runner.SpawnBullet(bulletItem, runner.GetRightSpawnPosition(y), Vector2.left);
            }
        }
    }
}
