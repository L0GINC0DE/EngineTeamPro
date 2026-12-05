using System.Collections;
using _01.Scripts.TAE.Players;
using _01.Scripts.TAE.Systems;
using UnityEngine;

namespace _01.Scripts.TAE.Combat.Patterns
{
    [CreateAssetMenu(menuName = "SO/Running Patterns/Rest Fire")]
    public sealed class RestFirePattern : PatternBase
    {
        private enum Attack { Barrage, Wall, Pillar, Fireball, MultiFireball, Split, Branches }

        [SerializeField] private Attack attack;
        [SerializeField] private PoolItemSO fire;
        [SerializeField] private PoolItemSO parryFire;
        [SerializeField] private PoolItemSO explosion;
        [SerializeField] private PoolItemSO fallingBranch;
        [SerializeField] private PatternBase finaleFireballs;
        [SerializeField, Min(1)] private int shots = 4;
        [SerializeField, Min(0.05f)] private float interval = 0.8f;
        [SerializeField, Min(0.01f)] private float pillarStepInterval = 0.14f;
        [SerializeField, Range(0.5f, 1f)] private float wallSpeedMultiplier = 0.75f;
        [SerializeField, Min(2)] private int multiFireballTargets = 3;
        [SerializeField] private bool enhancedExplosion;

        public override IEnumerator Execute(PatternRunner runner)
        {
            if (attack == Attack.Branches)
            {
                yield return RunBranches(runner);
                yield break;
            }

            RunPlayer player = FindFirstObjectByType<RunPlayer>();
            for (int shot = 0; shot < shots && runner.CanSpawn; shot++)
            {
                float y = runner.ViewportPoint(1f, Random.Range(0.28f, 0.77f)).y;
                Vector3 right = runner.GetRightSpawnPosition(y);
                switch (attack)
                {
                    case Attack.Barrage:
                        runner.SpawnBullet(shot % 3 == 2 ? parryFire : fire, right);
                        break;
                    case Attack.Wall:
                        if (player != null && player.MoveCompo.TopDownBounds is Rect bounds)
                            LaunchWall(runner, bounds);
                        break;
                    case Attack.Pillar:
                        yield return RunPillar(runner);
                        break;
                    case Attack.Fireball:
                    case Attack.MultiFireball:
                        if (player == null) yield break;
                        Vector2 target = player.transform.position;
                        LaunchFireball(runner, right, target);
                        if (attack == Attack.MultiFireball)
                        {
                            for (int targetIndex = 1; targetIndex < multiFireballTargets; targetIndex++)
                            {
                                float sign = targetIndex % 2 == 0 ? 1f : -1f;
                                float offset = ((targetIndex + 1) / 2) * 0.8f * sign;
                                LaunchFireball(runner, right, target + new Vector2(offset, -offset));
                            }
                        }
                        break;
                    case Attack.Split:
                        Bullet parent = runner.SpawnBullet(fire, right);
                        parent?.OnTravelComplete(4f, point =>
                        {
                            for (int i = -1; i <= 1; i++)
                                runner.SpawnBullet(fire, point, Quaternion.Euler(0f, 0f, i * 22.5f) * Vector2.left);
                        });
                        break;
                }

                if (shot + 1 < shots)
                    yield return new WaitForSeconds(attack == Attack.Barrage ? Random.Range(interval * 0.75f, interval * 1.25f) : interval);
            }
        }

        private void LaunchWall(PatternRunner runner, Rect bounds)
        {
            const int laneCount = 6;
            int opening = Random.Range(1, laneCount - 2);
            for (int lane = 0; lane < laneCount; lane++)
            {
                if (lane == opening || lane == opening + 1) continue;

                float y = Mathf.Lerp(bounds.yMin, bounds.yMax, lane / (float)(laneCount - 1));
                var item = lane == opening - 1 ? parryFire : fire;
                runner.SpawnBullet(item, runner.GetRightSpawnPosition(y))?.SetSpeedMultiplier(wallSpeedMultiplier);
            }
        }

        private void LaunchFireball(PatternRunner runner, Vector2 origin, Vector2 target)
        {
            Bullet projectile = runner.SpawnBullet(fire, origin, target - origin);
            projectile?.OnTravelComplete(Vector2.Distance(origin, target), point =>
            {
                runner.SpawnBullet(explosion, point);
                if (!enhancedExplosion) return;

                for (int i = 0; i < 8; i++)
                    runner.SpawnBullet(fire, point, Quaternion.Euler(0f, 0f, i * 45f) * Vector2.right);
            }, true);
        }

        private IEnumerator RunPillar(PatternRunner runner)
        {
            float viewportX = Random.Range(0.15f, 0.85f);
            Vector2 bottom = runner.ViewportPoint(viewportX, 0.15f);
            Vector2 top = runner.ViewportPoint(viewportX, 0.85f);
            SpriteRenderer warning = runner.CreateMarker((top + bottom) * 0.5f,
                new Vector2(0.33f, top.y - bottom.y), new Color(1f, 0.4f, 0.1f, 0.4f));
            yield return new WaitForSeconds(0.55f);
            Destroy(warning.gameObject);

            bool fromTop = Random.value < 0.5f;
            Vector2 origin = fromTop ? top : bottom;
            Vector2 direction = fromTop ? Vector2.down : Vector2.up;
            for (int i = 0; i < 6 && runner.CanSpawn; i++)
            {
                runner.SpawnBullet(explosion, origin + direction * ((top.y - bottom.y) * i / 5f));
                yield return new WaitForSeconds(pillarStepInterval);
            }
        }

        private IEnumerator RunBranches(PatternRunner runner)
        {
            var branches = new SpriteRenderer[5];
            Vector2 first = runner.ViewportPoint(0.1f, 0.88f);
            Vector2 last = runner.ViewportPoint(0.9f, 0.88f);
            float width = (last.x - first.x) / branches.Length;
            for (int i = 0; i < branches.Length; i++)
            {
                Vector2 position = first + Vector2.right * (i + 0.5f) * width;
                branches[i] = runner.CreateMarker(position, new Vector2(0.02f, 0.18f), new Color(0.38f, 0.17f, 0.07f));
                float start = Time.time;
                while (Time.time - start < 0.18f)
                {
                    branches[i].transform.localScale = new Vector3(Mathf.Lerp(0.02f, width, (Time.time - start) / 0.18f), 0.18f, 1f);
                    yield return null;
                }
                branches[i].transform.localScale = new Vector3(width, 0.18f, 1f);
            }

            foreach (SpriteRenderer branch in branches) branch.color = new Color(1f, 0.42f, 0.07f);
            RunPlayer player = FindFirstObjectByType<RunPlayer>();
            for (int i = 0; i < shots && runner.CanSpawn && player != null && !player.HealthCompo.IsDead; i++)
            {
                Vector2 position = branches[Random.Range(0, branches.Length)].transform.position;
                Vector2 direction = (Vector2)player.transform.position - position;
                runner.SpawnBullet(fire, position, direction);
                yield return new WaitForSeconds(interval);
            }

            if (finaleFireballs != null)
            {
                PatternManager.Instance.StopOtherAttacks(runner);
                yield return finaleFireballs.Execute(runner);
            }

            foreach (SpriteRenderer branch in branches)
            {
                Vector2 position = branch.transform.position;
                Vector2 bottom = new Vector2(position.x, runner.ViewportPoint(0f, 0.1f).y);
                SpriteRenderer warning = runner.CreateMarker((position + bottom) * 0.5f,
                    new Vector2(width, position.y - bottom.y), new Color(1f, 0.4f, 0.1f, 0.25f));
                yield return new WaitForSeconds(0.35f);
                Destroy(warning.gameObject);
                Destroy(branch.gameObject);
                Bullet piece = runner.SpawnBullet(fallingBranch, position, Vector2.down);
                if (piece != null) piece.transform.localScale = new Vector3(width, 0.22f, 1f);
                yield return new WaitForSeconds(0.35f);
            }
        }
    }
}
