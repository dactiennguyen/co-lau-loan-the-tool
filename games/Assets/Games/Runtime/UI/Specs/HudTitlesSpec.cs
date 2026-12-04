using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#sổ-danh-hiệu-comgrsqa
    public static class HudTitlesSpec
    {
        public const float Scale = 1068f / 1143f;
        public static readonly Rect Box = new Rect(207.4f, 4.8f, 700, 518);
        public static readonly float[] TabX = { 103.1f, 221, 361, 479 }, TabW = { 116, 138, 116, 116 };
        public const float TabY = 46, TabH = 32;
        public static readonly Rect List = new Rect(20, 86, 340, 400);
        public static readonly Rect Right = new Rect(0, 0, 700, 518);
        public static readonly Rect Empty = new Rect(0, 189, 340, 22);

        public const int RowTop = 20, RowStep = 66, RowBottomPad = 6, ListMinH = 400;
        public const float RowX = 30, RowW = 280, RowH = 60;
        public const float IconX = 6, IconY = 6, IconSize = 48;
        public static readonly Color LockedIcon = new Color(0.55f, 0.57f, 0.62f, 1);
        public static readonly Rect RowName = new Rect(66, 11, 206, 20);
        public static readonly Rect RowState = new Rect(66, 33, 206, 18);

        public static readonly Rect Detail = new Rect(372, 162, 308, 272);
        public const float ArtScale = 0.45f;
        public const float ArtX = 372, ArtY = 86, ArtW = 308, ArtH = 72;
        public const string ArtPrefix = "vfx/battle/";
        public static readonly Rect Name = new Rect(386, 176, 272, 22);
        public static readonly Rect State = new Rect(386, 204, 272, 18);
        public static readonly Rect Desc = new Rect(386, 227, 272, 200);
        public const float DescLineHeight = 20f;
        public const float WearX = 372, WearBoxW = 308, WearY = 442, WearW = 120, WearH = 40;
        public const long ExpireWarnDays = 7L;

        public static readonly Dictionary<int, Vector2> ArtSize = new Dictionary<int, Vector2>
        {
            {9260, new Vector2(262, 118)}, {9261, new Vector2(206, 106)}, {9262, new Vector2(300, 110)}, {9263, new Vector2(206, 130)},
            {9264, new Vector2(298, 160)}, {9265, new Vector2(280, 158)}, {9266, new Vector2(216, 154)}, {9267, new Vector2(270, 156)},
            {9268, new Vector2(338, 162)}, {9269, new Vector2(302, 164)}, {9270, new Vector2(288, 164)}, {9271, new Vector2(306, 156)},
            {9272, new Vector2(332, 184)}, {9273, new Vector2(316, 176)}, {9274, new Vector2(314, 172)}, {9275, new Vector2(314, 172)},
            {9276, new Vector2(268, 118)}, {9277, new Vector2(254, 116)}, {9278, new Vector2(226, 122)}, {9279, new Vector2(258, 120)},
            {9280, new Vector2(290, 120)}, {9281, new Vector2(248, 122)}, {9282, new Vector2(258, 120)}, {9283, new Vector2(246, 122)},
            {9284, new Vector2(280, 138)}, {9285, new Vector2(260, 136)}, {9286, new Vector2(256, 132)}, {9287, new Vector2(256, 134)},
            {9288, new Vector2(238, 150)}, {9289, new Vector2(244, 154)}, {9290, new Vector2(230, 134)}, {9291, new Vector2(192, 190)},
        };

        /// <summary>Khi dọc: hàm dựng Java <c>com.g.r.sqa</c> nhánh <c>sqo.g</c>; rộng nội dung <c>sqat.a(480, nền)</c> 0x28f5b14 →
        /// <c>sqat.a(IZIFF)</c> 0x28f637c = min(480, W − 20 − 20) (giả lập: 460 ở W 500). Hàng tab ScrollPane rộng nội dung cao 36, padTop 6;
        /// danh sách nội dung × 300, khung phải nội dung × 270 padTop 12 (hình 72, cuộn 270 − 128 padTop 4, nút 120 × 40 padTop 8);
        /// khung 44 + 36 + 6 + 300 + 12 + 270 + 12 + 20 = 700. Dòng <c>growX().height(60).padLeft(16).padRight(16).padBottom(6)</c>
        /// (<c>sqa.c</c> 0x34df088…0x34df580) trong nền cuộn lùi 14: rộng nội dung − 60.</summary>
        public static class Portrait
        {
            public const float Pad = 20, H = 700, MaxContent = 480;
            public const float TabY = 46, TabH = 32, TabGap = 2;
            public const float ListY = 86, ListH = 300, RightGap = 12, RightH = 270, ArtH = 72, DetailGap = 4, WearGap = 8;
            public const float RowInset = 60, NameTrim = 74;
            public const float TextInset = 14, NameDy = 14, StateDy = 42, DescDy = 65, DescBottom = 7;
            public static float ContentW(float stageW) => Mathf.Min(MaxContent, stageW - 2 * Pad);
            public static float W(float stageW) => ContentW(stageW) + 2 * Pad;
            public static Rect List(float cw) => new Rect(Pad, ListY, cw, ListH);
            public static Rect Art(float cw) => new Rect(Pad, ListY + ListH + RightGap, cw, ArtH);
            public static Rect Detail(float cw) => new Rect(Pad, Art(cw).yMax + DetailGap, cw, RightH - 128);
            public static float WearY(float cw) => Detail(cw).yMax + WearGap;
            public static Rect Empty(float cw) => new Rect(0, (ListH - 22) / 2, cw, 22);
            public static float RowW(float cw) => cw - RowInset;
        }
    }
}
