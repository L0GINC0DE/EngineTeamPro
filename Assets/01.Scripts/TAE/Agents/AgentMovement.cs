using System.Collections;
using _01.Scripts.TAE.CoreLib;
using UnityEngine;

namespace _01.Scripts.TAE.Agents
{
    public class AgentMovement : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 3f;
        private Vector2 moveDir;
        private float platformPush;

        private Rigidbody2D rb;
        private Rect? topDownBounds;
        private float? topDownBoostSpeed;
        private float topDownSpeedMultiplier = 1f;
        
        public bool CanManualMove { get; private set; } = true;
        public float MoveSpeed => moveSpeed;
        public Rect? TopDownBounds => topDownBounds;
        
        public NotifyValue<bool> IsGrounded = new();
        public NotifyValue<bool> IsMove = new();

        private void Awake()
        {
            rb = GetComponentInParent<Rigidbody2D>();
        }

        private void OnDisable()
        {
            if (_kbCoroutine != null)
            {
                StopCoroutine(_kbCoroutine);
                _kbCoroutine = null;
            }

            CanManualMove = true;
        }

        public void SetMoveDir(Vector2 moveDir)
        {
            this.moveDir = moveDir;
            IsMove.Value = moveDir != Vector2.zero;
        }

        public void SetSpeed(float speed)
        {
            moveSpeed = speed;
        }

        public void SetTopDownBounds(Rect bounds)
        {
            topDownBounds = bounds;
        }

        public void SetTopDownSpeedMultiplier(float multiplier) => topDownSpeedMultiplier = multiplier;
        public void SetTopDownBoostSpeed(float? speed) => topDownBoostSpeed = speed;

        private void FixedUpdate()
        {
            if (!topDownBounds.HasValue && checker != null)
            {
                if (CanManualMove)
                    rb.linearVelocityX = moveDir.x * moveSpeed + platformPush;

                IsGrounded.Value = CheckGround();
                CalculateAirTime();
                ApplyExtraGravity();
                return;
            }

            if (CanManualMove || topDownBounds.HasValue)
            {
                Vector2 velocity = CanManualMove
                    ? Vector2.ClampMagnitude(moveDir, 1f) * ((topDownBoostSpeed ?? moveSpeed) * topDownSpeedMultiplier)
                    : rb.linearVelocity;
                if (topDownBounds.HasValue)
                {
                    Vector2 next = ClampTopDownPosition(rb.position + velocity * Time.fixedDeltaTime);
                    velocity = (next - rb.position) / Time.fixedDeltaTime;
                }
                rb.linearVelocity = velocity;
            }
        }


        private void OnDrawGizmos()
        {
            if (checker == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(checker.position, checkerSize);
        }

        #region Knockback

        private Coroutine _kbCoroutine;
        
        public void KnockbackPower(Vector2 force, float knockbackDuration = 0.2f)
        {
            CanManualMove = false;
            _timeInAir = 0f;
            rb.AddForce(force * rb.mass, ForceMode2D.Impulse);
            
            if(_kbCoroutine != null) StopCoroutine(_kbCoroutine);
            _kbCoroutine = StartCoroutine(KnockbackCoroutine(knockbackDuration));
        }

        private IEnumerator KnockbackCoroutine(float duration)
        {
            yield return new WaitForSeconds(duration);
            rb.linearVelocity = Vector2.zero;
            CanManualMove = true;
        }

        #endregion

        #region Teleport

        public Vector2 TeleportTopDown(Vector2 offset)
        {
            rb.position = ClampTopDownPosition(rb.position + offset);
            Physics2D.SyncTransforms();
            return rb.position;
        }

        private Vector2 ClampTopDownPosition(Vector2 position)
        {
            if (topDownBounds is { } bounds)
            {
                position.x = Mathf.Clamp(position.x, bounds.xMin, bounds.xMax);
                position.y = Mathf.Clamp(position.y, bounds.yMin, bounds.yMax);
            }

            return position;
        }

        #endregion

        #region Platformer
        [SerializeField] private float jumpForce = 5f;
        
        [Header("Ground Settings")]
        [SerializeField] private Transform checker;
        [SerializeField] private Vector2 checkerSize;
        [SerializeField] private LayerMask whatIsGround;

        [Header("ExtraGravity Settings")]
        [SerializeField] private float extraGravity;
        [SerializeField] private float gravityDelay;

        [Header("Jump Buffer Settings")]
        [SerializeField] private float jumpBufferTime;
        
        private float _timeInAir;
        private float _coyoteTimer;
        
        public void SetPlatformPush(float speed) => platformPush = speed;

        public void Jump()
        {
            if (_coyoteTimer <= 0f)
                return;

            rb.linearVelocityY = 0f;
            rb.AddForceY(jumpForce, ForceMode2D.Impulse);
            _coyoteTimer = 0f;
        }

        private bool CheckGround()
        {
            if (checker != null)
            {
                return Physics2D.OverlapBox(checker.position, checkerSize, 0f, whatIsGround) != null;
            }

            return false;
        }

        private void CalculateAirTime()
        {
            if (!CheckGround())
            {
                _timeInAir += Time.fixedDeltaTime;
                _coyoteTimer -= Time.fixedDeltaTime;
            }
            else
            {
                _timeInAir = 0f;
                _coyoteTimer = jumpBufferTime;
            }
        }

        private void ApplyExtraGravity()
        {
            if (_timeInAir > gravityDelay)
                rb.AddForceY(-extraGravity);
        }

        #endregion
        
        public void ResetForStage(Vector2 position)
        {
            if (_kbCoroutine != null)
            {
                StopCoroutine(_kbCoroutine);
                _kbCoroutine = null;
            }

            _timeInAir = 0f;
            _coyoteTimer = 0f;
            platformPush = 0f;
            SetMoveDir(Vector2.zero);
            rb.position = position;
            StopInput(false);
        }

        public void StopInput(bool isStop)
        {
            rb.linearVelocity = Vector2.zero;
            CanManualMove = !isStop;
        }
    }
}
