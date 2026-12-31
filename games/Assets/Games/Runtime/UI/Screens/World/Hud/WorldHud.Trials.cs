namespace Games.UI.Screens
{
    /// <summary>Lệnh của cửa sổ Thập Nhị Ải; mỗi lệnh trả câu lỗi, hay "" khi đã gửi (kết quả về sau bằng <see cref="HudState.Trials"/>).</summary>
    public interface ITrialsHandler
    {
        /// <summary>Đã gửi lệnh, server chưa trả lời: cửa sổ giữ hộp chờ.</summary>
        bool Waiting { get; }
        /// <summary>Hỏi lại lượt leo (vừa sang ngày mới).</summary>
        void Refresh();
        string Start();
        string Enter();
        /// <param name="offer">thẻ thứ mấy; −1: không lấy.</param>
        /// <param name="drop">bỏ thẻ thứ mấy trên tay; −1: không bỏ.</param>
        string Pick(int offer, int drop);
        string Camp(bool risk);
        /// <summary>Dừng leo và nhận luôn quà.</summary>
        string GiveUp();
        /// <summary>Trả Kim đánh tiếp ải vừa thua.</summary>
        /// <param name="kim">giá người chơi vừa đồng ý.</param>
        string Continue(int kim);
        /// <summary>Nhận hết quà của lượt đã xong.</summary>
        string Claim();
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
