using System;
using Games.Core.Net;

namespace Games.Core.Daily
{
    /// <summary>
    /// Nhiệm vụ ngày của chế độ Online (game-server/docs/rules/daily.md): nhận DailyQuest (như <c>s2c/1195</c>) lúc vào game (khi
    /// đang giữ), sau Nhận / Hoàn thành / Hủy ở Hương Lão, khi tiến độ đổi; giữ nhiệm vụ đang làm. Đăng ký gói ngay khi dựng (trước
    /// EnterGame). Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteDaily
    {
        public RemoteDaily(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router) { }

        /// <summary>Dựng trên router bất kỳ (test). Không gửi gói nào: Nhận, Hoàn thành, Hủy đi qua menu Hương Lão (NpcChoose).</summary>
        public RemoteDaily(PacketRouter r)
        {
            r.On(Opcodes.S2C.DailyQuest, f =>
            {
                DailyNews n = DailyMessages.Quest(f.Payload);
                switch (n.Kind)
                {
                    case DailyNews.KindQuest: Quest = n; break;
                    case DailyNews.KindProgress:
                        if (Quest != null) (Quest.Progress, Quest.Target) = (n.Progress, n.Target);
                        break;
                    default: Quest = null; break;
                }
                Changed?.Invoke(n);
                if (n.Kind == DailyNews.KindDone)
                    Completed?.Invoke(n.Name, n.Rewards);
            });
        }

        /// <summary>Nhiệm vụ ngày đang giữ (DailyQuest loại 1, tiến độ cộng các gói loại 3); null khi không giữ.</summary>
        public DailyNews? Quest { get; private set; }

        /// <summary>Một gói DailyQuest vừa tới (<see cref="Quest"/> đã đổi theo).</summary>
        public event Action<DailyNews>? Changed;

        /// <summary>
        /// Vừa trả nhiệm vụ (DailyQuest loại 2): tên, phần thưởng; chạy sau <see cref="Changed"/>. Game gốc không có lời báo khi trả
        /// (NP1); bản làm lại báo phần thưởng như QuestDone: người dựng phiên nối event này vào lời báo của bản đồ.
        /// </summary>
        public event Action<string, string[]>? Completed;

        /// <summary>Đăng xuất, mất kết nối: quên nhiệm vụ đang giữ (lần vào game sau server gửi lại).</summary>
        public void Reset() => Quest = null;
    }
}
