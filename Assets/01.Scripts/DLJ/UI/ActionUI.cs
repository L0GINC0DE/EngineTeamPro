public abstract class ActionUI : PlayableUI
{
    protected virtual bool CanUse => !IsDestroyed;
    protected abstract IPlayerAction Action { get; }

    public override void Select()
    {
        if (PlayerUIManager.Instance?.CurrentStep == SelectionStep.Action)
        {
            if (!IsOnCooldown && CanUse) PlayerUIManager.Instance.SelectAction(Action);
        }
        else
            base.Select();
    }

    public void Use()
    {
    } 
}

