    public abstract class DisplayActionUI : ActionUI, IPlayerAction
    {
        protected override IPlayerAction Action => this;
        internal override IPlayerAction AvailableTurnAction => null;
        protected abstract void Display();

        public bool PlayAction(Player owner, PlayableUI playerUI, PlayableUI weaponUI)
        {
            if (this != null) Display();
            return false;
        }
    }
