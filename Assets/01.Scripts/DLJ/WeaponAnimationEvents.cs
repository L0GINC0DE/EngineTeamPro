using UnityEngine;

public class WeaponAnimationEvents : MonoBehaviour
{
    [SerializeField] private PlayerAppearance appearance;

    public void OnWeaponImpact()
    {
        if (appearance != null) appearance.QueueAttackImpact();
    }
}
