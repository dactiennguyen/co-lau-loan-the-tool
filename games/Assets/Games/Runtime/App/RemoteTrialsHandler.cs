using System;
using Games.Core.AutoFarm;
using Games.Core.Text;
using Games.Core.Trials;
using Games.UI.Screens;

namespace Games
{
    /// <summary>Cửa sổ Thập Nhị Ải ở chế độ Online: lệnh gửi qua <see cref="RemoteTrials"/>, gói TrialInfo đổ vào <see cref="HudState.Trials"/>.</summary>
    public sealed class RemoteTrialsHandler : ITrialsHandler
    {
        readonly RemoteTrials _trials;
        readonly AutoFarmController _autoFarm;

        /// <param name="autoFarm">tự động ngoài bản đồ: đang chạy thì nhân vật đi chém quái, không vào ải được.</param>
        public RemoteTrialsHandler(RemoteTrials trials, AutoFarmController autoFarm)
        {
            _trials = trials ?? throw new ArgumentNullException(nameof(trials));
            _autoFarm = autoFarm;
        }

        public bool Waiting => _trials.Waiting;

        string Sent(byte[] payload) => _trials.Send(payload) ? "" : RemoteWorldSource.Lost;

        public string Start() => Sent(TrialMessages.Start());

        public string Enter() => _autoFarm != null && _autoFarm.Active && !_autoFarm.Paused ? L.T("trials.notice.stop_auto") : Sent(TrialMessages.Enter());

        public string Pick(int offer, int drop) => Sent(TrialMessages.Pick(offer, drop));

        public string Camp(bool risk) => Sent(TrialMessages.Camp(risk));

        public string GiveUp() => Sent(TrialMessages.GiveUp());

        public void Climb(bool on) => _trials.Climb(on);

        /// <summary>"Tự leo": gửi việc kế. Trả câu lỗi (và tắt Tự leo) khi không vào ải được.</summary>
        public string ClimbOn()
        {
            byte[] next = _trials.Info != null ? TrialClimber.Next(_trials.Info) : null;
            if (next == null) return "";
            string error = _trials.Info.State == TrialState.Ready ? Enter() : Sent(next);
            if (error.Length > 0) _trials.Climb(false);
            return error;
        }

        public void Apply(HudState s)
        {
            s.Trials.Info = _trials.Info;
            s.Trials.Climbing = _trials.Climber.On;
        }
    }
}
