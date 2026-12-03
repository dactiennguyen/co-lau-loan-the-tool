namespace Games.UI.Screens
{
    /// <summary>
    /// Phúc lợi qua server (chế độ Online, bước 6 của docs/remake/client-server-plan.md; game-server/docs/rules/welfare.md). Mỗi hàm
    /// gửi trả câu lỗi để báo người chơi, "" khi đã gửi; bảng về bằng WelfareInfo, kết quả bằng WelfareResult và Notice.
    /// </summary>
    public interface IWelfareHandler
    {
        /// <summary>Cửa sổ Phúc lợi mở hay hiện tab Online / Điểm danh: xin bảng (game gốc xin tiến độ của tab, <c>sqab.b()</c>).</summary>
        void Opened();

        string CheckIn();

        /// <summary>Nhận mốc <paramref name="id"/> của phần <paramref name="part"/> (1–3), 0 = mọi mốc nhận được.</summary>
        string Claim(int part, uint id);
    }

    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: Điểm danh tháng, Quà thăng cấp, Quà online của server. null: Offline, nút báo chưa nối máy chủ như
        /// trước.</summary>
        public IWelfareHandler WelfareHandler;

        internal void WelfareOpened() => WelfareHandler?.Opened();

        /// <summary>Bảng hay chấm đỏ Phúc lợi trong <see cref="State"/> vừa đổi: vẽ lại chấm trên HUD và cửa sổ Phúc lợi đang mở.</summary>
        public void WelfareUpdated()
        {
            _cluster.Show(MapName, State);
            _windows.WelfareChanged();
        }
    }
}
