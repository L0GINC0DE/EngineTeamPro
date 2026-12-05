using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

// 클립 하나 = 목표 하나. 클립을 이어 붙이면 순서대로 이동
public class KTH_WaypointMoveClip : PlayableAsset, ITimelineClipAsset
{
    [SerializeField] private ExposedReference<Transform> _destination;
    [Tooltip("초당 이동 거리. 0이면 클립 길이에 맞춰 이동")]
    [SerializeField] private float _speed = 3f;
    [Tooltip("속도가 0일 때만 적용")]
    [SerializeField] private Ease _ease = Ease.Linear;
    [Tooltip("클립 동안 플레이어 조작/물리/다른 스크립트를 끔")]
    [SerializeField] private bool _lockPlayer = true;
    [SerializeField] private string _movingParam = "Moving";
    [SerializeField] private string _facingParam = "Facing";

    [Header("Too High Start")]
    [Tooltip("시작할 때 플레이어 y가 High Y보다 위면 화면 까맣게 → y를 Start Y로 → 다시 밝게 한 뒤 출발")]
    [SerializeField] private bool _fixHighStart = false;
    [SerializeField] private float _highY = 1f;
    [SerializeField] private float _startY = 0f;
    [SerializeField] private ExposedReference<Image> _fadeImage;
    [SerializeField] private float _fadeDuration = 0.5f;

    public ClipCaps clipCaps => ClipCaps.None;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        ScriptPlayable<KTH_WaypointMoveBehaviour> playable = ScriptPlayable<KTH_WaypointMoveBehaviour>.Create(graph);
        KTH_WaypointMoveBehaviour behaviour = playable.GetBehaviour();
        behaviour.destination = _destination.Resolve(graph.GetResolver());
        behaviour.speed = _speed;
        behaviour.ease = _ease;
        behaviour.lockPlayer = _lockPlayer;
        behaviour.movingHash = Animator.StringToHash(_movingParam);
        behaviour.facingHash = Animator.StringToHash(_facingParam);
        behaviour.fixHighStart = _fixHighStart;
        behaviour.highY = _highY;
        behaviour.startY = _startY;
        behaviour.fadeImage = _fadeImage.Resolve(graph.GetResolver());
        behaviour.fadeDuration = _fadeDuration;
        return playable;
    }
}

public class KTH_WaypointMoveBehaviour : PlayableBehaviour
{
    // RPGKnightAnimation_DLJ의 Facing 순서와 같음
    private const int FacingDown = 0;
    private const int FacingLeft = 1;
    private const int FacingRight = 2;
    private const int FacingUp = 3;

    public Transform destination;
    public float speed;
    public Ease ease;
    public bool lockPlayer;
    public int movingHash;
    public int facingHash;
    public bool fixHighStart;
    public float highY;
    public float startY;
    public Image fadeImage;
    public float fadeDuration;

    private Transform _target;
    private Animator _animator;
    private Rigidbody2D _rb;
    private bool _wasSimulated;
    private List<MonoBehaviour> _disabledScripts = new List<MonoBehaviour>();
    private bool _hasStartPosition;
    private Vector3 _startPosition;
    private bool _isFading;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        Transform target = playerData as Transform;
        if (target == null || destination == null)
        {
            return;
        }

        // 클립 시작할 때 있던 위치에서 출발 (한 번만 저장해서 앞뒤로 돌려봐도 안 밀림)
        if (!_hasStartPosition)
        {
            _hasStartPosition = true;
            _startPosition = target.position;
            // 너무 위에서 시작하면 경로가 이상해져서 화면 가리고 y 맞춘 뒤 출발
            if (fixHighStart && _startPosition.y > highY)
            {
                if (Application.isPlaying && fadeImage != null)
                {
                    FadeAndResetY(playable, target);
                }
                else
                {
                    _startPosition.y = startY;
                }
            }
        }

        if (_target != target)
        {
            _target = target;
            if (Application.isPlaying)
            {
                target.TryGetComponent(out _animator);
                if (lockPlayer)
                {
                    LockPlayer();
                }
            }
        }

        // 페이드 중엔 제자리
        if (_isFading)
        {
            return;
        }

        float time = (float)playable.GetTime();
        float totalDistance = Vector2.Distance(_startPosition, destination.position);
        float distance;
        if (speed > 0f)
        {
            distance = Mathf.Min(time * speed, totalDistance);
        }
        else
        {
            float t = Mathf.Clamp01(time / (float)playable.GetDuration());
            distance = DOVirtual.EasedValue(0f, 1f, t, ease) * totalDistance;
        }

        Move(distance, totalDistance);
    }

    public override void OnBehaviourPause(Playable playable, FrameData info)
    {
        if (_target == null)
        {
            return;
        }

        // 클립 길이에 맞춰 갈 때, 마지막 프레임이 끝점까지 못 가는 경우 보정 (속도 모드는 클립이 짧으면 거기서 멈춤)
        if (speed <= 0f && destination != null && info.evaluationType == FrameData.EvaluationType.Playback && playable.GetTime() + info.deltaTime >= playable.GetDuration())
        {
            float totalDistance = Vector2.Distance(_startPosition, destination.position);
            Move(totalDistance, totalDistance);
        }

        if (_animator != null)
        {
            _animator.SetBool(movingHash, false);
            _animator = null;
        }

        UnlockPlayer();
        _target = null;
    }

    // 타임라인 멈춤 → 화면 까맣게 → y 맞춤 → 다시 밝게 → 타임라인 다시 재생
    private void FadeAndResetY(Playable playable, Transform target)
    {
        _isFading = true;
        PlayableGraph graph = playable.GetGraph();
        graph.GetRootPlayable(0).SetSpeed(0);

        fadeImage.DOKill();
        fadeImage.gameObject.SetActive(true);

        Sequence seq = DOTween.Sequence().SetTarget(fadeImage).SetUpdate(true);
        seq.Append(fadeImage.DOFade(1f, fadeDuration));
        seq.AppendCallback(() =>
        {
            _startPosition.y = startY;
            Vector3 position = target.position;
            position.y = startY;
            target.position = position;
        });
        seq.Append(fadeImage.DOFade(0f, fadeDuration));
        seq.OnComplete(() =>
        {
            fadeImage.gameObject.SetActive(false);
            _isFading = false;
            if (graph.IsValid())
            {
                graph.GetRootPlayable(0).SetSpeed(1);
            }
        });
    }

    private void LockPlayer()
    {
        if (_target.TryGetComponent(out _rb))
        {
            _wasSimulated = _rb.simulated;
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
        }

        // 입력/이동/애니메이션 스크립트가 위치나 Moving/Facing을 덮어쓰지 않게 끔
        foreach (MonoBehaviour script in _target.GetComponents<MonoBehaviour>())
        {
            if (script.enabled)
            {
                script.enabled = false;
                _disabledScripts.Add(script);
            }
        }
    }

    private void UnlockPlayer()
    {
        if (_rb != null)
        {
            _rb.simulated = _wasSimulated;
            _rb = null;
        }

        foreach (MonoBehaviour script in _disabledScripts)
        {
            if (script != null)
            {
                script.enabled = true;
            }
        }
        _disabledScripts.Clear();
    }

    // 출발 위치에서 목표 쪽으로 distance만큼 이동
    private void Move(float distance, float totalDistance)
    {
        Vector3 end = destination.position;
        Vector3 position = totalDistance > 0f ? Vector3.Lerp(_startPosition, end, distance / totalDistance) : end;
        position.z = _target.position.z;
        _target.position = position;

        SetAnimation(end - _startPosition, distance < totalDistance);
    }

    // 목표 쪽을 바라보고 걷기
    private void SetAnimation(Vector2 dir, bool moving)
    {
        if (_animator == null)
        {
            return;
        }

        _animator.SetBool(movingHash, moving);
        if (dir.sqrMagnitude <= 0f)
        {
            return;
        }

        int facing;
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
        {
            facing = dir.x > 0f ? FacingRight : FacingLeft;
        }
        else
        {
            facing = dir.y > 0f ? FacingUp : FacingDown;
        }
        _animator.SetInteger(facingHash, facing);
    }
}
