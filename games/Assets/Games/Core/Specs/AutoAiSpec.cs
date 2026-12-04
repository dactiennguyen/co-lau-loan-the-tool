namespace Games.Core.Specs
{
    /// <summary>
    /// Thuật toán tự đánh của bản làm lại (không phải của game gốc), chuyển từ app/core/src/battle.rs (v3): hai mức người chơi chọn
    /// và các hằng số của phép tìm nước.
    /// </summary>
    // docs/app/auto-fight-levels.md
    public static class AutoAiSpec
    {
        // docs/app/auto-fight-levels.md#hai-mức (người dùng chốt 04/12: Thường và Thông minh, cả hai chọn hành động như best_action của Rust)
        public static class Levels
        {
            public const int Normal = 0, Smart = 1;
            public const int Default = Smart;
            public static readonly string[] Names = { "Thường", "Thông minh" };

            /// <summary>Mức đang dùng: Thường giữ Thường; mọi giá trị khác (Siêu cấp = 1 đã lưu, Giỏi = 2 của bản ba mức, số lạ) là Thông minh.</summary>
            public static int Clamp(int level) => level == Normal ? Normal : Smart;

            /// <summary>Số mẫu phá thử cho mỗi kỹ năng (samples của ActionOptions): Thông minh 16 như Rust, Thường 8 (nhanh hơn, kém chính xác hơn).</summary>
            public static int Samples(int level) => Clamp(level) == Normal ? 8 : 16;
        }

        // docs/app/auto-fight-levels.md#chọn-hành-động
        /// <summary>Hằng số của best_action (app/core/src/battle_actions.rs), đổi sang thang của bản làm lại (Kill = 1e9 thay cho 1e4).</summary>
        public static class Actions
        {
            /// <summary>Phần lần dùng giữ được K (17 trên 128 lần mất): KEEP_K.</summary>
            public const double KeepK = 6.0 / 7.0;
            /// <summary>Kiếm mỗi lượt của mình, của quái (cho kỹ năng tăng chỉ số): OWN_SWORDS, MOB_SWORDS.</summary>
            public const double OwnSwords = 1, MobSwords = 0.42;
            /// <summary>Phần giá trị nội lực kỹ năng tiêu bị tính cho nó: SPEND.</summary>
            public const double Spend = 0.5;
            /// <summary>Kỹ năng đánh trước khi thấy bàn: 3 kiếm + khoảng 1 kiếm bị phá (skill_damage).</summary>
            public const double SkillGuessSwords = 4;
            /// <summary>Một bình tốn nhiều nhất bằng phần nó cho cộng một phần năm của một lần chết (POTION_MARGIN = 2000 khi chết = 1e4).</summary>
            public const double PotionMargin = Kill / 5;
            /// <summary>Giá một bình theo phần HP tối đa: bình máu 1, bình nội lực 0,17 (HP_POTION_SHARE, MP_POTION_SHARE).</summary>
            public const double HpPotionShare = 1, MpPotionShare = 0.17;
            /// <summary>Hoàn Linh Dược (mã 0) hồi ⌊25% HP tối đa⌋; bình máu khác (đồ mẫu của server) +50; bình nội lực +25 (world.toml).</summary>
            public const int PercentPotion = 0;
            public const double PercentPotionShare = 0.25, FlatPotionHp = 50, ManaPotion = 25;
            /// <summary>Điểm của bình máu khi máu không chịu nổi đòn mạnh nhất của quái (mob_threat): dưới nước hay kỹ năng hạ được quái
            /// (Kill, KeepK × Kill), trên mọi việc khác.</summary>
            public const double DangerPotion = 0.5 * Kill;
            /// <summary>Số bình mỗi trận: máu 1 (cờ <c>PotionTaken</c> như game gốc), nội lực 2 (mp_potion_max mặc định của app).</summary>
            public const int MaxMpPotions = 2;
        }

        /// <summary>Nước hạ được đối thủ (moveValue trả 1e4 trong battle.rs; ở đây lớn hơn mọi lượng HP có thể có).</summary>
        public const double Kill = 1e9;
        /// <summary>Giữ lượt đáng bao nhiêu thanh kiếm (extra_turn 10 HP của battle.rs khi một kiếm 10 HP; tính theo kiếm để không lệch
        /// khi chỉ số lớn). Thường: cho nước của mình. Thông minh: nước của mình thay bằng nước tốt nhất sau nó (Flat), nhưng nước đáp của
        /// quái được thêm lượt vẫn tính giá trị này (như Strategy::win giữ extra_turn).</summary>
        public const double ExtraTurnSwords = 1;
        /// <summary>Phần nước đáp của quái bị trừ (reply) và phần nước sau lượt thêm được cộng (lookahead).</summary>
        public const double Reply = 1, Lookahead = 1;
        /// <summary>Đầy thanh sức mạnh đáng 3 kiếm (move_value: min(100 − s2, đào) / 100 × 3 × kiếm).</summary>
        public const double PowerSwords = 3;
        /// <summary>Đầy sức mạnh thì đòn kiếm kế tiếp gấp đôi.</summary>
        public const double FullFactor = 2;
        /// <summary>Kỹ năng đánh ít nhất trúng 3 kiếm (skill_score: W × (3 + kiếm bị phá)).</summary>
        public const double LeastSkillSwords = 3;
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
