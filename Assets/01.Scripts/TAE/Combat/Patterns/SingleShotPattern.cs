using System.Collections;
using _01.Scripts.TAE.Systems;
using UnityEngine;

namespace _01.Scripts.TAE.Combat.Patterns
{
    [CreateAssetMenu(fileName = "SingleShotPattern", menuName = "SO/Running Patterns/Single Shot")]
    public sealed class SingleShotPattern : PatternBase
    {
        [SerializeField] private PoolItemSO bulletItem;
        [SerializeField] private float yOffset;

        public override IEnumerator Execute(PatternRunner runner)
        {
            runner.SpawnBullet(bulletItem, runner.GetRightSpawnPosition(yOffset));
            yield break;
        }
    }
}
