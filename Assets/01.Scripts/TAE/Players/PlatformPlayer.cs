using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Combat;
using _01.Scripts.TAE.Data;
using _01.Scripts.TAE.Interface;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _01.Scripts.TAE.Players
{
    [RequireComponent(typeof(Parry))]
    public class PlatformPlayer : MonoBehaviour, IDamageable
    {
        public PlayerInputReader InputCompo { get; private set; }
        public AgentMovement MoveCompo { get; private set; }
        public HealthModule HealthCompo { get; private set; }
        public WeaponHolder WeaponCompo { get; private set; }
        public PlayerAnimator AnimCompo { get; private set; }

        private Parry parry;

        [SerializeField] private SpriteRenderer spriteRenderer;
        
        [field: SerializeField] public UIDataListSO BodyDataList { get; private set; }
        public UIDataSO CurrentBodyData { get; private set; }

        private void Awake()
        {
            InputCompo = GetComponent<PlayerInputReader>();
            MoveCompo = GetComponentInChildren<AgentMovement>();
            HealthCompo = GetComponent<HealthModule>();
            if (!TryGetComponent(out parry)) parry = gameObject.AddComponent<Parry>();
            WeaponCompo = GetComponentInChildren<WeaponHolder>();
            AnimCompo = GetComponentInChildren<PlayerAnimator>();

        }

        private void Start()
        {
            ApplyStats(BodyDataList.uiDataList[0]);
        }

        private void OnEnable()
        {
            InputCompo.OnSkillPressed += HandleJumpKeyPressed;
            InputCompo.OnAttackKeyPressed += Attack;
            InputCompo.OnPrevKeyPressed += SelectPrevious;
            InputCompo.OnNextKeyPressed += SelectNext;
            BindMoveAndAnimator(true);
        }

        private void OnDisable()
        {
            InputCompo.OnSkillPressed -= HandleJumpKeyPressed;
            InputCompo.OnAttackKeyPressed -= Attack;
            InputCompo.OnPrevKeyPressed -= SelectPrevious;
            InputCompo.OnNextKeyPressed -= SelectNext;
            BindMoveAndAnimator(false);
        }

        private void Update()
        {
            if (!MoveCompo.CanManualMove)
            {
                MoveCompo.SetMoveDir(Vector2.zero);
                return;
            }

            Vector2 moveInput = InputCompo.MoveInput;
            MoveCompo.SetMoveDir(moveInput);
            FlipController(moveInput.x);

            if (Keyboard.current?.tKey.wasPressedThisFrame == true)
                ApplyDamage(1, Vector2.zero, ParryProfile.Default, null, transform.position + Vector3.right,
                    applyKnockback: false);

        }

        public void ApplyDamage(int dmg, Vector2 kbPower)
        {
            ApplyDamage(dmg, kbPower, ParryProfile.Default, null, transform.position + Vector3.right);
        }

        public void ApplyDamage(int dmg, Vector2 kbPower, ParryProfile profile, HealthModule attacker, Vector3 hitFrom,
            bool applyKnockback = true)
        {
            if (HealthCompo.IsDead) return;

            parry.JudgeContact(profile, false, succeeded =>
            {
                var outcome = profile.Resolve(dmg, succeeded);
                float takenCoefficient = TryGetComponent(out KTH_DefenseStats stats) ? stats.TakenCoefficient : 1f;
                int damage = Mathf.RoundToInt(dmg * outcome.damageMultiplier * takenCoefficient);

                if (damage > 0) HealthCompo.TakeDamage(damage, hitFrom);
                if (applyKnockback && !outcome.blocked)
                    MoveCompo.KnockbackPower(kbPower);
                if (outcome.counterDamage > 0 && attacker != null && attacker != HealthCompo && attacker.isActiveAndEnabled)
                    attacker.TakeDamage(outcome.counterDamage, transform.position);
                if (outcome.succeeded) parry.PlaySuccess();
            });
        }

        public void ApplyStats(UIDataSO data)
        {
            if (CurrentBodyData != data)
            {
                CurrentBodyData = data;
                if (AnimCompo.TryGetComponent(out UnityEngine.U2D.Animation.SpriteLibrary library))
                    library.spriteLibraryAsset = data.spriteLibrary;
                MoveCompo.SetSpeed(CurrentBodyData.moveSpeed);
                HealthCompo.SetMaxHealth(CurrentBodyData.health);
            }
        }
        
        public bool IsFlipX { get; private set; }

        private void FlipController(float value)
        {
            if (value != 0)
            {
                IsFlipX = value > 0f;
                transform.root.eulerAngles = IsFlipX ? Vector3.zero : new Vector3(0, 180, 0);
                spriteRenderer.sortingOrder = IsFlipX ? 0 : 1;
            }
        }

        #region Animations

        private readonly int IsMoveHash = Animator.StringToHash("IsMove");
        private readonly int IsGround = Animator.StringToHash("IsGround");
        
        private void BindMoveAndAnimator(bool isBinding)
        {
            if (MoveCompo == null || AnimCompo == null) return;
            if (isBinding)
            {
                MoveCompo.IsGrounded.OnValueChanged += HandleGroundChange;
                MoveCompo.IsMove.OnValueChanged += HandleIsMoveChange;
            }
            else
            {
                MoveCompo.IsGrounded.OnValueChanged -= HandleGroundChange;
                MoveCompo.IsMove.OnValueChanged -= HandleIsMoveChange;
            }
        }
        
        private void HandleIsMoveChange(bool prev, bool next)
        {
            AnimCompo.SetBoolean(IsMoveHash, next);
        }

        private void HandleGroundChange(bool prev, bool next)
        {
            
        }

        #endregion
        
        private void HandleJumpKeyPressed()
        {
            if (Time.timeScale > 0.1f)
                MoveCompo.Jump();
        }
        private void SelectPrevious() => WeaponCompo.SelectNextUnlocked(-1);
        private void SelectNext() => WeaponCompo.SelectNextUnlocked(1);

        private void Attack() => WeaponCompo.CurrentWeapon.Value?.Attack();
        
    }
}
