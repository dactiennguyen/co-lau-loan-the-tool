namespace Games.Core.Specs
{
    /// <summary>
    /// Thuật toán tự đánh của bản làm lại (không phải của game gốc), chuyển từ app/core/src/battle.rs (v3): hai mức người chơi chọn
    /// và các hằng số của phép tìm nước.
    /// </summary>
    // docs/app/auto-fight-levels.md
    public static class AutoAiSpec
    {
        // docs/app/auto-fight-levels.md#hai-mức (người dùng chốt 03/12: chỉ Thường và Siêu cấp, bỏ Khá)
        public static class Levels
        {
            public const int Normal = 0, Super = 1;
            public const int Default = Super;
            public static readonly string[] Names = { "Thường", "Siêu cấp" };

            /// <summary>Mức đang dùng: Thường giữ Thường; mọi giá trị khác (Khá = 1, Giỏi = 2 của bản ba mức, số lạ) là Siêu cấp.</summary>
            public static int Clamp(int level) => level == Normal ? Normal : Super;
        }

        /// <summary>Nước hạ được đối thủ (moveValue trả 1e4 trong battle.rs; ở đây lớn hơn mọi lượng HP có thể có).</summary>
        public const double Kill = 1e9;
        /// <summary>Kỹ năng hạ được quái: 0,85 × Kill, thua một nước đổi viên hạ được (cast_skill).</summary>
        public const double SkillKill = 0.85 * Kill;
        /// <summary>Giữ lượt đáng bao nhiêu thanh kiếm (extra_turn 10 HP của battle.rs khi một kiếm 10 HP; tính theo kiếm để không lệch
        /// khi chỉ số lớn). Thường: cho nước của mình. Siêu cấp: nước của mình thay bằng nước tốt nhất sau nó (Flat), nhưng nước đáp của
        /// quái được thêm lượt vẫn tính giá trị này (như Strategy::win giữ extra_turn).</summary>
        public const double ExtraTurnSwords = 1;
        /// <summary>Phần nước đáp của quái bị trừ (reply) và phần nước sau lượt thêm được cộng (lookahead).</summary>
        public const double Reply = 1, Lookahead = 1;
        /// <summary>Đầy thanh sức mạnh đáng 3 kiếm (move_value: min(100 − s2, đào) / 100 × 3 × kiếm).</summary>
        public const double PowerSwords = 3;
        /// <summary>Đầy sức mạnh thì đòn kiếm kế tiếp gấp đôi.</summary>
        public const double FullFactor = 2;
        /// <summary>cast_skill: kỹ năng ít nhất trúng 3 kiếm; đầy sức mạnh thì thêm 4 kiếm; nội lực ≥ 2 × giá thì dùng ngay.</summary>
        public const double LeastSkillSwords = 3, FullSkillSwords = 4, ManaPile = 2;
        /// <summary>Thanh nội lực, sức mạnh khi máy chủ không gửi giá trị tối đa.</summary>
        public const double DefaultBar = 100;
        /// <summary>Hai nước chênh nhau dưới mức này coi như bằng điểm: xét thứ tự ưu tiên ăn quân.</summary>
        public const double TieEps = 1e-6;

        /// <summary>Giá trị một viên trước khi thấy viên đó trong trận (bản Offline: kiếm 10, tim 2, âm dương 7,7 / 3, đào 5).</summary>
        // docs/app/auto-fight-levels.md#học-giá-trị-quân
        public static class Prior
        {
            public const double OwnSword = 10, MobSword = 8, Heart = 2, YinYang = 2.5, Peach = 5;
            /// <summary>Sát thương kỹ năng trước lần dùng đầu: 3 kiếm gốc + khoảng 2 kiếm bị phá.</summary>
            public const double SkillSwords = 5;
        }

        /// <summary>Giá trị ban đầu được tính như bao nhiêu viên đã thấy (runner_v3 learn: 6 viên; kỹ năng 1 lần). Kiếm của mình chỉ
        /// 1 viên vì giá trị ban đầu là đoán, đòn đầu tiên gần như thay hẳn.</summary>
        public static class Weight
        {
            public const double OwnSword = 1, Piece = 6, Skill = 1;
        }

        /// <summary>Quái chọn nước thế nào (mob_ai của battle.rs, docs/app/events/07-auto-battle.md#cách-quái-chọn-nước).</summary>
        public static class Mob
        {
            public static readonly double[] Piece = { 0.379, 0.412, 0.255, 0.163, -0.068, -0.054, -0.028 };
            public const double Cascade = -0.014, ExtraTurn = 1.485, FirstFound = 1.024, Cast = 0.5;
        }
    }
}
