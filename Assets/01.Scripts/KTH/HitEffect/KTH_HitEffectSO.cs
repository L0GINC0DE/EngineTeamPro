using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(fileName = "HitEffect", menuName = "KTH/HitEffect")]
public class KTH_HitEffectSO : ScriptableObject
{
    public float hitStopTime = 0.08f;

    public float shakeForce = 1f;

    public float knockbackDistance = 1.5f;
    public float pushTime = 0.12f;
    public Ease pushEase = Ease.OutExpo;

    public bool returnToOrigin = true;
    public float holdTime = 0.3f;
    public float returnTime = 0.15f;
    public Ease returnEase = Ease.InOutQuad;
}
