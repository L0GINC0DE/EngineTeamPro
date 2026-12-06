using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// UI를 3 → 2 → 2 웨이브로 부채꼴로 펼쳤다가 휘어지며 플레이어에게 날림. 웨이브 하나 = 패링 1번
// 스프라이트는 실행할 때마다 섞어서 하나씩 꺼내 씀 (한 번 나온 건 그 실행 동안 다시 안 나옴)
public class KTH_LastBossPattern2 : KTH_BossAction
{
    [SerializeField] private KTH_RandomSpriteListSo spriteListSo;
    [SerializeField] private KTH_AttackBundle bundle = new();
    [SerializeField] private KTH_UiThrowStyle style = new();

    [Header("웨이브")]
    [SerializeField] private int[] waves = { 3, 2, 2 };
    [SerializeField] private float waveInterval = 0.7f;
    [SerializeField] private float spreadAngle = 110f;  // 3개 웨이브 부채꼴 전체 각도, 2개는 그 사이로 나감
    [SerializeField] private float spawnDistance = 2.5f;
    [SerializeField] private float curve = 4f;          // 바깥으로 휘는 정도

    [Header("애니메이션")]
    [SerializeField] private string throwTrigger = "IsThrow";

    private readonly List<Sprite> bag = new();

    public override void Execute(KTH_Boss kthBoss) => ExecuteTurn(kthBoss, false, null);

    // The turn ends once every UI of every wave is gone.
    public override void ExecuteTurn(KTH_Boss kthBoss, bool enhanced, Action onComplete)
    {
        int remaining = 0;
        foreach (int c in waves) remaining += Mathf.Max(0, c);
        if (kthBoss.target == null || remaining == 0)
        {
            onComplete?.Invoke();
            return;
        }

        void Gone(int amount)
        {
            if (remaining <= 0) return;
            remaining -= amount;
            if (remaining <= 0) onComplete?.Invoke();
        }

        int max = 1;
        foreach (int c in waves) max = Mathf.Max(max, c);
        float step = max > 1 ? spreadAngle / (max - 1) : 0f;

        RefillBag();
        for (int w = 0; w < waves.Length; w++)
        {
            int count = waves[w];
            DOVirtual.DelayedCall(w * waveInterval, () => Wave(kthBoss, count, step, Gone)).SetLink(gameObject);
        }
    }

    private void Wave(KTH_Boss kthBoss, int count, float step, Action<int> gone)
    {
        if (kthBoss.target == null)
        {
            gone(count);
            return;
        }

        Vector3 origin = kthBoss.transform.position;
        Vector2 toTarget = ((Vector2)(kthBoss.target.position - origin)).normalized;

        List<KTH_Ui> group = new();
        List<Vector2> bends = new();
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Quaternion.Euler(0f, 0f, (i - (count - 1) * 0.5f) * step) * toTarget;
            KTH_Ui ui = Spawn(origin, dir);
            ui.Finished += () => gone(1);
            group.Add(ui);
            bends.Add(dir * curve);
        }

        Animator animator = kthBoss.GetComponentInChildren<Animator>();
        if (animator != null && !string.IsNullOrEmpty(throwTrigger))
            animator.SetTrigger(throwTrigger);

        KTH_Throw.Windup(kthBoss, bundle, style.windup, () => Fly(kthBoss, group, bends));
    }

    private KTH_Ui Spawn(Vector3 origin, Vector2 dir)
    {
        // 보스가 뒤집혀도 안 뒤집히게 부모 없이 생성
        GameObject go = new GameObject("UI");
        go.transform.SetPositionAndRotation(origin, KTH_Throw.Facing(dir));
        go.transform.localScale = Vector3.zero;
        go.AddComponent<SpriteRenderer>();
        go.AddComponent<BoxCollider2D>();

        KTH_Ui ui = go.AddComponent<KTH_Ui>();
        ui.Setup(NextSprite());

        go.transform.DOMove(origin + (Vector3)(dir * spawnDistance), style.windup).SetEase(Ease.OutBack).SetLink(go);
        go.transform.DOScale(1f, style.windup).SetEase(Ease.OutBack).SetLink(go);
        return ui;
    }

    private void Fly(KTH_Boss kthBoss, List<KTH_Ui> group, List<Vector2> bends)
    {
        List<Tween> tweens = new();
        bool hit = false;
        var cue = FinalBossParryTimingView.Begin(kthBoss.target, bundle, this, style.flyDuration, followsProjectile: true);

        Action judge = KTH_Throw.Judge(kthBoss, bundle, kthBoss.transform.position, waves.Length, r =>
        {
            foreach (KTH_Ui ui in group)
            {
                if (ui == null) continue;
                if (r.parried) ui.FlyAway(kthBoss, style);
                else Destroy(ui.gameObject);
            }
        });

        void OnHit()
        {
            if (hit) return;
            hit = true;
            cue?.Contact();
            foreach (Tween t in tweens) t.Kill();
            judge();
        }

        for (int i = 0; i < group.Count; i++)
        {
            if (group[i] == null) continue;
            group[i].transform.DOKill();
            tweens.Add(KTH_Throw.Curve(group[i].transform, kthBoss.target, bends[i], style.flyDuration, OnHit,
                onContactProgress: cue != null ? cue.TrackProjectile : null).SetLink(group[i].gameObject));
        }
    }

    private void RefillBag()
    {
        bag.Clear();
        if (spriteListSo == null) return;
        bag.AddRange(spriteListSo.SpriteList);
        for (int i = bag.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (bag[i], bag[j]) = (bag[j], bag[i]);
        }
    }

    // 다 쓰면(스프라이트가 모자라면) 다시 섞어서 채움
    private Sprite NextSprite()
    {
        if (bag.Count == 0) RefillBag();
        if (bag.Count == 0) return null;
        Sprite s = bag[^1];
        bag.RemoveAt(bag.Count - 1);
        return s;
    }
}
