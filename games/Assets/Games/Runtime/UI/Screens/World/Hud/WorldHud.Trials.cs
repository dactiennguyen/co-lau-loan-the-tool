namespace Games.UI.Screens
{
    /// <summary>Lệnh của cửa sổ Thập Nhị Ải; mỗi lệnh trả câu lỗi, hay "" khi đã gửi (kết quả về sau bằng <see cref="HudState.Trials"/>).</summary>
    public interface ITrialsHandler
    {
        /// <summary>Đã gửi lệnh, server chưa trả lời: cửa sổ giữ hộp chờ.</summary>
        bool Waiting { get; }
        string Start();
        string Enter();
        /// <param name="offer">thẻ thứ mấy; −1: không lấy.</param>
        /// <param name="drop">bỏ thẻ thứ mấy trên tay; −1: không bỏ.</param>
        string Pick(int offer, int drop);
        string Camp(bool risk);
        string GiveUp();
        /// <summary>Bật hay tắt "Tự leo".</summary>
        void Climb(bool on);
    }

    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: gửi lệnh Thập Nhị Ải; null: Offline.</summary>
        public ITrialsHandler TrialsHandler;

        public bool TrialsOpen => _windows.TrialsOpen;

        /// <summary>Lượt leo vừa đổi (gói TrialInfo): cập nhật cửa sổ đang mở.</summary>
        public void TrialsUpdated() => _windows.RefreshTrials();
    }
}
