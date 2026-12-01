using System;
using System.Collections;
using UnityEngine;

public class AttackAction : IPlayerAction
{
    public bool PlayAction(Player owner, PlayableUI playerUI, PlayableUI weaponUI)
    {
        if (owner == null || !owner.CanAct || owner.AttackCompo == null) return false;
        UIType? type = weaponUI != null && weaponUI.UISo != null ? weaponUI.UISo.uiType : null;
        return owner.AttackCompo.TryAttack((target, applyHit) =>
            PlayAnimation(owner.GetComponentInChildren<PlayerAppearance>(), type, target.transform, applyHit));
    }

    public static IEnumerator PlayAnimation(PlayerAppearance appearance, UIType? type, Transform target, Func<bool> applyHit)
    {
        if (appearance == null || !appearance.isActiveAndEnabled) return null;
        bool capeStarted = appearance.PlayCape();
        var weapon = appearance.Weapon;
        if (weapon != null)
            weapon.PlayAttack(type, target, applyHit, capeStarted);
        else if (capeStarted && type.HasValue)
            return FinishUnarmed(appearance, applyHit);
        else
            applyHit?.Invoke();

        return new WaitUntil(() => (appearance == null || !appearance.IsCapePlaying) &&
            (weapon == null || !weapon.IsPlaying) && Time.timeScale > 0f);
    }

    private static IEnumerator FinishUnarmed(PlayerAppearance appearance, Func<bool> applyHit)
    {
        yield return new WaitForSeconds(PlayerWeaponAnimation.AttackDelay);
        if (appearance != null && appearance.IsCapePlaying) applyHit?.Invoke();
        while ((appearance != null && appearance.IsCapePlaying) || Time.timeScale == 0f) yield return null;
    }
}
