namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        public bool PoseAttack(int ticks) => view != null && view.PoseAttack(ticks);

        public Games.Core.World.MoveState PoseJump(int ticks)
        {
            if (view == null) return Games.Core.World.MoveState.Stand;
            free = true;
            return view.PoseJump(ticks);
        }

        public int MockSwitchTarget() => view != null ? view.SwitchTarget() : -1;

        string shownTarget;

        void SyncTarget()
        {
            string text = view?.TargetLabel ?? "";
            if (text == shownTarget) return;
            shownTarget = text;
            hud.ShowTarget(text);
        }

        void OnFight(int mob)
        {
            Toast("Vào trận", Games.UI.Specs.WorldScreenSpec.FightNotice);
            view?.EndFightAfter(Games.UI.Specs.WorldScreenSpec.FightNotice);
        }
    }
}
