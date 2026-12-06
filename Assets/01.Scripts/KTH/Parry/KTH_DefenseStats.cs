using UnityEngine;

public class KTH_DefenseStats : MonoBehaviour
{
    [Tooltip("패링으로 피해 경감에 성공했을 때 줄어드는 비율")]
    [Range(0, 1)] public float maxReduction = 0.5f;

    [Header("방어력")]
    public float bodyDefense;
    public float weaponDefense;
    public float defenseConversion = 1f;

    [Header("받는 피해")]
    public bool isDefending;
    public float defendModifier = -0.5f;
    public float takenModifier;

    [Header("몸 UI 유틸")]
    [Tooltip("패링 허용 시간에 곱해지는 배율")]
    [Min(0)] public float timingWindowScale = 1f;
    [Min(0)] public int minDamage;

    public float TakenCoefficient => Mathf.Max(0, 1 + takenModifier + (isDefending ? defendModifier : 0));
}
