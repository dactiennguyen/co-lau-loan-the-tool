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
        readonly Func<int> _map;

        /// <summary>Đã nạp cảnh tháp thay cảnh của bản đồ, chờ biết có vào trận không.</summary>
        bool _towerPrepared;

        /// <param name="autoFarm">tự động ngoài bản đồ: đang chạy thì nhân vật đi chém quái, không vào ải được.</param>
        /// <param name="map">bản đồ đang đứng (0: chưa có): không vào được ải thì nạp lại cảnh trận của nó.</param>
        public RemoteTrialsHandler(RemoteTrials trials, AutoFarmController autoFarm, Func<int> map = null)
        {
            _trials = trials ?? throw new ArgumentNullException(nameof(trials));
            _autoFarm = autoFarm;
            _map = map;
            _trials.Entered += Entered;
            _trials.Changed += Changed;
        }

        /// <summary>Thôi nghe: màn bản đồ đang ẩn, lúc hiện lại dựng handler mới.</summary>
        public void Detach()
        {
            _trials.Entered -= Entered;
            _trials.Changed -= Changed;
        }

        void Entered() => _towerPrepared = false;

        void Changed()
        {
            if (_towerPrepared && !_trials.Waiting) PrepareMap();
        }

        public bool Waiting => _trials.Waiting;

        /// <summary>Đang chờ lệnh trước thì báo chờ, không báo mất kết nối (vd. đồng hồ vừa hỏi lại lúc 0:00).</summary>
        string Sent(byte[] payload)
        {
            if (_trials.Waiting) return L.T("common.text.please_wait");
            return _trials.Send(payload) ? "" : RemoteWorldSource.Lost;
        }

        /// <summary>
        /// Cảnh tháp nạp sẵn đã đẩy cảnh trận của bản đồ ra (GameContent.Prepare giữ một cảnh): bị từ chối, hết hạn chờ, không gửi
        /// được thì nạp lại, để trận quái thường kế tiếp không khựng vì phải nạp ngay lúc vào trận.
        /// </summary>
        void PrepareMap()
        {
            _towerPrepared = false;
            int map = _map?.Invoke() ?? 0;
            if (map > 0) BattleSceneArt.Prepare(map);
        }

        public void Refresh() => _trials.Send(TrialMessages.Status());

        public string Start() => Sent(TrialMessages.Start());

        public string Enter() => Fight(TrialMessages.Enter());

        public string Continue(int kim) => Fight(TrialMessages.Continue(kim));

        string Fight(byte[] payload)
        {
            if (_autoFarm != null && _autoFarm.Active && !_autoFarm.Paused) return L.T("trials.notice.stop_auto");
            if (_trials.Waiting) return L.T("common.text.please_wait");
            // Căn phòng nạp trong lúc chờ gói vào trận.
            if (_trials.Info != null)
            {
                BattleSceneArt.Prepare(BattleSceneSpec.ForTower(_trials.Info.Cleared + 1));
                _towerPrepared = true;
            }
            string error = Sent(payload);
            if (error != "") PrepareMap();
            return error;
        }

        public string Pick(int offer, int drop) => Sent(TrialMessages.Pick(offer, drop));

        public string Camp(bool risk) => Sent(TrialMessages.Camp(risk));

        public string GiveUp() => Sent(TrialMessages.GiveUp());

        public string Claim() => Sent(TrialMessages.Claim());

        public void Apply(HudState s) => s.Trials.Info = _trials.Info;
    }
}
