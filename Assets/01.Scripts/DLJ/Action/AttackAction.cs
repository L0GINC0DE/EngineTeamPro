public class AttackAction : IPlayerAction
{
    public bool PlayAction(Player owner, PlayableUI playerUI, PlayableUI weaponUI)
    {
        if (owner == null || !owner.CanAct || owner.AttackCompo == null) return false;
        UIType? weaponType = weaponUI != null && weaponUI.UISo != null ? weaponUI.UISo.uiType : null;
        return owner.AttackCompo.TryAttack((target, applyHit) =>
        {
            PlayerAppearance appearance = owner != null ? owner.GetComponentInChildren<PlayerAppearance>() : null;
            return appearance != null ? appearance.PlayAttack(weaponType, target.transform, applyHit) : null;
        });
    }
}
