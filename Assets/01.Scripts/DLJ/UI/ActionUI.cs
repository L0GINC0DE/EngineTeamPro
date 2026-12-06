public abstract class ActionUI : PlayableUI
{
    protected virtual bool CanUse => !IsDestroyed;
    protected abstract IPlayerAction Action { get; }
    protected IPlayerAction AvailableAction => !IsOnCooldown && CanUse ? Action : null;
    internal virtual IPlayerAction AvailableTurnAction => AvailableAction;

    public override void Select()
    {
        if (PlayerUIManager.Instance?.CurrentStep == SelectionStep.Action)
        {
            if (AvailableAction is { } action) PlayerUIManager.Instance.SelectAction(action);
        }
        else
            base.Select();
    }

    public void Use()
    {
    } 
}

