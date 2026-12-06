public class DefendUI : ActionUI
{
    private static readonly DefendAction action = new();
    protected override IPlayerAction Action => action;
}
