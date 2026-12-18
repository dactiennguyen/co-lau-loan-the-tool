using Games.Core.Snow;

namespace Games.UI.Screens
{
    /// <summary>Lệnh của cửa sổ Sự kiện Noel; mỗi lệnh trả câu lỗi, hay "" khi đã gửi (kết quả về sau bằng <see cref="HudState.Snow"/>, lời từ
    /// chối là Notice của server).</summary>
    public interface ISnowHandler
    {
        /// <summary>Đã gửi lệnh, server chưa trả lời: cửa sổ giữ hộp chờ.</summary>
        bool Waiting { get; }
        string Craft(uint item, int quantity);
        string Free();
        string Buy(int quantity);
        string Build(int quantity);
        string Claim(SnowTrack track, uint id);
        /// <summary>Hỏi bảng xếp hạng Người Tuyết; bảng về sau bằng <see cref="HudState.SnowRanking"/>.</summary>
        string AskRanking();
    }

    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: gửi lệnh của sự kiện; null: Offline.</summary>
        public ISnowHandler SnowHandler;

        /// <summary>SnowInfo vừa đổi: cập nhật cửa sổ đang mở.</summary>
        public void SnowUpdated() => _windows.RefreshSnow();
    }
}
