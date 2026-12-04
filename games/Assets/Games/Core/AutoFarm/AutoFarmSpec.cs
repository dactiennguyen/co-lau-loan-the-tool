using Games.Core.Skills;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#trạng-thái-commhasqbc
    public static class AutoFarmSpec
    {
        /// <summary><c>com.mh.a.sqb.C</c>: 0 tắt, 1 chờ server, 2 tìm quái và đi, 4 đã chém (chờ vào trận), 5 trong trận, 6 sau
        /// trận (nhặt, sửa), 8 tạm dừng. Tên từng trạng thái chạy là của bản làm lại; ba nhóm a/b/d là của binary.</summary>
        public static class Phase
        {
            public const int Off = 0, Waiting = 1, Seeking = 2, Challenging = 4, Battle = 5, AfterBattle = 6, Paused = 8, BattleAlt = 9;
        }

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        public static class Text
        {
            public const string PickMob = "Hãy chọn ít nhất một loại quái.";
            public const string OutOfTime = "Đã hết giờ tự động, dùng Bùa Tự Động để cộng thêm giờ.";
            public const string LeftMap = "Đã rời bản đồ, dừng tự động";
            public const string Paused = "Tự động đã tạm dừng";
            public const string CantEnter = "Không vào được trận, đã dừng tự động";
            public static string Level(int n) => $"Đạt cấp {n} để dùng tự động.";
            // i18n: auto.stop.lost
            /// <summary>Dừng vì đã thua đủ số trận đặt trong cửa sổ (phần thêm của bản làm lại).</summary>
            public static string Lost(int n) => $"Đã thua {n} trận, dừng tự động";
        }

        // docs/app/auto-fight-original.md#hết-giờ
        public static class Status
        {
            public const string TimePrefix = "Giờ tự động còn: ";
            public const string Unknown = "...";
            public const string FreeFormat = "Miễn phí hôm nay: {0} / {1} (đặt lại lúc 0:00)";
            public const string Buy = "Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Lượng.";
        }

        // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
        /// <summary>Chữ của thanh HUD (<c>sqj.act</c> 0x27bf4f8): trong trận, đang chạy, tạm dừng; chữ bấm được bên phải.</summary>
        public static class Bar
        {
            public const string InBattle = "Tự động", RunningPrefix = "Đang tự động - còn ", PausedPrefix = "Tạm dừng - còn ";
            public const string Stop = "Dừng", Resume = "Tiếp tục";
            // i18n: auto.bar.running, auto.bar.paused
            /// <summary>Chữ trái khi giờ không giới hạn (<see cref="AutoClock.Unlimited"/>): không có giờ còn lại.</summary>
            public static string Running => "Đang tự động";
            public static string PausedOnly => "Tạm dừng";
        }

        /// <summary>Còn lại (u64) máy chủ gửi khi tự động không giới hạn giờ (game-server/docs/rules/auto.md#cấu-hình). Là
        /// <c>long.MaxValue</c>, không phải <c>ulong.MaxValue</c>: bản client cũ đọc <c>(long)</c> vẫn thấy còn giờ, không thành −1.</summary>
        public const ulong UnlimitedLeftMs = long.MaxValue;

        /// <summary>Cấp mở mặc định trước khi nhận <c>s2c/1276</c> (<c>sqg.g</c> = 10).</summary>
        public const int DefaultLevel = 10;

        /// <summary>Cờ của gói bắt đầu (<c>sqc.a()</c> 0x19d1ee0): bit 0 có kỹ năng tự dùng, bit 1 bật bình máu.</summary>
        public const int FlagSkill = 1, FlagPotion = 2;

        /// <summary>Phím game gốc nhả khi dừng (<c>sqb.m()</c>, phím 95).</summary>
        public const int HeldKey = 95;

        /// <summary>
        /// Các số của vòng tìm quái mà binary chưa đọc tới (docs/app/auto-fight-original.md#khác-với-bản-làm-lại): project đặt.
        /// </summary>
        public static class Loop
        {
            /// <summary>Hộp kết quả trận tự đóng sau chừng này ms (tick game gốc đóng hộp −240195 sau 1,5 s; hộp đó là hộp
            /// nào còn mở).</summary>
            public const long ResultCloseMs = 1500;
            /// <summary>Số lần thách đấu hỏng liên tiếp trước khi dừng với <see cref="Text.CantEnter"/>.</summary>
            public const int ChallengeTries = 3;
            /// <summary>Nhặt rương trong tầm: cách nhân vật tối đa chừng này (đơn vị client) theo x và y.</summary>
            public const float PickRangeX = 200, PickRangeY = 120;
            /// <summary>Tìm lại đường tới quái sau chừng này tick dù đường cũ chưa hết (quái tự đi).</summary>
            public const int ReplanTicks = 25;
            /// <summary>Lần tìm đường hỏng liên tiếp tới cùng một con thì bỏ con đó, chọn con khác.</summary>
            public const int SeekFailures = 3;
            /// <summary>Con không tới được, hay đã chém mà không vào trận, thì bỏ qua chừng này ms rồi mới thử lại.</summary>
            public const long UnreachableMs = 10000;
            /// <summary>Tới tầm chém thì đứng chừng này ms rồi mới chém; đi bộ không chờ.</summary>
            public const long AttackDelayMs = 500;
            /// <summary>Sau trận (đóng hộp kết quả, nhặt, sửa xong) chờ chừng này ms rồi mới tìm quái tiếp.</summary>
            public const long SeekDelayMs = 500;
            /// <summary>Thua đủ chừng này trận trong một lần chạy thì dừng (mặc định của ô trong cửa sổ; 0 là không dừng).</summary>
            public const int LossLimitDefault = 10, LossLimitMax = 999;
        }

        /// <summary>Bit ô sửa đồ của cửa sổ (Nón, Áo, Vũ khí, Nhẫn, Cánh, Giày, Dây chuyền; <c>com.mh.a.sqo</c>, <c>1 &lt;&lt; i</c>)
        /// → ô trang bị của server (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền, 7 cánh).</summary>
        public static readonly int[] RepairSlots = { 2, 1, 0, 4, 7, 3, 5 };

        // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác
        /// <summary>Các ô của cửa sổ Tự động (<c>com.g.b.sqa</c>, <c>sqp</c>, <c>sql</c>; <c>com.mh.a.sqs</c>, <c>sqc</c>).</summary>
        public static class Window
        {
            /// <summary>"&lt; Trước" / "Sau &gt;" khi chưa chọn quân (<c>com.g.b.squ</c> 0x27d77fc).</summary>
            public const string PickPieceFirst = "Chạm vào một quân trước.";

            /// <summary>Dòng trạng thái thứ tự quân (<c>sqp.c()</c> 0x27db9ec).</summary>
            public const string DefaultOrderText = "Đang dùng thứ tự mặc định.", CustomOrderText = "Đang dùng thứ tự tự đặt.";

            /// <summary>% máu lúc Bắt đầu (<c>sqa.a(String, 30)</c> 0x27b33b4): rỗng thì 30; kẹp
            /// <c>max(1, min(100, v))</c> (<c>sqc.a(int)</c> 0x19d1b64).</summary>
            public const int PotionEmpty = SkillTreeSpec.Auto.DefaultPotionPct, PotionMin = 1, PotionMax = 100;

            /// <summary>Mặt nạ ô sửa khi chưa lưu (<c>sqlr.p()</c> 0x12aca70): cả 7 ô.</summary>
            public const int RepairMaskDefault = 127;

            /// <summary>Mặt nạ loại đồ nhặt khi chưa lưu (bit theo <see cref="AutoPickKind"/>): cả bốn loại.</summary>
            public const int PickKindsDefault = (1 << AutoPickKinds.Count) - 1;
        }
    }
}
