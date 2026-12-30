using System.Collections.Generic;

namespace Games.Core.Ai
{
    /// <summary>
    /// Thuật toán tự đánh của bản làm lại (không phải của game gốc), chuyển từ app/core/src/battle.rs (v3): các hằng số của phép
    /// tìm nước.
    /// </summary>
    // docs/app/auto-fight-levels.md
    public static class AutoAiSpec
    {
        // docs/app/auto-fight-levels.md#chọn-hành-động
        /// <summary>Hằng số của best_action (app/core/src/battle_actions.rs), đổi sang thang của bản làm lại (Kill = 1e9 thay cho 1e4).</summary>
        public static class Actions
        {
            /// <summary>Phần lần dùng giữ được K (17 trên 128 lần mất): KEEP_K.</summary>
            public const double KeepK = 6.0 / 7.0;
            /// <summary>Kiếm mỗi lượt của mình, của quái (cho kỹ năng tăng chỉ số): OWN_SWORDS, MOB_SWORDS.</summary>
            public const double OwnSwords = 1, MobSwords = 0.42;
            /// <summary>Phần giá trị nội lực kỹ năng tiêu bị tính cho nó (SPEND của Rust là 0,5; bản làm lại dò bằng mô phỏng).</summary>
            public const double Spend = 0.8;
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
            /// <summary>Phần nội lực của bình mana được tính khi so với việc tốt nhất khác (<see cref="ScoredAction.Worth"/>, mô phỏng trong
            /// docs/app/auto-fight-levels.md#luật-của-người-chơi): cả phần thì uống cả khi đang có nước ngon, không tính thì không bao giờ uống.</summary>
            public const double ManaPotionWorth = 0.3;
            /// <summary>Quái còn máu không quá bấy nhiêu kiếm là sắp chết: không uống bình nội lực nữa, đánh luôn (trừ khi đang bơm để tung chưởng).</summary>
            public const double DyingMobSwords = 10;
            /// <summary>Phần máu hồi của bình máu được tính khi so với việc tốt nhất khác, sau số bình tối thiểu: thua khi còn bình trong
            /// túi tốn hơn uống sớm một bình.</summary>
            public const double HpPotionWorth = 0.6;
            /// <summary>Điểm từ đây trở lên (nước hạ được quái, kỹ năng có từ 10% khả năng hạ quái, bình máu lúc nguy) thì làm theo điểm,
            /// trước luật của người chơi (bình mana): <see cref="AutoActions.Choose"/>.</summary>
            public const double Urgent = Kill / 10;
            /// <summary>Kỹ năng có điểm từ đây (gần như chắc hạ được quái) thì tung luôn, không ăn hàng 4 trước.</summary>
            public const double SureKill = 0.75 * Kill;
        }

        /// <summary>Nước hạ được đối thủ (moveValue trả 1e4 trong battle.rs; ở đây lớn hơn mọi lượng HP có thể có).</summary>
        public const double Kill = 1e9;
        /// <summary>Nước kế mới hạ được đối thủ: kém nước hạ ngay (viên mới rơi có thể làm mất nước đó), vẫn trên <see cref="Actions.SureKill"/>.</summary>
        public const double KillNext = 0.9 * Kill;
        /// <summary>Nước có điểm dưới âm mức này là nước để quái có từ 1% khả năng hạ mình ngay lượt sau.</summary>
        public const double DeadlyReply = Kill / 100;
        /// <summary>Giữ lượt đáng bao nhiêu thanh kiếm (extra_turn 10 HP của battle.rs khi một kiếm 10 HP; tính theo kiếm để không lệch
        /// khi chỉ số lớn). Nước của mình thay bằng nước tốt nhất sau nó (Flat), nhưng nước đáp của
        /// quái được thêm lượt vẫn tính giá trị này (như Strategy::win giữ extra_turn).</summary>
        public const double ExtraTurnSwords = 1;
        /// <summary>Phần nước đáp của quái bị trừ (reply) và phần nước sau lượt thêm được cộng (lookahead).</summary>
        public const double Reply = 1, Lookahead = 1;
        /// <summary>Số mẫu phá thử cho mỗi kỹ năng, như Rust.</summary>
        public const int SkillSamples = 16;
        // docs/app/auto-fight-levels.md#trận-tính-giờ-và-lượt-thêm
        /// <summary>Trận tính giờ: mỗi nước đáng thêm phần này của nước tốt nhất sau nó (FOLLOW của battle.rs là 0,5; bản làm lại dò
        /// bằng mô phỏng khi nhìn hai nước).</summary>
        public const double TimedFollow = 0.7;
        /// <summary>Trận tính giờ: bấy nhiêu nước kế điểm cao nhất được nhìn thêm một nước nữa của mình.</summary>
        public const int TimedSecondMoves = 2;
        // docs/app/auto-fight-levels.md#máu-ở-trận-tính-giờ
        /// <summary>Trận tính giờ: đòn kế của quái coi là nặng nhất bấy nhiêu lần đòn trung bình đã thấy (chí mạng × 1,5).</summary>
        public const double TimedWorstBlow = 1.6;
        /// <summary>Trận tính giờ chưa thấy đòn nào của loại quái này: còn hơn phần máu này là an toàn.</summary>
        public const double TimedSafeShare = 0.5;
        /// <summary>Trận tính giờ, đòn kế có thể giết mình: uống bình máu khi máu dưới ít nhất bấy nhiêu %, dù người chơi đặt ngưỡng thấp hơn.</summary>
        public const int TimedPotionPct = 70;
        /// <summary>Số bên đi viên ở trận theo lượt: giữa hai lượt của mình qua bấy nhiêu nước (trận tính giờ chỉ mình đi).</summary>
        public const int SidesMoving = 2;

        /// <summary>
        /// Tăng chỉ số theo % (<see cref="SkillEffect.BuffPercent"/>): auto không biết chỉ số gốc của mình nên coi 1% bằng chừng này điểm,
        /// để Kim Cang Hộ Thể cấp 20 (25%) được chấm như bảng cộng thẳng cũ (+167). Chủ game 30/12.
        /// </summary>
        public const double PercentBuffPoints = 167.0 / 25;
        /// <summary>Mỗi lượt để dành sau nước kế đáng bao nhiêu thanh kiếm.</summary>
        public const double BankedTurnSwords = 2;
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

        // docs/app/auto-fight-levels.md#quên-dần
        /// <summary>Số viên (số lần tung với sát thương kỹ năng) được nhớ nhiều nhất: quá mức này thì điều cũ nhẹ dần, nên thay đồ hay lên
        /// cấp xong học lại trong một, hai trận.</summary>
        public static class Remembered
        {
            public const double Piece = 60, Skill = 10;
        }

        // docs/app/auto-fight-levels.md#để-dành-nội-lực-cho-chưởng-mạnh
        /// <summary>Ước số lượt hạ quái của <see cref="ManaPlan"/>; các số viên đo trên bàn ngẫu nhiên và trận mô phỏng.</summary>
        public static class Plan
        {
            /// <summary>Mỗi ô chưởng phá cho trung bình bấy nhiêu viên của mỗi loại (kể cả chuỗi rơi), và bấy nhiêu lượt thêm.</summary>
            public const double PiecePerCell = 0.17, ExtraTurnPerCell = 0.007;
            /// <summary>Một lần tung không bao giờ tính dưới một phần năm lượt.</summary>
            public const double MostExtraTurn = 0.8;
            /// <summary>Một nước đổi chỗ: số kiếm (trận tính giờ không bị đáp nên chọn được nước nhiều kiếm hơn), số âm dương.</summary>
            public const double SwapSwords = 1, TimedSwapSwords = 3.5, SwapYinYang = 1;
            /// <summary>Nội lực mỗi nước đổi chỗ tính ít nhất bấy nhiêu.</summary>
            public const double LeastSwapMana = 0.1;
            /// <summary>Số âm dương ăn dư ở nước cuối trước khi đủ nội lực.</summary>
            public const double SpillYinYang = 1.5;
            /// <summary>Uống một bình mana tốn bấy nhiêu lượt đổi chỗ: trận theo lượt thì trọn một lượt, trận tính giờ khoảng 1,3 s so với 2,2 s.</summary>
            public const double DrinkTurns = 1, TimedDrinkTurns = 0.5;
            /// <summary>Máu quái tính nhiều nhất bằng bấy nhiêu kiếm (chặn vòng lặp khi máy chủ không gửi máu).</summary>
            public const double MostMobSwords = 500;
        }

        /// <summary>Quái chọn nước thế nào (mob_ai của battle.rs, docs/app/events/07-auto-battle.md#cách-quái-chọn-nước).</summary>
        public static class Mob
        {
            public static readonly IReadOnlyList<double> Piece = new double[] { 0.379, 0.412, 0.255, 0.163, -0.068, -0.054, -0.028 };
            public const double Cascade = -0.014, ExtraTurn = 1.485, FirstFound = 1.024, Cast = 0.5;
        }
    }
}
