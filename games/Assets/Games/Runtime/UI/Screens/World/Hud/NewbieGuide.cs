using Spec = Games.UI.Specs.NewbieGuideSpec;

namespace Games.UI.Screens
{
    /// <summary>Bước hướng dẫn (enum <c>com.g.u.sqg</c>): nhiệm vụ 1 và các bước cộng tiềm năng, dùng điểm kỹ năng của nhiệm vụ 3. docs/app/newbie-guide.md</summary>
    public enum GuideStep
    {
        None,
        /// <summary>Đã làm điều kiện của bước: ẩn lớp phủ, nhớ bước vào <see cref="GuideFacts.Reported"/>.</summary>
        Complete,
        Welcome,
        IntroControls,
        IntroQuest,
        IntroMenu,
        FunctionButton,
        GuideTile,
        HudGauge,
        TabStats,
        TabSkills,
        /// <summary>Nhiệm vụ 3 bước 2: Bản thân mở ở thẻ khác thẻ Chỉ số.</summary>
        PotentialTab,
        /// <summary>Nút "+" của chỉ số chính.</summary>
        PotentialPlus,
        /// <summary>Bảng cộng điểm mở đúng chỉ số chính: nút "Cộng +1".</summary>
        PotentialAddOne,
        /// <summary>Bảng cộng điểm mở chỉ số khác: nút đóng.</summary>
        PotentialWrongStat,
        /// <summary>Nhiệm vụ 3 bước 3 mà bảng cộng điểm còn mở: nút đóng.</summary>
        PotentialClose,
        SkillTab,
        /// <summary>Thẻ Kỹ năng, chưa chọn kỹ năng đầu (ô 0 của cây).</summary>
        SkillFirst,
        /// <summary>Đã chọn kỹ năng đầu: nút "Nâng cấp".</summary>
        SkillUpgrade,
    }

    /// <summary>Trạng thái <c>sqf</c> mà <c>sqa.a(sqk)</c> điền mỗi khung hình (các trường của nhiệm vụ 1).</summary>
    public struct GuideFacts
    {
        /// <summary><c>a</c>: <c>sqa.u</c>, bật khi nhận nhiệm vụ hiện tại từ server.</summary>
        public bool Enabled;
        /// <summary><c>b</c>, <c>c</c>: nhiệm vụ chính và bước hiện tại.</summary>
        public int Quest, Step;
        /// <summary><c>sqa.v</c>: bitmask các bước đã xong trên máy (<c>d</c> = bit của bước hiện tại).</summary>
        public int Reported;
        /// <summary><c>e</c>: đang ở màn chơi và HUD đang hiện.</summary>
        public bool HudVisible;
        /// <summary><c>f</c>: <c>sqa.w</c>, đã hiện lời chào.</summary>
        public bool Welcomed;
        /// <summary><c>g</c>: <c>sqa.x</c>, số lần bấm Tiếp tục.</summary>
        public int Intro;
        /// <summary><c>h</c>: bảng Menu đang mở.</summary>
        public bool MenuOpen;
        /// <summary><c>i</c>: bảng Cẩm nang đang mở.</summary>
        public bool GuideOpen;
        /// <summary><c>j</c>: bảng Bản thân đang mở.</summary>
        public bool SelfOpen;
        /// <summary><c>k</c>: thẻ đang chọn của Bản thân, −1 khi đóng.</summary>
        public int Tab;
        /// <summary><c>l</c>: điểm tiềm năng còn (<c>sqcd.Q</c>).</summary>
        public int Potential;
        /// <summary><c>m</c>: chỉ số chính của hệ (<c>sqax.a(sqcd.h)</c> = <see cref="Games.Core.Auth.AttributeRules.Main"/>), −1 khi không có.</summary>
        public int MainStat;
        /// <summary><c>n</c>: bảng "Cộng điểm tiềm năng" đang mở; <c>o</c>: chỉ số của bảng (−1 không có).</summary>
        public bool AddPointOpen;
        public int AddPointStat;
        /// <summary><c>p</c>: kỹ năng đầu của cây học hay nâng được ngay (<c>sqoo.a(cây, đã học, 0, cấp, điểm) == 0</c>).</summary>
        public bool FirstSkillReady;
        /// <summary><c>q</c>: ô đang chọn của cây kỹ năng (<c>sqip.h()</c>), −1 khi chưa chọn.</summary>
        public int SkillPick;
    }

    public static class NewbieGuide
    {
        public const int StatsTab = 1, SkillsTab = 2;

        /// <summary>
        /// <c>sqe.a(sqf)</c> 0x3781e44 cho nhiệm vụ 1 (giả lập toàn bộ không gian trạng thái, captures/evidence-newbie-guide/report.md).
        /// Nhiệm vụ 3: <see cref="PickQuest3"/>. Nhiệm vụ khác: <see cref="GuideStep.None"/>.
        /// </summary>
        public static GuideStep Pick(in GuideFacts f)
        {
            if (f.Enabled && f.Quest == Spec.Quest3) return PickQuest3(f);
            if (!f.Enabled || f.Quest != Spec.Quest || f.Step < 0 || f.Step >= Spec.Steps) return GuideStep.None;
            if ((f.Reported & (1 << f.Step)) != 0) return GuideStep.None;
            if (!f.HudVisible) return GuideStep.None;
            if (Done(f)) return GuideStep.Complete;
            switch (f.Step)
            {
                case 0:
                    if (!f.Welcomed) return GuideStep.Welcome;
                    return f.Intro switch
                    {
                        0 => GuideStep.IntroControls,
                        1 => GuideStep.IntroQuest,
                        2 => GuideStep.IntroMenu,
                        _ => f.MenuOpen ? GuideStep.GuideTile : GuideStep.FunctionButton,
                    };
                case 1:
                    return GuideStep.HudGauge;
                case 2:
                    return f.SelfOpen ? GuideStep.TabStats : GuideStep.HudGauge;
                default:
                    return f.SelfOpen ? GuideStep.TabSkills : GuideStep.HudGauge;
            }
        }

        /// <summary>
        /// Nhánh nhiệm vụ 3 của <c>sqe.a(sqf)</c> (giả lập mọi nhánh, captures/evidence-newbie-guide/quest3.md). Không bao giờ ra
        /// <see cref="GuideStep.Complete"/> (không gửi gì, không dùng <see cref="GuideFacts.Reported"/>): hướng dẫn tắt khi hết điểm tiềm
        /// năng (bước 2) hay kỹ năng đầu hết nâng được (bước 3), hoặc khi server chuyển bước.
        /// </summary>
        static GuideStep PickQuest3(in GuideFacts f)
        {
            if (!f.HudVisible) return GuideStep.None;
            if (f.Step == Spec.PotentialStep)
            {
                if (f.Potential <= 0 || f.MainStat < 0) return GuideStep.None;
                if (f.AddPointOpen) return f.AddPointStat == f.MainStat ? GuideStep.PotentialAddOne : GuideStep.PotentialWrongStat;
                if (!f.SelfOpen) return GuideStep.HudGauge;
                return f.Tab == StatsTab ? GuideStep.PotentialPlus : GuideStep.PotentialTab;
            }
            if (f.Step == Spec.SkillStep)
            {
                if (!f.FirstSkillReady) return GuideStep.None;
                if (f.AddPointOpen) return GuideStep.PotentialClose;
                if (!f.SelfOpen) return GuideStep.HudGauge;
                if (f.Tab != SkillsTab) return GuideStep.SkillTab;
                return f.SkillPick == 0 ? GuideStep.SkillUpgrade : GuideStep.SkillFirst;
            }
            return GuideStep.None;
        }

        /// <summary><c>sqe.c</c> 0x37880ac: bước 0 Cẩm nang mở, 1 Bản thân mở, 2 thẻ Chỉ số, 3 thẻ Kỹ năng.</summary>
        public static bool Done(in GuideFacts f) => f.Step switch
        {
            0 => f.GuideOpen,
            1 => f.SelfOpen,
            2 => f.SelfOpen && f.Tab == StatsTab,
            3 => f.SelfOpen && f.Tab == SkillsTab,
            _ => false,
        };

        /// <summary>Chế độ lớp phủ: 1 = hộp có nút Tiếp tục (ba màn giới thiệu, <c>sqa.a13</c>), 0 = chạm vào chỗ sáng (<c>sqa.a15</c>).</summary>
        public static int Mode(GuideStep s) => s == GuideStep.IntroControls || s == GuideStep.IntroQuest || s == GuideStep.IntroMenu ? 1 : 0;

        /// <summary>Chữ của bước; <paramref name="mainStat"/> là <see cref="GuideFacts.MainStat"/> cho các bước cộng tiềm năng.</summary>
        public static string Text(GuideStep s, int mainStat = -1) => s switch
        {
            GuideStep.PotentialTab => Spec.PotentialTab,
            GuideStep.PotentialPlus => Spec.PotentialPlus(StatName(mainStat)),
            GuideStep.PotentialAddOne => Spec.PotentialAddOne(StatName(mainStat)),
            GuideStep.PotentialWrongStat => Spec.PotentialWrongStat(StatName(mainStat)),
            GuideStep.PotentialClose => Spec.PotentialClose,
            GuideStep.SkillTab => Spec.SkillTab,
            GuideStep.SkillFirst => Spec.SkillFirst,
            GuideStep.SkillUpgrade => Spec.SkillUpgrade,
            GuideStep.IntroControls => Spec.Intro[0],
            GuideStep.IntroQuest => Spec.Intro[1],
            GuideStep.IntroMenu => Spec.Intro[2],
            GuideStep.FunctionButton => Spec.FunctionButton,
            GuideStep.GuideTile => Spec.GuideTile,
            GuideStep.HudGauge => Spec.HudGauge,
            GuideStep.TabStats => Spec.TabStats,
            GuideStep.TabSkills => Spec.TabSkills,
            _ => "",
        };

        // sqax.a[]; sqa.a/b/c(−1) cho chuỗi tên rỗng.
        static string StatName(int stat) =>
            stat >= 0 && stat < Games.Core.Specs.AttributeSpec.Names.Length ? Games.Core.Specs.AttributeSpec.Names[stat] : "";

        /// <summary>Đối số side của <c>sqa.a15</c>: chỉ bước Nâng cấp là 1 (0x375c4d4); a14 và các bước khác 0.</summary>
        public static int Side(GuideStep s) => s == GuideStep.SkillUpgrade ? Spec.SideAbove : Spec.SideBelow;

        /// <summary>
        /// Chỗ đặt hộp chữ (<c>sqh.a</c> 0x378ff7c) với <paramref name="target"/> chưa nới (y xuống): giữa theo x, lề 10; thử dưới đích cách 20,
        /// không vừa thì lên trên; rồi kẹp trong màn. Ảnh t02 (hộp dưới bảng nhiệm vụ dù trên còn chỗ) cho thấy tọa độ của hàm này là y xuống.
        /// <paramref name="side"/> 1 (<see cref="Spec.SideAbove"/>): thử trên đích trước rồi mới xuống dưới.
        /// </summary>
        public static (float x, float y) PlaceBox(float tx, float ty, float tw, float th, float bw, float bh, float stageW, float stageH, int side = Spec.SideBelow)
        {
            float cx = tx + tw / 2;
            float x = Clamp(cx - bw / 2, Spec.BoxMargin, stageW - bw - Spec.BoxMargin);
            float below = ty + th + Spec.BoxGap, above = ty - Spec.BoxGap - bh;
            float y;
            if (side == Spec.SideAbove) y = above < Spec.BoxMargin ? below : above;
            else y = below + bh > stageH - Spec.BoxMargin ? above : below;
            y = Clamp(y, Spec.BoxMargin, stageH - bh - Spec.BoxMargin);
            return (x, y);
        }

        /// <summary>Chiều cao hộp: 20 + 20n (chạm) hay 72 + 20n (có nút Tiếp tục), n = số dòng chữ.</summary>
        public static float BoxHeight(int mode, int lines) => (mode == 1 ? Spec.BoxPadContinue : Spec.BoxPadTap) + Spec.LineH * lines;

        public static float BoxWidth(float stageW) => System.Math.Min(Spec.BoxMaxW, stageW * Spec.BoxShare);

        /// <summary>Khung bàn tay: <c>(int)(x / 0,1) % 6</c>, x = giây từ lúc hiện.</summary>
        public static int HandFrame(float seconds) => seconds <= 0 ? 0 : (int)(seconds / Spec.HandFrameSeconds) % Spec.HandFrames;

        // sqh.a(FFF) 0x37922d4.
        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
