using UnityEngine;

[CreateAssetMenu(fileName = "ParryEffect", menuName = "KTH/ParryEffect")]
public class KTH_ParryEffectSO : ScriptableObject
{
    public float hitStopTime = 0.08f;

    public float shakeForce = 0.5f;
}
