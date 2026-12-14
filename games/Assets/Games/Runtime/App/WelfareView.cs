using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Text;
using Games.Core.Welfare;
using Games.UI;
using Games.UI.Screens;

namespace Games
{
    /// <summary>
    /// Bảng Phúc lợi của server (WelfareInfo, WelfareDots; game-server/docs/rules/welfare.md) vào <see cref="HudState"/>: tab Điểm danh
    /// (ngày, cờ hôm nay, lịch tháng, 10 quà ngày, quà mốc tháng), tab Online (Quà thăng cấp, Quà online, phút online) và chấm đỏ. Client chỉ hiển thị;
    /// các tab server chưa có (Nạp đầu, danh sách mã quà) không đụng tới.
    /// </summary>
    public static class WelfareView
    {
        /// <summary>Mã vật phẩm Xu khóa của game (#41), như quà tiền trong thư (<see cref="RemoteMailMarket.XuLockItem"/>).</summary>
        public const int XuLockItem = RemoteMailMarket.XuLockItem;

        static ItemCatalog Cat => ItemArt.Catalog;

        /// <summary>Đổ <paramref name="info"/> (null: chưa nhận, bỏ dữ liệu mẫu của nguồn giả) và mặt nạ <paramref name="dots"/>.</summary>
        public static void Apply(HudState s, WelfareInfo info, int dots)
        {
            if (s == null) return;
            s.Welfare.Dot = dots != 0;
            s.Welfare.Loaded = info != null;
            s.Welfare.CheckinRewards.Clear();
            s.Welfare.MonthMilestones.Clear();
            s.Welfare.LevelUpMilestones.Clear();
            s.Welfare.OnlineMilestones.Clear();
            if (info == null)
            {
                s.Welfare.CheckedIn = false;
                s.Welfare.CheckinMask = 0;
                s.Welfare.OnlineMinutes = 0;
                s.Welfare.Spin.Reset(); // chưa có bảng (phiên mới) như sqc.i() → sql.reset(): bỏ ô vừa nhận
                return;
            }
            s.Welfare.CheckedIn = info.CheckedToday;
            if (info.Day > 0) s.Welfare.CheckinDay = info.Day;
            if (info.MonthDays > 0) s.Welfare.CheckinDaysInMonth = info.MonthDays;
            s.Welfare.CheckinMask = (int)info.Days;
            if (Month(info.Month, out int year, out int month)) (s.Welfare.CheckinYear, s.Welfare.CheckinMonth) = (year, month);
            foreach (WelfareGift g in info.Gifts)
            {
                List<WelfareState.Reward> r = Rewards(g);
                // Mỗi quà ngày là một ô (s2c/1236 của game gốc: một bản ghi vật phẩm mỗi quà); quà nhiều món chỉ vẽ món đầu.
                s.Welfare.CheckinRewards.Add(r.Count > 0 ? r[0] : new WelfareState.Reward());
            }
            WelfarePart monthly = info.Part(WelfareMessages.Month);
            if (monthly != null) Rows(monthly, s.Welfare.MonthMilestones);
            WelfarePart level = info.Part(WelfareMessages.Level);
            if (level != null) Rows(level, s.Welfare.LevelUpMilestones);
            WelfarePart online = info.Part(WelfareMessages.Online);
            if (online != null)
            {
                Rows(online, s.Welfare.OnlineMilestones);
                s.Welfare.OnlineMinutes = (int)Math.Min(online.Progress, int.MaxValue);
            }
        }

        /// <summary>"2026-11" → (2026, 11).</summary>
        public static bool Month(string text, out int year, out int month)
        {
            year = month = 0;
            string[] p = (text ?? "").Split('-');
            return p.Length >= 2 && int.TryParse(p[0], out year) && int.TryParse(p[1], out month) && month >= 1 && month <= 12 && year > 0;
        }

        static void Rows(WelfarePart part, List<WelfareState.Milestone> into)
        {
            foreach (WelfareRow row in part.Rows)
            {
                var m = new WelfareState.Milestone { Id = row.Id, Need = (int)Math.Min(row.Need, int.MaxValue), State = row.Status };
                m.Rewards.AddRange(Rewards(row.Gift));
                into.Add(m);
            }
        }

        /// <summary>
        /// Ô quà: Xu khóa trước (món #41, không vẽ ổ khoá vì là tiền vào ví), rồi các món (mã client, tên server, đã khoá giao dịch như luật
        /// "Mọi món đã khoá giao dịch" của server).
        /// </summary>
        public static List<WelfareState.Reward> Rewards(WelfareGift g)
        {
            var list = new List<WelfareState.Reward>();
            if (g == null) return list;
            if (g.XuLock > 0)
            {
                ItemDef d = Cat?.Get(XuLockItem);
                list.Add(new WelfareState.Reward
                {
                    ItemId = XuLockItem, Icon = d?.icon ?? -1, Name = d?.name ?? L.T("common.currency.xu_locked"), Quantity = (int)Math.Min(g.XuLock, int.MaxValue), Locked = false,
                });
            }
            foreach (WelfareGiftItem it in g.Items)
            {
                int id = ServerItemIds.ClientItemId(it.ItemId);
                ItemDef d = Cat?.Get(id);
                list.Add(new WelfareState.Reward { ItemId = id, Icon = d?.icon ?? -1, Name = string.IsNullOrEmpty(it.Name) ? d?.name ?? "" : it.Name, Quantity = Math.Max(1, it.Quantity), Locked = true });
            }
            return list;
        }
    }
}
