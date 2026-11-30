namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        internal MapView View => view;

        internal void Unfollow() => free = true;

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
