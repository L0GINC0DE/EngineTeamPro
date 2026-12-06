using System;
using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Combat;
using _01.Scripts.TAE.Interface;
using _01.Scripts.TAE.Utils;
using UnityEngine;

namespace _01.Scripts.TAE.Players
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(PlayerInputReader), typeof(HealthModule), typeof(SkillModule))]
    public class RunPlayer : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerAnimator playerAnimator;
        [SerializeField] private SpriteRenderer hurtboxMarker;
        [SerializeField] private SpriteRenderer bottom;
        [SerializeField, Min(0f)] private float boostedMoveSpeed = 11.217361f;

        public PlayerInputReader InputCompo { get; private set; }
        public AgentMovement MoveCompo { get; private set; }
        public WeaponHolder WeaponCompo { get; private set; }
        public HealthModule HealthCompo { get; private set; }
        public SkillModule SkillCompo { get; private set; }
        public float WorldUnitsPerPixel { get; private set; }

        private AttackHitBox attackHitBox;
        private float nextParryAt;
        private float boostEndsAt;

        private void Awake()
        {
            InputCompo = GetComponent<PlayerInputReader>();
            HealthCompo = GetComponent<HealthModule>();
            SkillCompo = GetComponent<SkillModule>();
            MoveCompo = GetComponentInChildren<AgentMovement>();
            WeaponCompo = GetComponentInChildren<WeaponHolder>(true);
            attackHitBox = GetComponentInChildren<AttackHitBox>(true);
        }

        private void Start()
        {
            if (hurtboxMarker != null && hurtboxMarker.transform.parent.TryGetComponent(out CircleCollider2D hurtbox))
            {
                Transform marker = hurtboxMarker.transform;
                Vector2 size = hurtbox.bounds.size;
                Vector3 scale = hurtbox.transform.lossyScale;
                marker.localPosition = hurtbox.offset;
                marker.localScale = new Vector3(size.x / Mathf.Abs(scale.x), size.y / Mathf.Abs(scale.y), 1f);
            }

            var mainCam = Camera.main;
            if (mainCam == null || !mainCam.orthographic) return;

            WorldUnitsPerPixel = 2f * mainCam.orthographicSize / 720f;
            if (bottom != null)
            {
                Bounds bounds = bottom.bounds;
                MoveCompo.SetTopDownBounds(Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y));
                return;
            }

            MoveCompo.SetTopDownBounds(Utility.GetWorldRect(
                mainCam.transform.position, new Vector2(-602f, -203f), new Vector2(602f, 178f), WorldUnitsPerPixel));
        }

        private void OnEnable()
        {
            InputCompo.OnMoveChanged += HandleMove;
            InputCompo.OnSkillPressed += HandleSkillPressed;
            InputCompo.OnSkillReleased += HandleSkillReleased;
            InputCompo.OnParryKeyPressed += HandleParry;
            SkillCompo.OnStateChanged += HandleSkillStateChanged;
        }

        private void OnDisable()
        {
            InputCompo.OnMoveChanged -= HandleMove;
            InputCompo.OnSkillPressed -= HandleSkillPressed;
            InputCompo.OnSkillReleased -= HandleSkillReleased;
            InputCompo.OnParryKeyPressed -= HandleParry;
            SkillCompo.OnStateChanged -= HandleSkillStateChanged;
            ClearTransientState();
        }

        private void FixedUpdate()
        {
            HealthCompo.TickTemporaryHealth(Time.fixedDeltaTime);
            if (boostEndsAt > 0f && Time.fixedTime >= boostEndsAt)
                EndParryBoost();
        }

        private void HandleMove(Vector2 input)
        {
            Vector2 dir = HealthCompo.IsDead ? Vector2.zero : input;
            MoveCompo.SetMoveDir(dir);
            playerAnimator?.SetMoving(dir != Vector2.zero);
        }

        private void HandleSkillPressed() => SkillCompo.OnSkillPressed(this);
        private void HandleSkillReleased() => SkillCompo.OnSkillReleased(this);
        private void HandleSkillStateChanged(bool isUsing) => MoveCompo.SetTopDownSpeedMultiplier(isUsing ? 0.7f : 1f);

        private void HandleParry()
        {
            float now = Time.time;
            if (HealthCompo.IsDead || SkillCompo.IsUsingSkill || now < nextParryAt)
                return;

            bool success = attackHitBox.TryParry(transform.position, out Vector2 contact);
            nextParryAt = now + (success ? 0.20f : 0.35f);
            if (!success) return;

            int previousCharge = SkillCompo.ParryCharge;
            SkillCompo.AddParryCharge();
            MoveCompo.SetTopDownBoostSpeed(boostedMoveSpeed);
            boostEndsAt = now + 1.5f;
            playerAnimator?.PlayParrySwing(contact, SkillCompo.IsReady && previousCharge != SkillCompo.ParryCharge);
        }

        private void EndParryBoost()
        {
            boostEndsAt = 0f;
            MoveCompo.SetTopDownBoostSpeed(null);
        }

        private void ClearTransientState()
        {
            SkillCompo.ClearTransientState();
            EndParryBoost();
            MoveCompo.SetMoveDir(Vector2.zero);
            playerAnimator?.SetMoving(false);
            playerAnimator?.StopParrySwing();
        }

        public void ApplyDamage(int damage, Vector2 force)
        {
            if (HealthCompo.TryApplyRunningDamage(damage, transform.position + Vector3.right) && force.sqrMagnitude > 0f)
                MoveCompo.KnockbackPower(force);

            if (HealthCompo.IsDead)
                ClearTransientState();
        }

        public void BeginSustainedSkill(Action stop) => SkillCompo.BeginSustainedSkill(stop);
        public void EndSustainedSkill(Action stop) => SkillCompo.EndSustainedSkill(stop);
    }
}
