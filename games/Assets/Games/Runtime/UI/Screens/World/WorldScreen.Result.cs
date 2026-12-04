using Games.Core.Battle.Rules;

namespace Games.UI.Screens
{
    // docs/app/battle-ui.md#đóng-hộp-commhsqlfd-113
    /// <summary>Hộp kết quả trận trên màn bản đồ và nút "Đóng" của nó trên HUD.</summary>
    sealed class WorldResult
    {
        ResultDialogView _result;

        public WorldResult(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        /// <summary>Hộp kết quả đang mở; null khi không có.</summary>
        internal ResultDialogView Dialog => _result;

        internal ResultDialogView Attach(ResultDialogView view)
        {
            _result = view;
            view.Root.SetSiblingIndex(Host._hud.Root.GetSiblingIndex());
            view.Closed += () => Gone(view);
            Host._hud.SetAction(BattleResultSpec.Close.Label, Close);
            return view;
        }

        internal void Close()
        {
            ResultDialogView view = _result;
            _result = null;
            Host._hud.ClearAction();
            view?.Close();
            Host._view?.Body?.ReleaseKeys();
        }

        void Gone(ResultDialogView view)
        {
            if (_result != view) return;
            _result = null;
            Host._hud.ClearAction();
        }
    }
}
