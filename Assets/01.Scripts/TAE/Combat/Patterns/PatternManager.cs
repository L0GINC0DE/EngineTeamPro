using System;
using _01.Scripts.TAE.CoreLib;
using UnityEngine;
using _01.Scripts.TAE.Players;

namespace _01.Scripts.TAE.Combat.Patterns
{
    public sealed class PatternManager : MonoSingleton<PatternManager>
    {
        [Serializable]
        private struct Page
        {
            [Min(0f)] public float duration;
            [Min(0f)] public float attackGap;
            public PatternRunner[] runners;
            public bool lockSkills;
            [Min(0f)] public float finaleAt;
            public PatternRunner[] finaleRunners;
        }

        [SerializeField] private Page[] pages = Array.Empty<Page>();

        private int pageIndex = -1;
        private float elapsed;
        private SkillModule skills;
        private bool finaleStarted;

        public bool IsComplete => pageIndex >= pages.Length;
        public float RemainingSeconds
        {
            get
            {
                float remaining = 0f;
                for (int i = Mathf.Max(0, pageIndex); i < pages.Length; i++)
                {
                    if (pages[i].duration <= 0f) return float.PositiveInfinity;
                    remaining += pages[i].duration;
                }
                return Mathf.Max(0f, remaining - elapsed);
            }
        }

        private void Start()
        {
            RunPlayer player = FindFirstObjectByType<RunPlayer>();
            if (player != null) skills = player.SkillCompo;
            NextPage();
        }

        private void Update()
        {
            if (pageIndex < 0 || IsComplete) return;

            elapsed += Time.deltaTime;
            Page page = pages[pageIndex];
            if (!finaleStarted && page.finaleAt > 0f && elapsed >= page.finaleAt && page.finaleRunners is { Length: > 0 })
            {
                finaleStarted = true;
                foreach (PatternRunner runner in page.runners)
                    runner.StopSpawning();

                foreach (PatternRunner runner in page.finaleRunners)
                    runner.StartCycle(page.duration - elapsed - page.attackGap);
            }

            if (page.duration > 0f && elapsed >= page.duration)
                NextPage();
        }

        public void NextPage()
        {
            if (IsComplete) return;

            StopCurrentPage();
            pageIndex++;
            elapsed = 0f;
            finaleStarted = false;
            if (IsComplete) return;

            Page page = pages[pageIndex];
            if (page.lockSkills) skills?.SetLocked(true);
            float startWindow = page.duration > 0f
                ? Mathf.Max(0f, page.duration - page.attackGap)
                : float.PositiveInfinity;

            if (page.finaleAt > 0f && page.finaleRunners is { Length: > 0 })
                startWindow = Mathf.Min(startWindow, page.finaleAt);

            foreach (PatternRunner runner in page.runners)
                runner.StartCycle(startWindow);
        }

        public void StopOtherAttacks(PatternRunner continuingRunner)
        {
            if (pageIndex < 0 || IsComplete) return;

            foreach (PatternRunner runner in pages[pageIndex].runners)
                if (runner != continuingRunner) runner.StopSpawning();
        }

        private void OnDisable() => StopCurrentPage();

        private void StopCurrentPage()
        {
            if (pageIndex < 0 || IsComplete) return;

            if (pages[pageIndex].lockSkills) skills?.SetLocked(false);

            Page page = pages[pageIndex];
            foreach (PatternRunner runner in page.runners)
                if (runner != null) runner.StopCycle();

            if (!finaleStarted) return;
            foreach (PatternRunner runner in page.finaleRunners)
                if (runner != null) runner.StopCycle();
        }
    }
}
