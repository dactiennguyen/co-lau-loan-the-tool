using System;
using System.Collections.Generic;
using Games.Core.Lucky;
using Games.Core.Spend;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Tab Mốc tiêu (docs/app/hud-windows.md#tab-mốc-tiêu) với mốc mẫu của game-server/data/world.toml [spend_event]: đang chạy (đã nhận
        /// hai mốc, một mốc chờ nhận), chưa mở, đã nhận hết, không có đợt, chạm ô rương xem chi tiết. Trả tên cửa sổ cho WorldHud.Open.
        /// </summary>
        static string MockSpend(WorldHud hud, string part)
        {
            HudState s = hud.State;
            bool soon = part == "welfare-spend-upcoming", done = part == "welfare-spend-done";
            SpendInfo info = part == "welfare-spend-off" ? SpendInfo.Off : MockSpendInfo(soon, done);
            return MockMilestoneTab(hud, s.Spend, info, part != "welfare-spend-off", part == "welfare-spend-item");
        }

        /// <summary>
        /// Tab Mốc nạp (docs/app/hud-windows.md#tab-mốc-nạp), mốc mẫu tính bằng đồng: đang chạy (đã nhận hai mốc, một mốc chờ nhận), chưa mở,
        /// đã nhận hết, không có đợt (chỉ còn Mốc tiêu), chạm ô rương xem chi tiết. Mốc tiêu cũng đang chạy để thấy thứ tự tab.
        /// </summary>
        static string MockTopup(WorldHud hud, string part)
        {
            HudState s = hud.State;
            bool soon = part == "welfare-topup-upcoming", done = part == "welfare-topup-done", off = part == "welfare-topup-off";
            ulong total = soon ? 0ul : done ? 12_000_000ul : 650_000ul;
            uint[] needs = { 50_000, 100_000, 200_000, 500_000, 1_000_000, 2_000_000, 5_000_000, 10_000_000 };
            var rows = new List<SpendMilestone>();
            for (int i = 0; i < needs.Length; i++)
            {
                var items = new List<LuckyCard> { new LuckyCard(42, "Kim", 20u * (uint)(i + 1) * (uint)(i + 1), true) };
                if (i > 0) items.Add(new LuckyCard(417, "Đá cấp 7", (uint)i, true));
                if (i > 3) items.Add(new LuckyCard(720, "Lam Thiết Bảo Rương", (uint)i - 3, true));
                if (i > 5) items.Add(new LuckyCard(745, "Rương Thần Thú", 1, true));
                rows.Add(new SpendMilestone((uint)i + 1, needs[i], done || needs[i] <= 100_000 && !soon ? 2 : needs[i] <= total ? 1 : 0, items));
            }
            ulong now = (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), day = 86_400_000;
            SpendInfo info = off ? SpendInfo.Off : new SpendInfo(soon ? SpendEventState.Upcoming : SpendEventState.Running, soon ? now + day : now - 2 * day,
                now + 5 * day + 3_600_000, total, "Tính mọi lần nạp Kim trong thời gian diễn ra đợt.", rows);
            s.Spend.Set(MockSpendInfo(false, false));
            AfterShot.Add(() => s.Spend.Set(SpendInfo.Off));
            return MockMilestoneTab(hud, s.Topup, info, !off, part == "welfare-topup-item");
        }

        /// <summary>Mốc tiêu mẫu: chưa mở, đã nhận hết, hay đang chạy.</summary>
        static SpendInfo MockSpendInfo(bool soon, bool done)
        {
            ulong now = (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), day = 86_400_000;
            ulong total = soon ? 0ul : done ? 25_000ul : 1_130ul;
            uint[] needs = { 40, 120, 400, 2_000, 4_000, 8_000, 12_000, 20_000 };
            var rows = new List<SpendMilestone>();
            for (int i = 0; i < needs.Length; i++)
            {
                var items = new List<LuckyCard> { new LuckyCard(40, "Xu", 10_000u * (uint)(i + 1) * (uint)(i + 1), true) };
                if (i > 0) items.Add(new LuckyCard(417, "Đá cấp 7", (uint)i, true));
                if (i > 3) items.Add(new LuckyCard(720, "Lam Thiết Bảo Rương", (uint)i - 3, true));
                if (i > 5) items.Add(new LuckyCard(745, "Rương Thần Thú", 1, true));
                rows.Add(new SpendMilestone((uint)i + 1, needs[i], done || needs[i] <= 120 && !soon ? 2 : needs[i] <= total ? 1 : 0, items));
            }
            return new SpendInfo(soon ? SpendEventState.Upcoming : SpendEventState.Running, soon ? now + day : now - 2 * day, now + 5 * day + 3_600_000, total,
                "Tính Kim tiêu ở: Cửa hàng, Thợ Rèn, Mở rương, Chế tạo, Đổi Kim lấy Xu, Sự kiện Noel. Mua ở Chợ trời không tính.", rows);
        }

        /// <summary>Đặt <paramref name="info"/> vào tab mốc <paramref name="st"/>, mở Phúc lợi, chuyển sang tab đó (khi <paramref name="open"/>),
        /// chạm ô rương của thẻ 4 (khi <paramref name="item"/>).</summary>
        static string MockMilestoneTab(WorldHud hud, SpendState st, SpendInfo info, bool open, bool item)
        {
            HudState s = hud.State;
            bool topUp = s.TopUp.Enabled;
            s.TopUp.Enabled = false; // như game đang chạy: tab Nạp đầu ẩn
            st.Set(info);
            AfterShot.Add(() => { st.Set(SpendInfo.Off); s.TopUp.Enabled = topUp; });
            hud.Open("welfare");
            if (open) ClickDeep(hud.Windows.CurrentRoot, L.T(st.Kind == SpendKind.Topup ? "welfare.tab.topup" : "welfare.tab.spend"));
            if (item) ClickDeep(FindDeep(hud.Windows.CurrentRoot, "Card 4"), "Reward Hit 2"); // chạm ô rương
            return null;
        }
    }
}
