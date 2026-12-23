using Games.Core.Arena;
using Games.Core.Text;

namespace Games.UI.Specs
{
    /// <summary>
    /// Cửa sổ "Trận đang diễn ra" của Lôi Đài Quan (<c>com.g.m.sqa extends sqbb</c>, dòng <c>com.g.m.sqm</c>; docs/app/events/20-dau-truong.md
    /// mục "Cửa sổ Trận đang diễn ra"). Khung chung <c>sqbb</c> như hộp Khiêu chiến (<see cref="HudDuelSpec"/>). Số có nhãn [Code] đọc từ
    /// binary 1.2.0; số [Đo ảnh] đo trên ảnh DT1 <c>ldq-danh-sach-tran</c> (vùng game 2307 × 1080, 2,16 điểm ảnh một đơn vị sân khấu)
    /// vì toạ độ trong dòng (<c>sqm.b5</c> từ 7 số của <c>com.g.m.sqo</c>) chưa giải ra.
    /// </summary>
    public static class HudArenaMatchesSpec
    {
        public static string Title => L.T("arena.matches.title");
        public static string Empty => L.T("arena.matches.empty");
        public static string Hint => L.T("arena.matches.hint");
        public static string Refresh => L.T("arena.matches.refresh");
        public const string LevelKey = "arena.matches.level";

        /// <summary>Bề rộng nội dung <c>e = sqau.a(480, "draw-bg-dlg-white")</c> [Code]; tấm nền danh sách trên ảnh rộng 479 [Đo ảnh].</summary>
        public const float Width = 480;
        /// <summary>Màn dọc (<c>sqo.g</c>): <c>sqau.a(IZIFF)</c> 0x2a1dc54 = <c>min(e, sqo.h − (int)trái − (int)phải)</c> của NinePatch
        /// <c>draw-bg-dlg-white</c> (20, 20), <c>sqo.h</c> = cạnh ngắn stage (500) → 460 [Code, giả lập 05/12]; màn ngang giữ 480.</summary>
        public static float WidthFor(bool portrait, float stageW) =>
            portrait ? UnityEngine.Mathf.Min(Width, stageW - HudFrameSpec.Dialog.FrameSlice.x - HudFrameSpec.Dialog.FrameSlice.y) : Width;
        /// <summary>Cao ô danh sách <c>f</c>: 520 màn dọc (<c>sqo.g</c>), 330 khi <c>sqo.d()</c>, 380 còn lại [Code]. Ảnh DT1 (máy 2400 × 1080)
        /// đo 328: nhánh 330. Điều kiện của <c>sqo.d()</c> chưa giải [Chưa đo]; màn ngang dùng 330 như ảnh.</summary>
        public const float ListH = 330, ListHPortrait = 520;
        /// <summary>Ô danh sách padTop 10; chân padTop 6, cao 44 [Code]; hàng trống 12 của <c>sqbb</c>.</summary>
        public const float ListTop = 10, FooterTop = 6, FooterH = 44, Spacer = HudDuelSpec.FrameSpacer;
        /// <summary>Tấm nền danh sách (ScrollPane style <c>sqe.R</c>) phủ cả ô <c>e × f</c> [Đo ảnh: 479 × 328].</summary>
        public const float PanelInset = 0;
        /// <summary>Dòng cao 46, cách 4 (<c>sqbn.a(46, 4)</c>) [Code]; rộng 420, căn giữa tấm nền, dòng đầu cách mép trên 13 [Đo ảnh];
        /// <c>h = e − 28</c> = 452 [Code] chưa rõ dùng vào đâu.</summary>
        public const float RowH = 46, RowGap = 4, RowW = 420, RowTop = 13;
        /// <summary>Chữ "Chạm một trận để xem" padLeft 8; nút "Làm mới" (<c>sqe.s</c>) 130 × 40 padRight 8 [Code].</summary>
        public const float HintLeft = 8, ButtonW = 130, ButtonH = 40, ButtonRight = 8, HintFont = 16, ButtonFont = 16;
        /// <summary>Trống: chữ (Label <c>default</c>, xám 0.45, giữa) trên ảnh <c>ld_list_empty</c> 160 × 96, padBottom 16 [Code].</summary>
        public const string EmptyArt = "unclassified/ld_list_empty";
        public const float EmptyW = 160, EmptyH = 96, EmptyGap = 16, EmptyFont = 16, EmptyGray = 0.45f;

        /// <summary>Phần trong một dòng (x tính từ mép trái dòng) [Đo ảnh]; ảnh và cỡ ảnh từ <c>sqm.a4</c> [Code].</summary>
        public static class Row
        {
            /// <summary>Khiên <c>ld_kind_free</c> 24 × 24 ở x 8 (ảnh: 9).</summary>
            public const string Kind = "unclassified/ld_kind_free";
            public const float KindX = 8, KindSize = 24;

            /// <summary>
            /// Khiên theo loại trận (<c>com.g.m.sqm.b(sqe)</c> → <c>com.mh.u.sqj.a(sqe)</c> 1.2.0, giả lập; docs/app/hud-windows.md#tab-đấu):
            /// khiêu chiến tự do <c>ld_kind_free</c>, xếp hạng bậc 1–4 <c>ld_rank_N</c> (cùng khiên với tab "Đấu"), xếp hạng bậc lạ không vẽ (null).
            /// Chỗ vẽ giữ x 8 của khiên tự do (chỗ của <c>sqm.a4</c> chưa giả lập).
            /// </summary>
            public static string KindOf(bool ranked, ArenaBracket bracket) =>
                !ranked ? Kind : ArenaRankedSpec.BracketOf((int)bracket) == ArenaBracket.None ? null : HudQuestSpec.Arena.ShieldPrefix + (int)bracket;
            /// <summary>Tên (<c>chelthm16</c>, đậm 16) trên, "cấp N" (<c>regular14</c>, màu 4a5470) dưới; bên A ở x 36, bên B ở x 168, rộng
            /// tối đa 100 (tên dài cắt "..." như ảnh).</summary>
            public const float AX = 36, BX = 168, NameW = 100, NameFont = 16, NameY = 6, LevelFont = 14, LevelY = 23, LineH = 18;
            public const uint LevelInk = 0x4A5470;
            /// <summary>Kiếm chéo <c>ic_action_challenge</c> 28 × 28 ở x 138 (ảnh: hình thấy từ 142).</summary>
            public const string Versus = "ui/ic_action_challenge";
            public const float VersusX = 138, VersusSize = 28;
            /// <summary>Mắt <c>ld_mark_view</c> 20 × 20 ở x 298, số người xem sau 3; đồng hồ cát <c>ld_mark_time</c> ở x 347, giờ đã đánh
            /// "mm:ss" sau 3. Cỡ chữ đo 16 trên ảnh (<c>sqm.a4</c> nạp <c>regular14</c>) [Chưa đo đủ].</summary>
            public const string View = "unclassified/ld_mark_view", Time = "unclassified/ld_mark_time", NoSkills = "unclassified/ld_mark_noskill";
            public const float MarkSize = 20, ViewX = 298, TimeX = 347, MarkGap = 3, CountFont = 16, CountW = 26;
            /// <summary>Dấu "Không dùng kỹ năng" (<c>sqe.l</c>) đặt cạnh khiên, dưới bên phải [Chưa đo: ảnh DT1 không có trận nào bật cờ].</summary>
            public const float NoSkillsX = 20, NoSkillsY = 26, NoSkillsSize = 16;
        }
    }
}
