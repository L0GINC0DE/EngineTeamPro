using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class FinalBossParryTimingView : MonoBehaviour
{
    [SerializeField] private SpriteRenderer playerVisual;

    private readonly List<Cue> cues = new();

    internal static Cue Begin(Transform defender, KTH_AttackBundle attack, MonoBehaviour source,
        float duration, bool followsProjectile = false)
    {
        if (duration <= 0f || !attack.Profile().CanParry || defender == null)
            return null;

        // 씬에 미리 붙여두지 않은 배틀 씬(PlayerTest 등)에서는 처음 쓸 때 자동으로 붙임.
        if (!defender.TryGetComponent(out FinalBossParryTimingView view))
            view = Attach(defender);
        if (view == null || !view.isActiveAndEnabled || view.playerVisual == null)
            return null;

        var cue = new Cue(view.playerVisual.transform, source, duration, followsProjectile);
        view.cues.Add(cue);
        return cue;
    }

    private static FinalBossParryTimingView Attach(Transform defender)
    {
        if (!defender.TryGetComponent(out Parry _)) return null;

        var appearance = defender.GetComponentInChildren<PlayerAppearance>();
        SpriteRenderer visual = appearance != null && appearance.BodyRenderer != null
            ? appearance.BodyRenderer
            : defender.GetComponentInChildren<SpriteRenderer>();
        if (visual == null) return null;

        var view = defender.gameObject.AddComponent<FinalBossParryTimingView>();
        view.playerVisual = visual;
        return view;
    }

    private void LateUpdate()
    {
        for (int i = cues.Count - 1; i >= 0; i--)
        {
            Cue cue = cues[i];
            if (cue.ContactFrame == Time.frameCount) continue;

            if (cue.IsFinished)
            {
                cue.Dispose();
                cues.RemoveAt(i);
            }
            else cue.Draw();
        }
    }

    private void OnDisable()
    {
        foreach (Cue cue in cues) cue.Dispose();
        cues.Clear();
    }

    internal sealed class Cue
    {
        private readonly MonoBehaviour source;
        private readonly double startedAt = Time.timeAsDouble;
        private readonly float duration;
        private readonly bool followsProjectile;
        private AttackTimingRing ring;
        private float projectileProgress;

        internal int ContactFrame { get; private set; } = -1;
        internal bool IsFinished => ContactFrame >= 0 || source == null || !source.isActiveAndEnabled
            || Time.timeAsDouble - startedAt >= duration;

        internal Cue(Transform visual, MonoBehaviour source, float duration, bool followsProjectile)
        {
            this.source = source;
            this.duration = duration;
            this.followsProjectile = followsProjectile;
            ring = new AttackTimingRing(visual);
            ring.Draw(0f);
        }

        internal void TrackProjectile(float progress) => projectileProgress = Mathf.Max(projectileProgress, progress);

        internal void Draw()
        {
            float progress = followsProjectile ? projectileProgress : (float)(Time.timeAsDouble - startedAt) / duration;
            ring.Draw(Mathf.Min(.98f, progress));
        }

        internal void Contact()
        {
            if (ring == null || ContactFrame >= 0) return;
            ContactFrame = Time.frameCount;
            ring.Draw(1f);
        }

        internal void Dispose()
        {
            ring.Dispose();
            ring = null;
        }
    }
}
