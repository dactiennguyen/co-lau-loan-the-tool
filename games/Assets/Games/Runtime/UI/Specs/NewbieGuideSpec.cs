using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Lớp hướng dẫn tân thủ của game gốc 1.2.0 (<c>com.g.u.sqa</c>/<c>sqe</c>/<c>sqk</c>): docs/app/newbie-guide.md.
    /// Đơn vị stage (1068 × 500), y xuống.
    /// </summary>
    public static class NewbieGuideSpec
    {
        /// <summary>Nhiệm vụ 1 (Nhiệm vụ tân thủ), bước 0–3, và nhiệm vụ 3 (Những Việc Đầu Tiên), bước 2 (cộng tiềm năng) và 3 (dùng
        /// điểm kỹ năng) (<c>sqe.a</c> 0x3781e44).</summary>
        public const int Quest = 1, Steps = 4;
        public const int Quest3 = 3, PotentialStep = 2, SkillStep = 3;

        // Chữ: chuỗi tĩnh của com.g.u.sqa (clinit) và các nhánh của sqa.a(sqk) 0x3749284. Lời chào gốc ghi "Cờ Lau Loạn Thế";
        // remake dùng tên "Anh Hùng Loạn Thế" (người dùng chọn 02/12).
        public const string Welcome = "Chào mừng bạn đến với thế giới của Anh Hùng Loạn Thế!";
        public const string WelcomeTitle = "Thông báo", WelcomeClose = "Đóng";
        public static readonly string[] Intro =
        {
            "Đây là khu vực điều khiển.\nDi chuyển nhân vật và tấn công.",
            "Tiếp theo là khu vực hiển thị nhiệm vụ hiện tại của bạn.",
            "Cuối cùng là khu vực menu.\nGồm menu chính và các phím chức năng.",
        };
        public const string FunctionButton = "Chạm vào nút \"Menu\"";
        public const string GuideTile = "Chọn \"Cẩm nang\" để mở bảng cẩm nang";
        public const string HudGauge = "Chạm vào khung nhân vật để mở bảng thông tin nhân vật";
        public const string TabStats = "Chọn \"Chỉ số\" để xem thông tin tiềm năng";
        public const string TabSkills = "Chọn \"Kỹ năng\" để xem thông tin kỹ năng";
        public const string Continue = "Tiếp tục";

        // Nhiệm vụ 3 (captures/evidence-newbie-guide/quest3.md): chữ các thẻ (sqa.a(sqg) 0x375d3d8), kỹ năng (sqa.e() 0x375d974, nhánh 18),
        // đóng bảng (cs[38], 0x37553ec). Ba chuỗi theo chỉ số chính m (clinit, tên sqax.a[]): n[m] (sqa.a(I) 0x3743a40) cho bước "+",
        // o[m] (sqa.b(I) 0x3744558) cho "Cộng +1", p[m] (sqa.c(I) 0x3744ee8) cho bước chọn nhầm chỉ số.
        public const string PotentialTab = "Chọn \"Chỉ số\" để cộng\nđiểm tiềm năng";
        public const string SkillTab = "Chọn \"Kỹ năng\" để dùng\nđiểm kỹ năng";
        public const string SkillFirst = "Chọn kỹ năng đầu tiên";
        public const string SkillUpgrade = "Bấm \"Nâng cấp\" để cộng\n1 điểm kỹ năng";
        public const string PotentialClose = "Đóng bảng cộng điểm để tiếp tục";
        public static string PotentialPlus(string stat) => "Bấm \"+\" để cộng điểm vào\n" + stat + ", chỉ số chính của hệ";
        public static string PotentialAddOne(string stat) => "Bấm \"Cộng +1\" để cộng 1 điểm\nvào " + stat;
        public static string PotentialWrongStat(string stat) => "Đóng bảng này để cộng vào\n" + stat + ", chỉ số chính của hệ";

        /// <summary>Vùng điều khiển <c>com.g.v.sqag</c>: hàm dựng <c>setBounds(0, 0, W, 150)</c> (y lên) = 150 đáy màn.</summary>
        public const float ControlsH = 150;
        /// <summary>Bảng nhiệm vụ <c>com.g.v.sqef</c>: <c>setSize(260, 106)</c>, <c>setPosition(0, H − 285)</c> (màn ngang) → đỉnh 179.
        /// Remake: lệch theo ảnh nền <c>Quest/Body/Backing</c> (x 26, đỉnh 179) để đi theo lúc bảng trượt.</summary>
        public const float QuestW = 260, QuestH = 106, QuestBackingX = 26;
        /// <summary>Cụm menu <c>com.g.v.sqfu</c>: <c>setBounds(W − 300, H − 150, 300, 150)</c>; <c>sqfu.a(Rect)</c> gộp thêm
        /// <c>D</c> và (hàng nhanh mở) <c>G</c>.</summary>
        public const float MenuAreaW = 300, MenuAreaH = 150;

        /// <summary>Màn dọc (Frida <c>P-map.tw.log</c>, 03/12, stage 500 × 1068): <c>v.sqef [0,179 240x106]</c> (rộng 240, ngang 260),
        /// <c>v.sqfu [200,10 300x150]</c> (đỉnh 10, ngang 0); vùng điều khiển <c>v.sqag [0,918 500x150]</c> vẫn là 150 đáy màn.</summary>
        public static class Portrait
        {
            public const float QuestW = 240, MenuAreaTop = 10;
        }

        // Lớp phủ sqk.draw 0x37a4524.
        public const float HolePad = 6;
        public static readonly Color Dim = new Color(0, 0, 0, 0.65f);
        public static readonly Color Frame = new Color(1, 0.85f, 0.1f, 1);
        public const float FrameThickness = 2;

        // Hộp chữ sqk.a12 0x37aacb8, chỗ đặt sqh.a 0x378ff7c.
        public const float BoxMaxW = 300, BoxShare = 0.7f, TextInset = 10, LineH = 20;
        public const float BoxPadTap = 20, BoxPadContinue = 72;
        public const float BoxGap = 20, BoxMargin = 10;
        /// <summary>Đối số <c>side</c> của <c>sqa.a15</c>: 0 hộp dưới đích trước (a14 và phần lớn các bước), 1 hộp trên trước (Nâng cấp, 0x375c4d4).</summary>
        public const int SideBelow = 0, SideAbove = 1;
        public const float TextSize = 16;

        // Nút Tiếp tục: com.g.c.sqa("Tiếp tục", chelthm16), 140 × 42, đáy cách đáy hộp 10.
        public const float ButtonW = 140, ButtonH = 42, ButtonBottom = 10;

        // Bàn tay: com.mh.r.sqh.o = "pointer" 48 × 288 (6 khung dọc), 0,1 s/khung, vẽ (cx − 17, cy − 28, 48, 48) y lên.
        public const string Hand = "unclassified/pointer";
        public const int HandFrames = 6;
        public const float HandFrameSeconds = 0.1f, HandSize = 48, HandDx = 17, HandDy = 28;
    }
}
