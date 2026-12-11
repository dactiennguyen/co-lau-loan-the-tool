using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Battle.Rules;
using TreeAuto = Games.Core.Skills.SkillTreeSpec.Auto;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
    /// <summary>
    /// Cài đặt của một lần chạy (<c>com.mh.a.sqc</c>): các loại quái đã chọn (<c>d</c>), kỹ năng tự dùng (<c>f</c>, −1 không
    /// dùng), bình máu (<c>g</c>) và % (<c>h</c>), cùng phần thêm của bản làm lại (mức tự đánh, thứ tự ăn quân). Lưu vào prefs
    /// theo mã bản đồ khi Bắt đầu (<c>sqlr.a(map, chuỗi)</c>); chuỗi của game gốc (<c>sqc.d()</c>) chưa đọc nên bản làm lại
    /// dùng chuỗi riêng (<see cref="Write"/>).
    /// </summary>
    public sealed class AutoSettings
    {
        public List<int> Mobs = new List<int>();
        /// <summary>Các chưởng tích cho tự đánh dùng (rỗng: tự cân mọi chưởng đã học; <see cref="AutoPlayConfig.Skills"/>).</summary>
        public List<int> Skills = new List<int>();
        public bool Potion = true;
        public int PotionPct = TreeAuto.DefaultPotionPct;
        public int Level = AutoPlaySpec.Levels.Default;
        public int[] PieceOrder = AutoPieces.Default();
        /// <summary>Thua đủ chừng này trận trong lần chạy thì dừng; 0 là không dừng (phần thêm của bản làm lại).</summary>
        public int LossLimit = AutoFarmSpec.Loop.LossLimitDefault;

        /// <summary><c>sqc.a()</c> 0x19d1ee0: bit 0 khi có kỹ năng tự dùng (bản làm lại: có tích chưởng), bit 1 khi bật bình máu.</summary>
        public int Flags => (Skills.Count > 0 ? AutoFarmSpec.FlagSkill : 0) | (Potion ? AutoFarmSpec.FlagPotion : 0);

        public AutoSettings Copy() => new AutoSettings
        {
            Mobs = new List<int>(Mobs), Skills = new List<int>(Skills), Potion = Potion, PotionPct = PotionPct, Level = Level, PieceOrder = (int[])PieceOrder.Clone(),
            LossLimit = LossLimit,
        };

        /// <summary>Đưa vào cài đặt tự chơi trong trận (<see cref="AutoFarmController.Play"/>).</summary>
        public void Apply(AutoPlayConfig c)
        {
            c.Skills = new List<int>(Skills);
            c.Potion = Potion;
            c.PotionPct = PotionPct;
            c.Level = AutoPlaySpec.Levels.Clamp(Level);
            if (PieceOrder != null && PieceOrder.Length == c.PieceOrder.Length) Array.Copy(PieceOrder, c.PieceOrder, PieceOrder.Length);
        }

        public static AutoSettings From(AutoPlayConfig c, IEnumerable<int> mobs) => new AutoSettings
        {
            Mobs = new List<int>(mobs), Skills = new List<int>(c.Skills), Potion = c.Potion, PotionPct = c.PotionPct, Level = c.Level, PieceOrder = (int[])c.PieceOrder.Clone(),
        };

        /// <summary><c>quái,quái;−1;bình (0/1);%;mức;thứ tự;thua tối đa;chưởng,chưởng</c>. Ô thứ hai là "chưởng ưu tiên" của bản trước
        /// 11/12, nay luôn −1: bản cũ đọc chuỗi mới thì không ưu tiên chưởng nào. Các chưởng tích nằm ở ô cuối (bản cũ bỏ qua ô thừa).</summary>
        public string Write() => string.Join(";", string.Join(",", Mobs), TreeAuto.None.ToString(CultureInfo.InvariantCulture), Potion ? "1" : "0",
            PotionPct.ToString(CultureInfo.InvariantCulture), Level.ToString(CultureInfo.InvariantCulture), string.Join(",", PieceOrder),
            LossLimit.ToString(CultureInfo.InvariantCulture), string.Join(",", Skills));

        /// <summary>Ô "thua … trận thì dừng": chỉ chữ số; rỗng hay hỏng thì mặc định, kẹp 0…<see cref="AutoFarmSpec.Loop.LossLimitMax"/>.</summary>
        public static int ReadLossLimit(string? text)
        {
            string? t = text?.Trim();
            if (string.IsNullOrEmpty(t) || !long.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out long v))
                return AutoFarmSpec.Loop.LossLimitDefault;
            return (int)Math.Min(AutoFarmSpec.Loop.LossLimitMax, v);
        }

        /// <summary>Đọc lại <see cref="Write"/>; chuỗi hỏng hay rỗng thì null. Chuỗi cũ sáu phần (chưa có ô thua) thì thua tối đa mặc định;
        /// chuỗi chưa có ô chưởng tích (trước 11/12) thì không tích chưởng nào.</summary>
        public static AutoSettings? Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] p = text.Split(';');
            if (p.Length < 6) return null;
            var s = new AutoSettings();
            foreach (string m in p[0].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                if (int.TryParse(m, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)) s.Mobs.Add(id);
                else return null;
            // Ô "chưởng ưu tiên" của bản trước 11/12 (một mã hay −1): chỉ kiểm cho chuỗi không hỏng, không đổi thành chưởng tích, vì
            // "ưu tiên X nhưng vẫn dùng chưởng khác" khác hẳn "chỉ dùng X".
            // Bản thử trước bản sửa này ghi danh sách "a,b" ở đây: vẫn đọc được (không mất cả bộ), chỉ không lấy làm chưởng tích.
            foreach (string k in p[1].Split(','))
                if (!int.TryParse(k, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)) return null;
            s.Potion = p[2] == "1";
            if (!int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.PotionPct)) return null;
            if (!int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Level)) return null;
            string[] order = p[5].Split(',');
            if (order.Length != s.PieceOrder.Length) return null;
            var seen = new bool[order.Length];
            for (int i = 0; i < order.Length; i++)
            {
                if (!int.TryParse(order[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int k) || k < 0 || k >= order.Length || seen[k]) return null;
                seen[k] = true;
                s.PieceOrder[i] = k;
            }
            // Số trận thua hỏng (sửa tay, quá int) thì về mặc định, giữ phần còn lại của bộ cài đặt.
            if (p.Length >= 7 && int.TryParse(p[6], NumberStyles.None, CultureInfo.InvariantCulture, out int loss))
                s.LossLimit = Math.Min(AutoFarmSpec.Loop.LossLimitMax, loss);
            if (p.Length >= 8)
                foreach (string k in p[7].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    if (!int.TryParse(k, NumberStyles.Integer, CultureInfo.InvariantCulture, out int skill)) return null;
                    else if (skill >= 0 && !s.Skills.Contains(skill)) s.Skills.Add(skill);
            return s;
        }
    }
}
