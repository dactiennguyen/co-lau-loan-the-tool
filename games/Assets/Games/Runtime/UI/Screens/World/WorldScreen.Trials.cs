using Games.Core.Trials;

namespace Games.UI.Screens
{
    // Thập Nhị Ải (game-server/docs/rules/trials.md): server gửi TrialInfo bảo mở cửa sổ sau dòng của NPC và sau mỗi trận ải.
    public sealed partial class WorldScreen
    {
        RemoteTrials _trials;
        RemoteTrialsHandler _trialsHandler;
        bool _trialsDirty;

        void AttachTrials(RemoteTrials trials)
        {
            if (_trials == trials) return;
            if (_trials != null) _trials.Changed -= MarkTrials;
            _trialsHandler?.Detach();
            _trials = trials;
            _trialsHandler = trials != null ? new RemoteTrialsHandler(trials, AutoFarm, () => _view?.Map?.id ?? 0) : null;
            _hud.TrialsHandler = _trialsHandler;
            if (_trials == null) return;
            _trials.Changed += MarkTrials;
            MarkTrials();
        }

        void MarkTrials() => _trialsDirty = true;

        void ApplyTrials()
        {
            if (_trials == null) return;
            _trials.Tick();
            if (_trialsDirty)
            {
                _trialsDirty = false;
                _trialsHandler.Apply(_hud.State);
                _hud.TrialsUpdated();
            }
            // Đang có hộp VS của trận khác thì giữ lại, hết trận mới mở.
            if (Transition == null && _view != null && _trials.TakeOpen()) WorldElder.OpenFromNpc(_view.Entities, _hud.Open, "trials");
        }
    }
}
