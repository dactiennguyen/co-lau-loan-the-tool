using System;
using Games.Core.AutoFarm;

namespace Games.UI.Screens
{
    // docs/app/auto-fight-original.md#bắt-đầu--dừng
    /// <summary>Tự động trên HUD: thanh <see cref="AutoBar"/> và các nút của cửa sổ Tự động; màn bản đồ nối vào
    /// <see cref="AutoFarmController"/> qua <see cref="AutoStartHandler"/>, <see cref="AutoStopHandler"/>, <see cref="AutoOpened"/>.</summary>
    public sealed partial class WorldHud
    {
        AutoBar _autoBar;

        public AutoBar AutoBar => _autoBar;

        /// <summary>Cửa sổ Tự động vừa mở: gửi <c>[0]</c>, đổ danh sách quái của bản đồ và cài đặt đã lưu.</summary>
        public event Action AutoOpened;

        /// <summary>Bấm Bắt đầu / Tiếp tục: trả null khi đã bắt đầu (cửa sổ đóng), "" khi xong không báo, còn lại là lời báo.</summary>
        public Func<AutoSettings, string> AutoStartHandler;

        public Action AutoStopHandler;

        void BuildAutoBar()
        {
            _autoBar = AutoBar.Make(_root);
            _autoBar.Farm = _autoFarm;
            _autoBar.OpenWindow = () => _windows.Auto();
        }

        internal void AutoWindowOpened() => AutoOpened?.Invoke();

        internal string AutoStart(AutoSettings s) => AutoStartHandler != null ? AutoStartHandler(s) : NotConnected;

        internal void AutoStop()
        {
            if (AutoStopHandler != null) AutoStopHandler();
            else _autoFarm.UserStop(GameClock.UtcNowMs);
        }

        /// <summary>Chạm hay phím rơi vào thanh tự động (bộ nghe chạm bản đồ không coi là tự điều khiển).</summary>
        public bool OnAutoBar(UnityEngine.GameObject hit) => _autoBar != null && _autoBar.Contains(hit);
    }
}
