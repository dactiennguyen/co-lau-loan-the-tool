using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public BachHoState BachHo { get; } = new BachHoState();

        /// <summary>Lịch sử Bạch Hổ (khác game gốc, chủ game chọn 08/12; game-server/docs/rules/boss.md).</summary>
        public BachHoHistoryState BachHoHistory { get; } = new BachHoHistoryState();
    }

    public sealed class BachHoState
    {
        public sealed class BossRow
        {
            public string Name = "";
            public int Level;
            public long Damage;
        }

        public string Status = "", Session = "", Killer = "", Mine = "", MineValue = "";
        public string[] TierInfo = { "", "", "", "" };
        public List<BossRow>[] Tiers = { new List<BossRow>(), new List<BossRow>(), new List<BossRow>(), new List<BossRow>() };
        public int Tier;
    }

    /// <summary>
    /// Lịch sử Bạch Hổ: một trang các phiên đã kết thúc (mới nhất trước) và bảng của phiên đang xem, vẽ bằng đúng bố cục bảng
    /// Kết quả Bạch Hổ. Phần riêng của bản làm lại (khác game gốc, chủ game chọn 08/12).
    /// </summary>
    public sealed class BachHoHistoryState
    {
        public sealed class Entry
        {
            public ulong Id;
            /// <summary>Giờ mở phiên, giờ Việt Nam "dd/MM/yyyy HH:mm".</summary>
            public string Time = "";
            public string Result = "", Killer = "", Players = "";
            public bool Killed;
        }

        /// <summary>Dòng trên danh sách: "Đang tải...", "Chưa có phiên nào" hay tổng số phiên.</summary>
        public string Status = "";
        /// <summary>Trang đang xem (từ 1) và số trang (0 khi chưa có phiên).</summary>
        public int Page = 1, Pages;
        public List<Entry> Sessions = new List<Entry>();

        /// <summary>Mã phiên đang xem bảng (0: chưa chọn phiên nào).</summary>
        public ulong SessionId;
        public BachHoState Board { get; } = new BachHoState();
    }
}
