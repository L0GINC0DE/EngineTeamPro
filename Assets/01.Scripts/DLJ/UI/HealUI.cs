public class HealUI : ActionUI
{
    private static readonly HealAction action = new();
    protected override IPlayerAction Action => action;
}
