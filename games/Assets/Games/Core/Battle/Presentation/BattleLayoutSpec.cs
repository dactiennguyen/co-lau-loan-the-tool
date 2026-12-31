using System.Collections.Generic;

namespace Games.Core.Battle.Presentation
{
    // docs/app/battle-screen.md#bàn-cờ
    public static class BattleLayoutSpec
    {
        public const int BoardScaleMin = 50, BoardScaleMax = 300, BoardScaleDefault = 100;
        public const int CellAt100Max = 56;
        public const int LandscapeTrim = 109;
        public const float MaxCellTrimH = 31.24f;
        public const int MaxCellTrimW = 458;
        public const float TopFitTrim = 92.62f;
        public const int TopFitBase = 81;
        public const float TopTrim = 23.24f, TopBase = 11.62f;
        public const int CharacterScaleDefault = 100, CharacterScaleMin = 50, CharacterScaleMax = 200;
        public const int NoticeScaleMin = 25, NoticeScaleMax = 100;

        // docs/app/battle-screen.md#khung-và-ô-bàn
        public static class Frame
        {
            public const float Pad = 11.62f, RatioMin = 0.75f, RatioMax = 1.5f;
            public const int Slice = 21;
            public const int EvenAlpha = 128, OddAlpha = 179;
            /// <summary>Trận trong tháp (game-server/docs/rules/trials.md): phòng nhiều màu, thảm và cột nằm ngay dưới bàn, nên ô phải đục hơn.</summary>
            public const int TowerEvenAlpha = 205, TowerOddAlpha = 230;
        }

        // docs/app/battle-screen.md#hai-bên-chân-dung-tên-thanh
        public static class Side
        {
            public const int LeftGap = 221, RightGap = 14;
            public const int Raise = 16, MinTop = 48;
            public const int Width = 207;
            public const int PanelTop = 24;
            public const int PanelHeight = 60;
            public const int TroughX = 12, TroughY = 29, TroughW = 183, TroughH = 18;
            public const int HpX = 15, HpY = 32, HpW = 177, HpH = 12, HpMinW = 12;
            public const int HpBonusTop = 4;
            public const int BarW = 183, BarH = 14, FillW = 179, FillH = 10, FillInset = 2;
            public const int ManaY = 49, PowerY = 65;
            public const int BadgeLeftX = 32, BadgeRightX = 175, LineY = 13;
            public const int BadgeW = 64, BadgeH = 26;
            public const int NameLeftX = 68, NameRightX = 4, NameW = 135;
            public const float FlipCenter = 103.5f;
            // docs/app/battle-screen.md#chữ-máu-khung-bên
            public const int HpTextX = 103, HpTextMid = 37, HpTextW = 160, HpTextH = 20;
            // Icon hệ trước tên (chỉ có ở remake, docs/app/battle-screen.md#icon-hệ-trước-tên-remake): ô elementsicon hệ >> 1 như hộp VS
            // (sqds.c), cùng cỡ và khoảng cách với icon trong hộp VS, sát huy hiệu cấp ở cả hai bên.
            public const int ElementIconSize = BattleVsSpec.IconSize, ElementIconGap = BattleVsSpec.IconGap, ElementCellShift = 1;
        }

        // docs/app/battle-screen.md#hai-bên-chân-dung-tên-thanh
        public static class Spots
        {
            public const int Arena = 360;
            public static readonly IReadOnlyList<int> X = new int[] { 0, -30, -50, 370, 400, 410 };
            public const int PhoneY = 350, DesktopY = 395;
            public const int RightGap = 52;
            public const int TierLeft = -60, TierRight = 32;
            public const int Tier = 2;
        }

        // docs/app/battle-screen.md#đồng-hồ-lượt
        public static class Clock
        {
            public const float Drop = 2f, Half = 39.5f;
            public const int Aside = 92, HalfW = 39;
            // Chỉ có ở remake: hình đồng hồ bấm giờ rộng và cao hơn đĩa gốc (nửa rộng 46 so với 39, đỉnh cao hơn tâm vòng 56), nên khi
            // đứng cạnh bàn cờ đồng hồ lùi thêm sang trái cho khỏi đè viền bàn và hạ xuống cho quai trên đỉnh khỏi chạm khung bên trái.
            public const int ArtShift = 14, ArtDrop = 8;
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public static class Buttons
        {
            public const int Left = 8, Size = 52;
            public static readonly IReadOnlyList<int> Bottom = new int[] { 248, 172, 96 };
            /// <summary>Cột bốn nút của trận đánh quái: nút Đánh hộ trên cùng rồi ba nút gốc, cùng bước 76. Nút đầu dưới khung máu, chữ nút
            /// cuối trên dòng FPS ở góc dưới trái.</summary>
            public static readonly IReadOnlyList<int> BottomWithAssist = new int[] { 272, 196, 120, 44 };
            public const int LabelLift = 2, LabelX = 26;
            public const int Small = 44, ChatRight = 105, Pitch = 48;
        }

        // docs/app/battle-screen.md#biển-báo-lượt-commhosqd
        public static class Banner
        {
            public const float Cell = 52f, Min = 0.6f, Max = 1.3f;
            public const float BandAlpha = 0.45f, BandHeight = 1.6f, BandEdge = 0.09f;
            public const int BandEdgeMin = 2, BandStep = 2;
            public const float ShiftMin = 0.8f;
        }

        // docs/app/battle-ui.md#bong-bóng-chat-commhsqch
        public static class Bubble
        {
            public const int Life = 100;
            public const int WrapTrim = 12, Pad = 12, LineH = 20;
            public const int Outside = 50, Margin = 4;
            public const int TailMine = 56, TailTheirs = -64, TailLift = 3;
            public const int TextX = 6, TextY = 4;
        }

        // docs/app/battle-ui.md#chat-trong-trận-comgesqbq
        public static class ChatBox
        {
            public const int Min = 100, Max = 600, Trim = 60, Bottom = 30;
            // Dọc: sqbq.c() = sqag.a(sqo.g, 30) (0x29c21e4 → 0x36a2158) = max(30, 60 + R), R = max(0, round(H·60/889) − 60) (giả lập 04/12: H 1068 → 72).
            public const int PortraitBottom = 60;
        }

        // docs/app/battle-ui.md#cài-đặt-trận-comgesqeu
        public const int SliderRound = 5;

        // docs/app/battle-screen.md#banner-thắngthua
        public const int BannerRaise = 15;
    }
}
