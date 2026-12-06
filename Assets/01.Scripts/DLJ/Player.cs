using _01.Scripts.TAE;
using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Managers;
using _01.Scripts.TAE.Players;
using UnityEngine;

[RequireComponent(typeof(BattleUnit), typeof(KTH_DefenseStats))]
public class Player : MonoBehaviour
{
    private const float ParryRingScale = 0.7f;
    private const float ParryWindowMultiplierPerUtility = 1.2f;

    public BattleUnit BattleUnit { get; private set; }
    public PlayerAttack AttackCompo { get; private set; }
    public KTH_DefenseStats DefenseStats { get; private set; }
    public PlayableUI BodyUI { get; private set; }
    public PlayableUI WeaponUI { get; private set; }
    private TurnManager turnManager;
    private HealthModule health;
    private BossHitShake hitShake;
    private float baseParryWindowScale;
    private bool IsDamagingParry => TryGetComponent(out KTH_ParryModule parry) && parry.IsResolvingDamagingParry;
    internal bool IsOwnTurn => turnManager != null && turnManager.IsPlayerTurn && turnManager.CurrentUnit == BattleUnit;
    public bool CanAct => isActiveAndEnabled && BattleUnit != null && BattleUnit.IsAlive
        && turnManager != null && turnManager.isActiveAndEnabled && !turnManager.BattleEnded
        && turnManager.CanPlayerAct && turnManager.CurrentUnit == BattleUnit;

    private void Awake()
    {
        BattleUnit = GetComponent<BattleUnit>();
        AttackCompo = GetComponentInChildren<PlayerAttack>(true);
        DefenseStats = GetComponent<KTH_DefenseStats>();
        if (DefenseStats == null) DefenseStats = gameObject.AddComponent<KTH_DefenseStats>();
        baseParryWindowScale = DefenseStats.timingWindowScale;
        turnManager = TurnManager.Instance;
        health = GetComponent<HealthModule>();
        if (!TryGetComponent(out hitShake)) hitShake = gameObject.AddComponent<BossHitShake>();
    }

    private void OnEnable() => health.OnHitEvent.AddListener(PlayDamageRing);

    private void Update()
    {
        if (turnManager != null && (CanAct || turnManager.BattleEnded)) DefenseStats.isDefending = false;
    }

    private void OnDisable()
    {
        if (health != null) health.OnHitEvent.RemoveListener(PlayDamageRing);
        if (DefenseStats != null) DefenseStats.isDefending = false;
    }

    private void PlayDamageRing()
    {
        SfxPlayer.Play(SfxType.Hit);
        SpawnHitRing(IsDamagingParry);
    }

    internal void PlayParryHitFeedback()
    {
        if (!isActiveAndEnabled || IsDamagingParry) return;

        hitShake.StrengthenHit(1f);
        SpawnHitRing(parried: true);
    }

    private void SpawnHitRing(bool parried)
    {
        if (turnManager == null) return;
        var particles = turnManager.SpawnHitParticles(transform.position);
        if (!parried || particles == null) return;

        var ring = particles.GetComponentInChildren<SpriteRenderer>();
        if (ring == null) return;
        ring.color = new Color(1f, 1f, 0f, ring.color.a);
        ring.transform.localScale *= ParryRingScale;
    }

    public void Equip(PlayableUI body, PlayableUI weapon)
    {
        BodyUI = body;
        WeaponUI = weapon;
        DefenseStats.bodyDefense = body != null ? body.Defend : 0;
        DefenseStats.weaponDefense = weapon != null ? weapon.Defend : 0;
        int utility = body != null ? body.Utility : 0;
        DefenseStats.timingWindowScale = baseParryWindowScale * Mathf.Pow(ParryWindowMultiplierPerUtility, utility);
    }
}
