namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        internal MapView View => _view;

        internal void Unfollow() => _free = true;

        string _shownTarget;

        void SyncTarget()
        {
            string text = _view?.TargetLabel ?? "";
            if (text == _shownTarget) return;
            _shownTarget = text;
            _hud.ShowTarget(text);
        }

        void OnFight(int mob)
        {
            Toast("Vào trận", Games.UI.Specs.WorldScreenSpec.FightNotice);
            _view?.EndFightAfter(Games.UI.Specs.WorldScreenSpec.FightNotice);
        }
    }
}
