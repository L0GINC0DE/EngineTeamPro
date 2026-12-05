using System.Collections;
using _01.Scripts.TAE.Players;
using _01.Scripts.TAE.Systems;
using UnityEngine;

namespace _01.Scripts.TAE.Combat.Patterns
{
    [CreateAssetMenu(menuName = "SO/Running Patterns/Aimed Glyphs")]
    public sealed class AimedGlyphPattern : PatternBase
    {
        [SerializeField] private PoolItemSO bulletItem;
        [SerializeField] private float spawnY = 0.5f;
        [SerializeField, Min(1)] private int shotCount = 6;
        [SerializeField, Min(0.01f)] private float interval = 0.7f;

        public override IEnumerator Execute(PatternRunner runner)
        {
            RunPlayer player = FindFirstObjectByType<RunPlayer>();
            if (player == null) yield break;

            float startedAt = Time.time;
            for (int shot = 0; shot < shotCount; shot++)
            {
                while (Time.time - startedAt < shot * interval)
                    yield return null;

                if (!runner.CanSpawn || player == null || player.HealthCompo.IsDead)
                    yield break;

                Vector3 position = runner.GetRightSpawnPosition(spawnY);
                runner.SpawnBullet(bulletItem, position, player.transform.position - position);
            }
        }
    }
}
