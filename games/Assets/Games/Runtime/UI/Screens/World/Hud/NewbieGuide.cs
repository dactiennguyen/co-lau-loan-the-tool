using Spec = Games.UI.Specs.NewbieGuideSpec;

namespace Games.UI.Screens
{
    /// <summary>Bước hướng dẫn (enum <c>com.g.u.sqg</c>, phần của nhiệm vụ 1). Bước của nhiệm vụ 3 còn mở: docs/app/newbie-guide.md.</summary>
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
    }

    public static class NewbieGuide
    {
        public const int StatsTab = 1, SkillsTab = 2;

        /// <summary>
        /// <c>sqe.a(sqf)</c> 0x3781e44 cho nhiệm vụ 1 (giả lập toàn bộ không gian trạng thái, captures/evidence-newbie-guide/report.md).
        /// Nhiệm vụ khác: <see cref="GuideStep.None"/> (nhiệm vụ 3 còn mở).
        /// </summary>
        public static GuideStep Pick(in GuideFacts f)
        {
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

        public static string Text(GuideStep s) => s switch
        {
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

        /// <summary>
        /// Chỗ đặt hộp chữ (<c>sqh.a</c> 0x378ff7c) với <paramref name="target"/> chưa nới (y xuống): giữa theo x, lề 10; thử dưới đích cách 20,
        /// không vừa thì lên trên; rồi kẹp trong màn. Ảnh t02 (hộp dưới bảng nhiệm vụ dù trên còn chỗ) cho thấy tọa độ của hàm này là y xuống.
        /// </summary>
        public static (float x, float y) PlaceBox(float tx, float ty, float tw, float th, float bw, float bh, float stageW, float stageH)
        {
            float cx = tx + tw / 2;
            float x = Clamp(cx - bw / 2, Spec.BoxMargin, stageW - bw - Spec.BoxMargin);
            float y = ty + th + Spec.BoxGap;
            if (y + bh > stageH - Spec.BoxMargin) y = ty - Spec.BoxGap - bh;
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
