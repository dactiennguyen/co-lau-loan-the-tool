using System.Collections.Generic;
using Games.Core.Skills;
using Games.Core.Text;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#trạng-thái-commhasqbc
    public static class AutoFarmSpec
    {
        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        public static class Text
        {
            public static string PickMob => L.T("auto.error.pick_mob");
            public static string OutOfTime => L.T("auto.error.out_of_time");
            public static string LeftMap => L.T("auto.text.left_map");
            public static string Paused => L.T("auto.text.paused");
            public static string CantEnter => L.T("auto.text.cant_enter");
            public static string Level(int n) => L.F("auto.error.level_too_low", ("level", n));
            /// <summary>Dừng vì đã thua đủ số trận đặt trong cửa sổ (phần thêm của bản làm lại).</summary>
            public static string Lost(int n) => L.F("auto.text.lost", ("count", n));
            /// <summary>Dừng vì người chơi bấm "Dừng sau trận" (phần thêm của bản làm lại).</summary>
            public static string StoppedAfterBattle => L.T("auto.text.stopped_after_battle");
            /// <summary>Dừng vì "Tự đổi nhẫn Luyện Ngục" (phần thêm của bản làm lại, <see cref="AutoRing"/>): hết nhẫn cùng tầng, chỉ còn nhẫn
            /// chưa khoá, server không đổi.</summary>
            public static string NoRing(int tier) => L.F("auto.text.no_ring", ("tier", tier));
            public static string OnlyUnlockedRing(int tier) => L.F("auto.text.only_unlocked_ring", ("tier", tier));
            public static string RingNotSwapped => L.T("auto.text.ring_not_swapped");
        }

        // docs/app/auto-fight-original.md#hết-giờ
        public static class Status
        {
            public static string TimePrefix => L.T("auto.status.time_prefix");
            public const string Unknown = "...";
            public static string Free(string used, string max) => L.F("auto.status.free", ("used", used), ("max", max));
            public static string Buy => L.T("auto.status.buy");
        }

        // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
        /// <summary>Chữ của thanh HUD (<c>sqj.act</c> 0x27bf4f8): trong trận, đang chạy, tạm dừng; chữ bấm được bên phải.</summary>
        public static class Bar
        {
            public static string InBattle => L.T("auto.bar.in_battle");
            /// <summary>Máy đang đánh hộ riêng trận này (nút Đánh hộ), không phải tự động ngoài bản đồ: chỉ có chữ, dừng bằng nút Tự chơi.</summary>
            public static string Assist => L.T("auto.bar.assist");
            public static string RunningPrefix => L.T("auto.bar.running_prefix");
            public static string PausedPrefix => L.T("auto.bar.paused_prefix");
            public static string Stop => L.T("common.button.stop");
            public static string Resume => L.T("common.button.continue");
            /// <summary>Chữ trái khi giờ không giới hạn (<see cref="AutoClock.Unlimited"/>): không có giờ còn lại.</summary>
            public static string Running => L.T("auto.bar.running");
            public static string PausedOnly => L.T("auto.bar.paused");
            /// <summary>Trong trận tự động (phần thêm của bản làm lại): chữ bấm được để dừng khi hết trận, và chữ trái + nút huỷ sau khi bấm.</summary>
            public static string StopAfterBattle => L.T("auto.bar.stop_after_battle");
            public static string StoppingAfterBattle => L.T("auto.bar.stopping_after_battle");
            public static string CancelStop => L.T("common.button.cancel");
        }

        /// <summary>Còn lại (u64) máy chủ gửi khi tự động không giới hạn giờ (game-server/docs/rules/auto.md#cấu-hình). Là
        /// <c>long.MaxValue</c>, không phải <c>ulong.MaxValue</c>: bản client cũ đọc <c>(long)</c> vẫn thấy còn giờ, không thành −1.</summary>
        public const ulong UnlimitedLeftMs = long.MaxValue;

        /// <summary>Cấp mở mặc định trước khi nhận <c>s2c/1276</c>: 1 như <c>[auto].level</c> của server (chủ game 09/12: tự động từ cấp
        /// 1; game gốc <c>sqg.g</c> = 10).</summary>
        public const int DefaultLevel = 1;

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
            /// <summary>Sau lần xin nhặt cuối, chờ server trả lời (rương mất khỏi đất) tối đa chừng này ms rồi mới đi tiếp; trong lúc
            /// chờ vẫn quét rương trong tầm (rương về muộn).</summary>
            public const long PickWaitMs = 1500;
            /// <summary>Sau trận của mình còn nhặt rương chừng này ms kể từ lúc ra trận hay lần nhặt gần nhất (rương về muộn); hết thì
            /// thôi.</summary>
            public const long PickMs = 5000;
            /// <summary>Tìm lại đường tới quái sau chừng này tick dù đường cũ chưa hết (quái tự đi), ở chỗ đứng yên kế tiếp trên
            /// đường (không nhả phím giữa chừng).</summary>
            public const int ReplanTicks = 25;
            /// <summary>Lần tìm đường hỏng liên tiếp tới cùng một con thì bỏ con đó, chọn con khác.</summary>
            public const int SeekFailures = 3;
            /// <summary>Con không tới được, hay đã chém mà không vào trận, thì bỏ qua chừng này ms rồi mới thử lại.</summary>
            public const long UnreachableMs = 10000;
            /// <summary>Đi tới một con quá chừng này tick (30 s) mà chưa tới tầm thì bỏ con đó, chọn con khác.</summary>
            public const int SeekTicksMax = 750;
            /// <summary>Sau trận (đóng hộp kết quả, nhặt xong) chờ chừng này ms rồi mới tìm quái tiếp.</summary>
            public const long SeekDelayMs = 500;
            /// <summary>Xin sửa đồ rồi chờ độ bền mới tối đa chừng này ms mới đi tìm quái; quá thì cứ đi đánh.</summary>
            public const long RepairWaitMs = 3000;
            /// <summary>Xin đổi nhẫn rồi chờ nhẫn mới hiện ra tối đa chừng này ms; quá thì dừng. Không xin lại: túi của client còn cũ thì ô đó
            /// giờ là nhẫn hỏng vừa tháo, xin lại là đeo nó vào.</summary>
            public const long RingWaitMs = 15000;
            /// <summary>Xin đổi nhẫn mà chừng này ms chưa thấy trả lời: thử xem kết nối còn sống không. Đã chết thì game nối lại rồi tự động
            /// chạy tiếp, thay vì hết <see cref="RingWaitMs"/> là dừng hẳn.</summary>
            public const long RingProbeMs = 5000;
            /// <summary>Thua đủ chừng này trận trong một lần chạy thì dừng (mặc định của ô trong cửa sổ; 0 là không dừng).</summary>
            public const int LossLimitDefault = 10, LossLimitMax = 999;
        }

        /// <summary>Bit ô sửa đồ của cửa sổ (Nón, Áo, Vũ khí, Nhẫn, Cánh, Giày, Dây chuyền; <c>com.mh.a.sqo</c>, <c>1 &lt;&lt; i</c>)
        /// → ô trang bị của server (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền, 7 cánh).</summary>
        public static readonly IReadOnlyList<int> RepairSlots = new int[] { 2, 1, 0, 4, 7, 3, 5 };

        // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác
        /// <summary>Các ô của cửa sổ Tự động (<c>com.g.b.sqa</c>, <c>sqp</c>, <c>sql</c>; <c>com.mh.a.sqs</c>, <c>sqc</c>).</summary>
        public static class Window
        {
            /// <summary>"&lt; Trước" / "Sau &gt;" khi chưa chọn quân (<c>com.g.b.squ</c> 0x27d77fc).</summary>
            public static string PickPieceFirst => L.T("auto.window.pick_piece_first");

            /// <summary>Dòng trạng thái thứ tự quân (<c>sqp.c()</c> 0x27db9ec).</summary>
            public static string DefaultOrderText => L.T("auto.window.default_order");
            public static string CustomOrderText => L.T("auto.window.custom_order");

            /// <summary>% máu lúc Bắt đầu (<c>sqa.a(String, 30)</c> 0x27b33b4): rỗng thì 30, bản làm lại ô bình máu thì 50 (<see cref="HpEmpty"/>); kẹp
            /// <c>max(1, min(100, v))</c> (<c>sqc.a(int)</c> 0x19d1b64).</summary>
            public const int PotionEmpty = SkillTreeSpec.Auto.DefaultPotionPct, HpEmpty = SkillTreeSpec.Auto.DefaultHpPct, PotionMin = 1, PotionMax = 100;

            /// <summary>Mặt nạ ô sửa khi chưa lưu (<c>sqlr.p()</c> 0x12aca70): cả 7 ô.</summary>
            public const int RepairMaskDefault = 127;

            /// <summary>Mặt nạ loại đồ nhặt khi chưa lưu (bit theo <see cref="AutoPickKind"/>): mọi loại.</summary>
            public const int PickKindsDefault = AutoPickKinds.All;

            /// <summary>Mặt nạ phẩm chất trang bị nhặt khi chưa lưu (<see cref="AutoPickGear.Bit"/>): cả bốn.</summary>
            public const int PickQualitiesDefault = 15;

            /// <summary>Mặt nạ đồ nam, đồ nữ nhặt khi chưa lưu (<see cref="AutoPickGear.GenderBit"/>): cả hai.</summary>
            public const int PickGendersDefault = 3;
        }
    }
}
