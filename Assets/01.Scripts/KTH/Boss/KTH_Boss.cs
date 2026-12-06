using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using _01.Scripts.TAE.Agents;
using UnityEngine;
using Random = UnityEngine.Random;

public class KTH_Boss : KTH_Enemy
{
    [SerializeField]private List<KTH_BossAction> patterns = new();
    [SerializeField]private Transform _target;
    [SerializeField] private bool useManagedTurns;

    [SerializeField] private bool randomOrder = true;
    [SerializeField] private bool noRepeat = true;

    [SerializeField] private bool absorbOnDeath;
    [SerializeField] private Color deathOrbColor = Color.white;
    [SerializeField] private float deathOrbSize = 1.2f;
    [SerializeField] private float morphDuration = 0.45f;
    [SerializeField] private float jumpPower = 3f;
    [SerializeField] private float jumpDuration = 0.7f;
    [SerializeField] private float absorbDuration = 0.2f;

    public bool IsDying { get; private set; }
    internal Func<KTH_BossAction, IEnumerator> BeforePattern { get; set; }
    private static Sprite circleSprite;

    public Transform target => _target;
    public bool UsesManagedTurns => useManagedTurns;
    public void EnableManagedTurns() => useManagedTurns = true;
    int index = -1;
    private int lastIndex = -1;
    private KTH_BossAction reserved;
    private bool reservedEnhanced;

    private void Awake()
    {
        if (_target == null)
        {
            KTH_ParryModule player = FindAnyObjectByType<KTH_ParryModule>();
            if (player != null) _target = player.transform;
        }
    }

    private void Start()
    {
        if (absorbOnDeath && TryGetComponent(out HealthModule health))
            health.OnDead += PlayDeath;
    }

    private void OnDestroy()
    {
        if (TryGetComponent(out HealthModule health))
            health.OnDead -= PlayDeath;
    }

    private void PlayDeath()
    {
        if (IsDying || _target == null) return;
        IsDying = true;

        if (TryGetComponent(out BossHitShake shake)) shake.enabled = false;
        foreach (Animator animator in GetComponentsInChildren<Animator>()) animator.enabled = false;

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        SpriteRenderer main = TryGetComponent(out SpriteRenderer own) ? own : renderers.Length > 0 ? renderers[0] : null;
        Vector3 start = main != null ? main.bounds.center : transform.position;
        start.z = transform.position.z;
        Renderer targetRenderer = _target.GetComponentInChildren<Renderer>();
        Vector3 end = targetRenderer != null ? targetRenderer.bounds.center : _target.position;
        end.z = start.z;

        GameObject orb = new GameObject("DeathOrb");
        orb.transform.position = start;
        orb.transform.localScale = Vector3.zero;
        SpriteRenderer orbRenderer = orb.AddComponent<SpriteRenderer>();
        orbRenderer.sprite = GetCircleSprite();
        orbRenderer.color = deathOrbColor;

        TrailRenderer trail = orb.AddComponent<TrailRenderer>();
        trail.emitting = false;
        trail.time = 0.25f;
        trail.widthMultiplier = deathOrbSize * 0.8f;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.startColor = deathOrbColor;
        trail.endColor = new Color(deathOrbColor.r, deathOrbColor.g, deathOrbColor.b, 0f);
        trail.numCapVertices = 4;

        if (main != null)
        {
            orbRenderer.sharedMaterial = main.sharedMaterial;
            orbRenderer.sortingLayerID = main.sortingLayerID;
            orbRenderer.sortingOrder = main.sortingOrder + 10;
            trail.sharedMaterial = main.sharedMaterial;
            trail.sortingLayerID = main.sortingLayerID;
            trail.sortingOrder = main.sortingOrder + 9;
        }

        Sequence seq = DOTween.Sequence().SetLink(orb);
        seq.Insert(0f, transform.DOScale(transform.localScale * 0.2f, morphDuration).SetEase(Ease.InBack));
        foreach (SpriteRenderer r in renderers)
            seq.Insert(0f, r.DOFade(0f, morphDuration).SetEase(Ease.InQuad));
        seq.Insert(morphDuration * 0.35f, orb.transform.DOScale(deathOrbSize, morphDuration).SetEase(Ease.OutBack));
        seq.AppendCallback(() =>
        {
            foreach (SpriteRenderer r in renderers) r.enabled = false;
        });
        seq.AppendInterval(0.15f);
        seq.AppendCallback(() => trail.emitting = true);
        seq.Append(orb.transform.DOJump(end, jumpPower, 1, jumpDuration).SetEase(Ease.InSine));
        seq.Append(orb.transform.DOScale(0f, absorbDuration).SetEase(Ease.InBack));
        seq.Join(_target.DOPunchScale(Vector3.one * 0.15f, 0.3f, 6, 0.5f));
        seq.AppendCallback(() => trail.emitting = false);
        seq.AppendInterval(trail.time);
        seq.OnComplete(() =>
        {
            IsDying = false;
            Destroy(orb);
        });
    }

    private static Sprite GetCircleSprite()
    {
        if (circleSprite != null) return circleSprite;

        const int size = 256;
        float half = size * 0.5f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                byte alpha = (byte)(Mathf.Clamp01(half - distance) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        circleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return circleSprite;
    }

    public KTH_BossAction NextAction
    {
        get
        {
            if (reserved != null) return reserved;
            if (patterns.Count == 0) return null;
            if (randomOrder && index < 0) index = PickRandomIndex();
            return patterns[Mathf.Max(0, index) % patterns.Count];
        }
    }

    private int PickRandomIndex()
    {
        var candidates = new List<int>();
        for (int i = 0; i < patterns.Count; i++)
        {
            if (patterns[i] == null) continue;
            if (noRepeat && i == lastIndex && patterns.Count > 1) continue;
            candidates.Add(i);
        }
        if (candidates.Count == 0) return Mathf.Max(0, lastIndex);
        return candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }

    public void Reserve(KTH_BossAction action, bool enhanced = false)
    {
        reserved = action;
        reservedEnhanced = enhanced;
    }

    private void Update()
    {
        if (!useManagedTurns && Input.GetKeyDown(KeyCode.S))
        {
            TakeTurn();
        }
    }

    public void TakeTurn() => TakeTurn(null);

    public void TakeTurn(Action onComplete)
    {
        KTH_BossAction action = NextAction;
        bool enhanced = false;
        if (reserved != null)
        {
            enhanced = reservedEnhanced;
            reserved = null;
            reservedEnhanced = false;
        }
        else if (patterns.Count > 0)
        {
            index = Mathf.Max(0, index) % patterns.Count;
            lastIndex = index;
            index = randomOrder ? -1 : (index + 1) % patterns.Count;
        }

        if (action == null)
        {
            onComplete?.Invoke();
            return;
        }

        IEnumerator leadIn = BeforePattern?.Invoke(action);
        if (leadIn == null) action.ExecuteTurn(this, enhanced, onComplete);
        else StartCoroutine(ExecuteAfterLeadIn(action, enhanced, onComplete, leadIn));
    }

    private IEnumerator ExecuteAfterLeadIn(KTH_BossAction action, bool enhanced, Action onComplete, IEnumerator leadIn)
    {
        yield return leadIn;

        if (action != null && isActiveAndEnabled && IsAlive(transform) && IsAlive(target))
            action.ExecuteTurn(this, enhanced, onComplete);
        else onComplete?.Invoke();
    }

    private static bool IsAlive(Transform unit) => unit != null && unit.gameObject.activeInHierarchy
        && (!unit.TryGetComponent(out HealthModule health) || !health.IsDead);
}
