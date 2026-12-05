using UnityEngine;

public sealed class ActVoiceEffect_DLJ : MonoBehaviour
{
    private const float FrameDuration = 0.03f;
    private const float WaveTravel = 4.75f;

    [SerializeField] private SpriteRenderer waves;
    [SerializeField] private Sprite[] frames;

    private float elapsed;
    private int currentFrame = -1;

    public void Spawn(SpriteRenderer speaker, Transform target)
    {
        Bounds speakerBounds = speaker.bounds;
        Vector3 origin = speakerBounds.center;
        var targetSprite = target.GetComponentInChildren<SpriteRenderer>();
        Vector3 destination = targetSprite != null && targetSprite.sprite != null
            ? targetSprite.bounds.center : target.position;
        Vector2 direction = destination - origin;
        float distance = direction.magnitude;
        if (distance <= 0.01f) return;

        float muzzleOffset = Mathf.Min(speakerBounds.extents.x * 0.85f, distance * 0.35f);
        origin += (Vector3)(direction / distance * muzzleOffset);
        distance -= muzzleOffset;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        var effect = Instantiate(this, origin, Quaternion.Euler(0f, 0f, angle));
        effect.transform.localScale = new Vector3(distance / WaveTravel, Mathf.Min(1f, distance / 2.8f), 1f);
        effect.ShowFrame(0);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        int frame = Mathf.FloorToInt(elapsed / FrameDuration);
        if (frame >= frames.Length)
        {
            Destroy(gameObject);
            return;
        }

        if (frame != currentFrame) ShowFrame(frame);
    }

    private void ShowFrame(int index)
    {
        currentFrame = index;
        waves.sprite = frames[index];
    }
}
