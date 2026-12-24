using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Battle.Presentation
{
    // docs/app/battle-screen.md#chữ-nổi-sát-thương-hồi-máu
    public static class BattleNumberSpec
    {
        public const int GlyphW = 22, GlyphH = 28, Columns = 13, Rows = 7;
        public const int Plus = 10, Minus = 11, Times = 12;
        public const int RowGreen = 0, RowPurple = 1, RowRed = 2, RowBlue = 3, RowOrange = 4, RowGold = 5, RowCream = 6;
        public static readonly IReadOnlyList<float> Advance = new float[] { 20.33f, 13.81f, 19.75f, 19.75f, 20.52f, 18.22f, 18.79f, 18.79f, 19.37f, 18.79f, 21.0f, 18.0f, 21.25f };
        public const int Life = 30;
        public const int Rise = 1;
        public const int FlagGreen = 1, FlagGold = 3;
        public const string Negative = "-", Positive = "+";
    }

    // docs/app/battle-screen.md#biển-báo-lượt-commhosqd
    public static class BattleBannerSpec
    {
        public const int None = 0, Mine = 1, Theirs = 2, Count = 3, NoMove = 4, Waiting = 5;
        public const int TurnTicks = 30, NoMoveTicks = 20, CountTicks = 40;
        public const float PopFrom = 1.4f, PopRange = 0.4f, PopCubic = 2.2f, PopSquare = 1.2f, PopMs = 240f;
        public const float FadeFromMs = 960f, FadeMs = 240f, Shift = 12f;
        public const float OtherFrom = 1.3f, OtherRange = 0.3f, OtherTicks = 6f;
        public const float FadeInTicks = 3f, FadeOutTicks = 6f;
        public const float BlinkBase = 0.85f, BlinkRange = 0.15f, BlinkTicks = 30f;
    }

    // docs/app/battle-screen.md#còn-n-lượt
    public static class BattleCountSpec
    {
        public const float ConW = 84f, ConH = 50f, LuotW = 91f, LuotH = 55f;
        public const float DigitScale = 1.638f, Gap = 8.6f, Baseline = 48.5f, LuotAscent = 44.25f, DigitAscent = 27f;
        public const float DigitOverlap = 1f, BandHeight = 1.5f;
    }

    // docs/app/battle-screen.md#đồng-hồ-lượt
    public static class BattleClockSpec
    {
        public const int PlateW = 78, PlateH = 79;
        public const float PlateHalfW = 39f, PlateHalfH = 39.5f;
        public const int RedBelow = 6;
        public const float Pulse = 0.08f, PulseMs = 250f;
        public const float DigitCenter = 38.79f;
        public const float CircleY = 46.7f, DigitDrop = -14f;
        // Hình đĩa của remake (đồng hồ bấm giờ) rộng và cao hơn đĩa gốc: hộp hình tính từ tâm vòng tròn; vòng và số giữ chỗ của game gốc.
        public const int ArtX = -46, ArtY = -56, ArtW = 92, ArtH = 90;
        public const int DigitCount = 10;
    }

    // docs/app/battle-screen.md#hạt-bay-sau-khi-ăn
    public static class BattleParticleSpec
    {
        public const int CrystalSheet = 9209, CrystalActionBase = 9;
        public const int Center = 3;
        public const int SwingBase = 20, SwingRandom = 40;
        public const int SwingStep = 14, SpeedRandom = 4;
        public const int HomeSpeed = 20, HomeSteps = 2;
        public const int SwordJitter = 10;
        public const int Stars = 20;
        public const float StarStep = 18f;
        public const int StarSheet = 9204;
        public const int StarStart = 3, StarGrow = 3, StarEndBase = 30, StarEndStep = 5;
        public const int ComboLife = 12;
        public const int ComboFirst = 2;
        public const int ComboKinds = 6;
        public const int ComboOddX = 6, ComboEvenX = 21, ComboOddY = 7, ComboEvenY = 21;
        public const int ComboLabelDrop = 3, ComboLabelRise = 1;

        // docs/app/battle-screen.md#chùm-6-hạt-commhsqld
        public static class Burst
        {
            public const int Count = 6, Delay = 4, StartJitter = 13, StepX = 30, StepY = 40, Phase = 13;
            public const int BarTrim = 2, FighterShrink = 2;
        }

        // docs/app/battle-screen.md#dùng-bình-trong-trận
        public static class Potion
        {
            /// <summary>Số chùm (<c>sqmx.b(II)</c>), mỗi chùm <see cref="Burst.Count"/> hạt, không chờ.</summary>
            public const int Sprays = 9, Delay = 0;
            /// <summary>Cột chỗ xuất phát bên phải thanh: hai đầu cách mép phải <see cref="EdgeX"/>, giữa <see cref="InnerX"/>.</summary>
            public const int EdgeX = 60, InnerX = 30;
            public const int Rise = 50, StepY = 12;
            public const string Sound = "ui_item_use";
        }
    }

    // docs/app/battle-screen.md#thanh-chạy-commhsqoy
    public static class BattleBarSpec
    {
        public const int Divisor = 6, SnapWithin = 5;
        public const int GrowSnapTenths = 3, Tenths = 10;
        public const int BlinkSet = 1;
        // docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ
        public const int TimeFull = 179, TimeMin = 1;
    }

    // docs/app/battle-screen.md#đủ-mana-thanh-mana-nháy
    public static class BattleCueSpec
    {
        /// <summary>Thanh mana chớp trắng 10 tick (0,4 s), mờ dần từ độ trắng <see cref="FlashAlpha"/>.</summary>
        public const int FlashTicks = 10;
        public const float FlashAlpha = 0.75f;
        /// <summary>Vừa đủ mana chưởng: phần xanh của thanh mana nháy sáng <see cref="Pulses"/> nhịp, mỗi nhịp 25 tick (1 s), trắng phủ lên tới
        /// <see cref="BlinkAlpha"/> giữa nhịp rồi về xanh; hết nhịp thì thôi.</summary>
        public const int PulseTicks = 25;
        public const int Pulses = 3;
        public const int BlinkTicks = Pulses * PulseTicks;
        public const float BlinkAlpha = 0.6f;
    }

    // docs/app/battle-transition.md#banner-thắngthua
    public static class BattleEndSpec
    {
        public static readonly IReadOnlyList<int> Intro = new int[] { 0, 0, 0, 2, 1, 2 };
        public const int Hold = 45;
        public const int HoldFrame = 2;
        public const int Frames = 3;
    }

    // docs/app/battle-transition.md#hộp-đối-đầu-commhsqdm
    public static class BattleVsSpec
    {
        public const int ShowAfter = 10;
        public const int PanelW = 300, PanelH = 100;
        public const int DialogH = 164;
        public const int Slide = 20, SlideStep = 8;
        public const int Hold = 20;
        public const int Timeout = 2000;
        public const int OpponentDrop = 128;
        public const int PortraitInset = 4, PortraitW = 58, PortraitH = 92, OpponentPortraitX = 238;
        public const int PortraitShift = 4;
        public const int MidSize = 20, MidDrop = 104;
        public const int DragonX = 39, DragonY = 0, DragonW = 68, DragonH = 48;
        public const int DragonInsetX = 9, DragonLift = 5;
        public const int NameFont = 18, LevelFont = 16, NameWidth = 100;
        public const int NameLine = 22, LevelLine = 20;
        public const int TextTop = 8, TextGap = 4, IconSize = 15, IconGap = 2;
        /// <summary>Hộp VS trận xếp hạng: tên đủ (ảnh DT5 <c>p45</c> "o0oBaoThano0o" không cắt), chỉ thu nhỏ chữ khi tràn mép tấm, cách mép
        /// <see cref="NameEdge"/>, không nhỏ hơn <see cref="NameFontMin"/> [Suy luận].</summary>
        public const int NameEdge = 8, NameFontMin = 10;
        /// <summary>
        /// Chữ của mỗi tấm dời vào giữa tấm thêm <see cref="TextShift"/> (khỏi ô hình). Quái to thu cho vừa <see cref="MobMaxW"/> ×
        /// <see cref="MobMaxH"/> (không phóng to quái nhỏ), giữa ô hình, và chỉ vẽ tới trước chữ (cách <see cref="ClipGap"/>): quái to không
        /// đè chữ. Phía mép ngoài tấm hình tràn được <see cref="ClipOut"/>, phía trên <see cref="ClipTop"/> (đầu, cánh), dưới chân quái
        /// <see cref="ClipFeet"/>; hình người dưới không quá mép tấm: vũ khí dài không thò sang tấm kia [project đặt].
        /// </summary>
        public const int TextShift = 16, MobMaxW = 86, MobMaxH = 100, ClipGap = 2, ClipTop = 24, ClipOut = 40, ClipFeet = 8;
        public static string Level => L.T("battle.vs.level");
        public static string Iq => L.T("battle.vs.iq");
        public static readonly IReadOnlyList<int> IqBelow = new int[] { 3, 7, 10 };
        public static readonly IReadOnlyList<string> IqNames = new TextList(
            "battle.vs.iq_name.sieu_ga", "battle.vs.iq_name.bom", "battle.vs.iq_name.ma_lanh");
        public const int IqFast = 11;
        public static string IqFastName => L.T("battle.vs.iq_fast");
        public static string IqTopName => L.T("battle.vs.iq_top");
    }

    // docs/app/battle-transition.md#lấp-lánh-giữa-commhsqeo
    public static class BattleSparkSpec
    {
        public const int Frames = 3, Size = 15;
        public const int LastFrame = 2;
        public const int Spread = 5;
        public static readonly IReadOnlyList<int> Dx = new int[] { 1, 0, -1, 0, 1, 1, -1, -1 };
        public static readonly IReadOnlyList<int> Dy = new int[] { 0, 1, 0, -1, 1, -1, 1, -1 };
    }
}
