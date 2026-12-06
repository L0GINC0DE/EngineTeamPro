using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

public class KTH_WaypointMoveClip : PlayableAsset, ITimelineClipAsset
{
    [SerializeField] private ExposedReference<Transform> _destination;
    [SerializeField] private float _speed = 3f;
    [SerializeField] private Ease _ease = Ease.Linear;
    [SerializeField] private bool _lockPlayer = true;
    [SerializeField] private string _movingParam = "Moving";
    [SerializeField] private string _facingParam = "Facing";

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

        if (!_hasStartPosition)
        {
            _hasStartPosition = true;
            _startPosition = target.position;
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

    private void Move(float distance, float totalDistance)
    {
        Vector3 end = destination.position;
        Vector3 position = totalDistance > 0f ? Vector3.Lerp(_startPosition, end, distance / totalDistance) : end;
        position.z = _target.position.z;
        _target.position = position;

        SetAnimation(end - _startPosition, distance < totalDistance);
    }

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
