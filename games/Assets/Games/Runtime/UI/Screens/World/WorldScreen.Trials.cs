using Games.Core.Trials;

namespace Games.UI.Screens
{
    // Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md): server gửi TrialInfo bảo mở cửa sổ sau dòng của NPC và sau mỗi trận ải; "Tự leo" đi tiếp
    // giữa hai ải khi cửa sổ đang mở.
    public sealed partial class WorldScreen
    {
        /// <summary>Tự leo chờ bấy nhiêu ms trước mỗi việc, để người chơi kịp nhìn thẻ, máu và kịp tắt.</summary>
        const long ClimbPauseMs = 1500;

        RemoteTrials _trials;
        RemoteTrialsHandler _trialsHandler;
        bool _trialsDirty;
        /// <summary>Giờ (ms) sớm nhất Tự leo làm việc kế.</summary>
        long _climbAt;

        void AttachTrials(RemoteTrials trials)
        {
            if (_trials == trials) return;
            if (_trials != null) _trials.Changed -= MarkTrials;
            _trials = trials;
            _trialsHandler = trials != null ? new RemoteTrialsHandler(trials, AutoFarm) : null;
            _hud.TrialsHandler = _trialsHandler;
            if (_trials == null) return;
            _trials.Changed += MarkTrials;
            MarkTrials();
        }

        void MarkTrials()
        {
            _trialsDirty = true;
            _climbAt = AutoNow + ClimbPauseMs;
        }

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
            if (!_trials.Climber.On || _trials.Waiting || Transition != null || _view == null || !_hud.TrialsOpen || AutoNow < _climbAt) return;
            string error = _trialsHandler.ClimbOn();
            if (error.Length > 0) Toast(error);
        }

        /// <summary>Lượt leo cho màn trận: lúc đó màn bản đồ đã ẩn và gỡ <see cref="_trials"/>.</summary>
        RemoteTrials BattleTrials => App != null ? App.Services.Trials : null;

        /// <summary>Trận ải sắp vào có để máy đánh không; có thì lấy cài đặt đánh (các chưởng đã tích) của bản đồ đang đứng.</summary>
        internal bool TrialClimbing()
        {
            if (BattleTrials?.Climber.On != true) return false;
            ApplyBattleSettings();
            return true;
        }

        /// <summary>Nút "Tự leo" trong trận: máy đánh nốt trận này và đi tiếp các ải sau.</summary>
        internal (bool on, string text) TrialClimb()
        {
            RemoteTrials trials = BattleTrials;
            if (trials == null) return (false, null);
            trials.Climb(true);
            ApplyBattleSettings();
            return (true, null);
        }

        internal void TrialClimbOff() => BattleTrials?.Climb(false);
    }
}
