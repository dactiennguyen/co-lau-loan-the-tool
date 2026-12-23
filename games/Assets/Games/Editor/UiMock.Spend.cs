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
        /// Tab Quà tri ân (docs/app/hud-windows.md#tab-quà-tri-ân) với mốc mẫu của game-server/data/world.toml [spend_event]: đang chạy (đã nhận
        /// hai mốc, một mốc chờ nhận), chưa mở, đã nhận hết, không có đợt, chạm ô rương xem chi tiết. Trả tên cửa sổ cho WorldHud.Open.
        /// </summary>
        static string MockSpend(WorldHud hud, string part)
        {
            HudState s = hud.State;
            bool topUp = s.TopUp.Enabled;
            s.TopUp.Enabled = false; // như game đang chạy: tab Nạp đầu ẩn
            ulong now = (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), day = 86_400_000;
            bool soon = part == "welfare-spend-upcoming", done = part == "welfare-spend-done";
            ulong total = soon ? 0ul : done ? 25_000ul : 1_130ul;
            uint[] needs = { 40, 120, 400, 2_000, 4_000, 8_000, 12_000, 20_000 };
            var rows = new List<SpendMilestone>();
            for (int i = 0; i < needs.Length; i++)
            {
                var items = new List<LuckyCard> { new LuckyCard(41, "Xu khóa", 10_000u * (uint)(i + 1) * (uint)(i + 1), true) };
                if (i > 0) items.Add(new LuckyCard(417, "Đá cấp 7", (uint)i, true));
                if (i > 3) items.Add(new LuckyCard(720, "Lam Thiết Bảo Rương", (uint)i - 3, true));
                if (i > 5) items.Add(new LuckyCard(745, "Rương Thần Thú", 1, true));
                rows.Add(new SpendMilestone((uint)i + 1, needs[i], done || needs[i] <= 120 && !soon ? 2 : needs[i] <= total ? 1 : 0, items));
            }
            SpendInfo info = part == "welfare-spend-off" ? SpendInfo.Off : new SpendInfo(soon ? SpendEventState.Upcoming : SpendEventState.Running,
                soon ? now + day : now - 2 * day, now + 5 * day + 3_600_000, total,
                "Tính Kim tiêu ở: Cửa hàng, Pháp sư, Mở rương, Chế tạo, Đổi Kim lấy Xu, Sự kiện Noel. Mua ở Chợ trời không tính.", rows);
            s.Spend.Set(info);
            AfterShot.Add(() => { s.Spend.Set(SpendInfo.Off); s.TopUp.Enabled = topUp; });
            hud.Open("welfare");
            if (part != "welfare-spend-off") ClickDeep(hud.Windows.CurrentRoot, L.T("welfare.tab.spend"));
            if (part == "welfare-spend-item") ClickDeep(FindDeep(hud.Windows.CurrentRoot, "Card 4"), "Reward Hit 2"); // chạm ô rương
            return null;
        }
    }
}
