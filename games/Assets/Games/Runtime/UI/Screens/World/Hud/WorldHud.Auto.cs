using System;
using Games.Core.AutoFarm;

namespace Games.UI.Screens
{
    // docs/app/auto-fight-original.md#bắt-đầu--dừng
    /// <summary>Tự động trên HUD: thanh <see cref="AutoBar"/> và các nút của cửa sổ Tự động; màn bản đồ nối vào
    /// <see cref="AutoFarmController"/> qua <see cref="WorldHud.AutoStartHandler"/>, <see cref="WorldHud.AutoStopHandler"/>,
    /// <see cref="WorldHud.AutoOpened"/> (<see cref="WorldHud"/> giữ một đối tượng và chuyển tiếp tới đây).</summary>
    sealed class WorldHudAuto
    {
        internal WorldHudAuto(WorldHud host) => Host = host;

        WorldHud Host { get; }

        AutoBar _bar;

        internal AutoBar Bar => _bar;

        /// <summary>Cửa sổ Tự động vừa mở: gửi <c>[0]</c>, đổ danh sách quái của bản đồ và cài đặt đã lưu.</summary>
        internal event Action Opened;

        /// <summary>Bấm Bắt đầu / Tiếp tục: trả null khi đã bắt đầu (cửa sổ đóng), "" khi xong không báo, còn lại là lời báo.</summary>
        internal Func<AutoSettings, string> StartHandler;

        internal Action StopHandler;

        /// <summary>Dựng thanh tự động trên gốc HUD (gọi đúng chỗ trong constructor của <see cref="WorldHud"/>: thứ tự con của gốc).</summary>
        internal void Build()
        {
            _bar = AutoBar.Make(Host._root);
            _bar.Farm = Host._autoFarm;
            _bar.OpenWindow = () => Host._windows.Auto();
        }

        internal void WindowOpened() => Opened?.Invoke();

        internal string Start(AutoSettings s) => StartHandler != null ? StartHandler(s) : WorldHud.NotConnected;

        internal void Stop()
        {
            if (StopHandler != null) StopHandler();
            else Host._autoFarm.UserStop(GameClock.UtcNowMs);
        }

        /// <summary>Chạm hay phím rơi vào thanh tự động (bộ nghe chạm bản đồ không coi là tự điều khiển).</summary>
        internal bool OnBar(UnityEngine.GameObject hit) => _bar != null && _bar.Contains(hit);
    }
}
