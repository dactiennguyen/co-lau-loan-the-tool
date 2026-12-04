using System.Collections.Generic;
using System.Text;
using Games.Core.Shop;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    /// <summary>
    /// Hương Lão Trần Bá của chế độ Offline, theo luật của server (game-server/docs/rules/npc-menu.md, activity.md, daily.md;
    /// <c>[luong_exchange]</c>, <c>[activity]</c>, <c>[daily]</c> của data/world.toml): Mã quà tặng mở tab Giftcode của Phúc lợi;
    /// Đổi lượng trừ Lượng và cộng Xu hay Xu khóa của <see cref="HudState"/> ngay; Nhiệm vụ hàng ngày nhận, hủy nhiệm vụ Sử dụng
    /// vật phẩm (tab Phụ của khung nhiệm vụ, tối đa 3 lượt, hủy vẫn tính; Offline không có tiến độ nên không có Hoàn thành);
    /// Điểm năng động hiện điểm <see cref="Points"/> (mặc định 0, tuần mới) và cấp của nhân vật, Đổi Xu theo cùng luật.
    /// </summary>
    public static class MockElder
    {
        public const long Luong = 50, Xu = 50_000, XuLock = 55_000;
        public const int Need = 100, Slots = 500, LineMax = 56;

        public const string ExchangeText = "Con muốn đổi gì.";
        public static readonly string[] ExchangeRows = { "50 lượng nhận 50.000 Xu", "50 lượng nhận 55.000 Xu khóa" };
        public static readonly string[] ActivityRows = { "Đổi Xu", "Cách tính điểm", "Đóng" };

        /// <summary>Chữ "Cách tính điểm" của game gốc (<c>s2c/0</c>, G1), như <c>activity::help</c> của server.</summary>
        public const string Help =
            "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm vụ / ngày); " +
            "Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá thấp so với con); Tham gia Bạch Hổ " +
            "(cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 điểm (tối đa 4 / ngày). Đủ 100 điểm: đổi Xu khóa " +
            "lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần chỉ 500 người đổi đầu tiên có suất.";

        /// <summary>Điểm năng động tuần này và đã đổi chưa (mock UI, test đặt).</summary>
        public static int Points;
        public static bool Exchanged;

        public const int DailyPerDay = 3;
        public const string DailyQuestName = "Sử dụng vật phẩm", DailyQuestGoal = "Sử dụng 0/3 vật phẩm trong trận đấu";

        /// <summary>Số lượt nhiệm vụ ngày đã nhận hôm nay (mock UI, test đặt). Đang giữ nhiệm vụ là tab Phụ có tên.</summary>
        public static int DailyTaken;

        public static string DailyText(int taken) => $"Hôm nay con đã nhận {taken}/{DailyPerDay} nhiệm vụ hàng ngày.";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.Elder = Pick;

        /// <summary>Hạn mức đổi của cấp: (Xu nhận, Xu khóa cần) = (⌊cấp / 10⌋ × 1.000, × 1,1).</summary>
        public static (long xu, long cost) Limit(int level)
        {
            long xu = System.Math.Max(0, level) / 10 * 1000L;
            return (xu, xu * 110 / 100);
        }

        public static string ActivityText(int level) =>
            $"Điểm năng động tuần này: {Points}/{Need}\nHạn mức đổi (cấp {level}): {ShopRules.Dots((ulong)Limit(level).xu)} Xu, cần " +
            $"{ShopRules.Dots((ulong)Limit(level).cost)} Xu khóa\nTuần này còn {Slots}/{Slots} suất. Hết tuần lúc 00:00 thứ Hai.";

        /// <summary>Nút <paramref name="label"/> của Hương Lão; null là không phải nút của mock.</summary>
        public static ElderReply Pick(HudState s, int level, string label)
        {
            bool held = !string.IsNullOrEmpty(s.Quest.SideTitle);
            int taken = System.Math.Max(DailyTaken, held ? 1 : 0);
            switch (label)
            {
                case "Mã quà tặng":
                    return new ElderReply { Open = WorldElder.GiftTab };
                case "Nhiệm vụ hàng ngày":
                    return new ElderReply { Text = DailyText(taken), Rows = new[] { held ? "Hủy nhiệm vụ hiện tại" : "Nhận nhiệm vụ" } };
                case "Nhận nhiệm vụ":
                    if (held) return new ElderReply { Toast = "Con đang làm một nhiệm vụ hàng ngày rồi." };
                    if (taken >= DailyPerDay)
                        return new ElderReply { Toast = $"Hôm nay con đã nhận đủ {taken}/{DailyPerDay} nhiệm vụ hàng ngày." };
                    DailyTaken = taken + 1;
                    (s.Quest.SideTitle, s.Quest.SideGoal) = (DailyQuestName, DailyQuestGoal);
                    return new ElderReply { Toast = "Nhận nhiệm vụ hàng ngày thành công." };
                case "Hủy nhiệm vụ hiện tại":
                    if (!held) return new ElderReply { Toast = "Con chưa nhận nhiệm vụ hàng ngày nào." };
                    DailyTaken = taken;
                    s.Quest.SideTitle = s.Quest.SideGoal = "";
                    return new ElderReply { Toast = "Hủy nhiệm vụ thành công" };
                case "Đổi lượng":
                    return new ElderReply { Text = ExchangeText, Rows = ExchangeRows };
                case "Điểm năng động":
                    return new ElderReply { Text = ActivityText(level), Rows = ActivityRows };
                case "Cách tính điểm":
                    return new ElderReply { Text = Wrap(Help, LineMax), Rows = new[] { "OK" } };
                case "Đóng":
                    return new ElderReply();
                case "Đổi Xu":
                    return new ElderReply { Toast = ExchangeXu(s, level) };
            }
            int row = System.Array.IndexOf(ExchangeRows, label);
            if (row < 0) return null;
            if (s.Money.Luong < Luong) return new ElderReply { Toast = "Không đủ Lượng để thực hiện" };
            s.Money.Luong -= Luong;
            if (row == 0) s.Money.Xu += Xu;
            else s.Money.XuLock += XuLock;
            return new ElderReply { Toast = row == 0 ? "Bạn vừa nhận được 50.000 Xu" : "Bạn vừa nhận được 55.000 Xu khóa" };
        }

        static string ExchangeXu(HudState s, int level)
        {
            if (Points < Need) return $"Chưa đủ {Need} điểm năng động (đang có {Points}).";
            if (Exchanged) return "Tuần này con đã đổi rồi.";
            (long xu, long cost) = Limit(level);
            if (xu == 0) return "Cần đạt cấp 10 để đổi.";
            if (s.Money.XuLock < cost) return "Không đủ Xu khóa để thực hiện";
            s.Money.XuLock -= cost;
            s.Money.Xu += xu;
            Exchanged = true;
            return $"Bạn vừa nhận được {ShopRules.Dots((ulong)xu)} Xu";
        }

        /// <summary>Xuống dòng theo từ, mỗi dòng tối đa <paramref name="width"/> ký tự (như <c>npc_menu::wrap</c> của server).</summary>
        public static string Wrap(string text, int width)
        {
            var lines = new List<string>();
            foreach (string para in (text ?? "").Split('\n'))
            {
                var line = new StringBuilder();
                foreach (string word in para.Split(' '))
                {
                    if (word.Length == 0) continue;
                    if (line.Length > 0 && line.Length + 1 + word.Length > width)
                    {
                        lines.Add(line.ToString());
                        line.Clear();
                    }
                    if (line.Length > 0) line.Append(' ');
                    line.Append(word);
                }
                lines.Add(line.ToString());
            }
            return string.Join("\n", lines);
        }
    }
}
