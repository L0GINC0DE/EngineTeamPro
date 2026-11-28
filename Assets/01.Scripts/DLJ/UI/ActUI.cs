using UnityEngine;

public class ActUI : DisplayActionUI
{
    [SerializeField] private DialogueActionMenu actionMenu;

    protected override void Display()
    {
        if (actionMenu != null) actionMenu.Open();
    }

    public override void SetDestroyed(bool destroyed)
    {
        base.SetDestroyed(destroyed);
        if (destroyed && actionMenu != null) actionMenu.Close(restoreFocus: false);
    }
}
