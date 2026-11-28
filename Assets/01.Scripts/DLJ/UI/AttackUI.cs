public class AttackUI : ActionUI
{
    private static readonly AttackAction action = new();
    protected override IPlayerAction Action => action;
}
