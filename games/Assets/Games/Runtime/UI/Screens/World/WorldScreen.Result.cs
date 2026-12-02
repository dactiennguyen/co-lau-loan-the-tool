using Games.Core.Battle;
using S = Games.Core.Specs.BattleResultSpec;

namespace Games.UI.Screens
{
    // docs/app/battle-ui.md#đóng-hộp-commhsqlfd-113
    public sealed partial class WorldScreen
    {
        ResultDialogView _result;

        internal ResultDialogView Result => _result;
        internal WorldHud Hud => _hud;

        public ResultDialogView ShowResult(BattleReward reward) => AttachResult(ResultDialogView.Open(Root, reward));

        internal ResultDialogView AttachResult(ResultDialogView view)
        {
            _result = view;
            view.Root.SetSiblingIndex(_hud.Root.GetSiblingIndex());
            view.Closed += () => ResultGone(view);
            _hud.SetAction(S.Close.Label, CloseResult);
            return view;
        }

        internal void CloseResult()
        {
            ResultDialogView view = _result;
            _result = null;
            _hud.ClearAction();
            view?.Close();
            _view?.Body?.ReleaseKeys();
        }

        void ResultGone(ResultDialogView view)
        {
            if (_result != view) return;
            _result = null;
            _hud.ClearAction();
        }
    }
}
