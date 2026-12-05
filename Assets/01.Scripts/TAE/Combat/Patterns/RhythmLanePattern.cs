using System.Collections;
using _01.Scripts.TAE.Systems;
using UnityEngine;

namespace _01.Scripts.TAE.Combat.Patterns
{
    [CreateAssetMenu(menuName = "SO/Running Patterns/Three Lane Rhythm")]
    public sealed class RhythmLanePattern : PatternBase
    {
        [SerializeField] private PoolItemSO normalBullet;
        [SerializeField] private PoolItemSO parryBullet;
        [SerializeField, Min(0.1f)] private float laneSpacing = 2f;
        [SerializeField, Min(1)] private int beats = 16;
        [SerializeField, Min(0.01f)] private float beatInterval = 1f;

        public override IEnumerator Execute(PatternRunner runner)
        {
            var markers = new SpriteRenderer[3];
            float width = runner.ViewportPoint(1f, 0.5f).x - runner.ViewportPoint(0f, 0.5f).x;
            for (int lane = 0; lane < markers.Length; lane++)
            {
                float y = (lane - 1) * laneSpacing;
                markers[lane] = runner.CreateMarker(new Vector2(runner.ViewportPoint(0.5f, 0.5f).x, y),
                    new Vector2(width, 0.025f), new Color(0.45f, 0.8f, 1f, 0.5f));
            }

            try
            {
                float start = Time.time;
                for (int beat = 0; beat < beats; beat++)
                {
                    while (Time.time - start < beat * beatInterval)
                        yield return null;

                    if (!runner.CanSpawn) yield break;

                    int parryLane = Random.Range(0, 3);
                    for (int lane = 0; lane < 3; lane++)
                    {
                        float y = (lane - 1) * laneSpacing;
                        PoolItemSO item = lane == parryLane ? parryBullet : normalBullet;
                        Bullet bullet = runner.SpawnBullet(item, runner.GetRightSpawnPosition(y), Vector2.left);
                        if (bullet != null) bullet.transform.localScale = parryBullet.Prefab.transform.localScale;
                    }
                }
                yield return new WaitForSeconds(beatInterval);
            }
            finally
            {
                foreach (SpriteRenderer marker in markers)
                    if (marker != null) Destroy(marker.gameObject);
            }
        }
    }
}
