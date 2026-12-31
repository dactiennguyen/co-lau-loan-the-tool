using System;
using Games.Core.AutoFarm;
using Games.Core.Text;
using Games.Core.Trials;
using Games.UI.Screens;
using Games.UI.Specs;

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

        public void Refresh() => _trials.Send(TrialMessages.Status());

        public string Start() => Sent(TrialMessages.Start());

        public string Enter() => Fight(TrialMessages.Enter());

        public string Continue(int kim) => Fight(TrialMessages.Continue(kim));

        string Fight(byte[] payload)
        {
            if (_autoFarm != null && _autoFarm.Active && !_autoFarm.Paused) return L.T("trials.notice.stop_auto");
            // Căn phòng nạp trong lúc chờ gói vào trận.
            if (_trials.Info != null) BattleSceneArt.Prepare(BattleSceneSpec.ForTower(_trials.Info.Cleared + 1));
            return Sent(payload);
        }

        public string Pick(int offer, int drop) => Sent(TrialMessages.Pick(offer, drop));

        public string Camp(bool risk) => Sent(TrialMessages.Camp(risk));

        public string GiveUp() => Sent(TrialMessages.GiveUp());

        public string Claim() => Sent(TrialMessages.Claim());

        public void Apply(HudState s) => s.Trials.Info = _trials.Info;
    }
}
