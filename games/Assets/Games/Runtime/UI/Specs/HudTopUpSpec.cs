using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#nạp-lượng-comggsqag
    public static class HudTopUpSpec
    {
        public static readonly Rect FrameBox = new Rect(34, 42, 1000, 454);
        public static readonly Rect PlateBox = new Rect(372, 4, 331, 88.3f);
        public const float TitleSize = 19;
        public static readonly Rect Title = new Rect(0, 17, 331, 34);
        public static readonly Rect CloseBox = new Rect(1011, 28, 36, 36);

        public static readonly Rect HaveLabelBox = new Rect(58, 82, 175, 26.5f);
        public static readonly Rect HaveText = new Rect(58 + 88 - 100, 88, 200, 20);
        public static readonly Rect HaveValue = new Rect(58 + 190, 87, 200, 22);
        public const float HaveIconX = 248, HaveIconGap = 3, HaveIconY = 89.5f;
        public const float GoldW = 26, GoldH = 16;
        public static readonly Rect Note = new Rect(510, 85, 500, 26);

        public const float TroughX = 60, TroughY = 126, TroughW = 948, TroughH = 349;
        public const float ClosedH = 24;

        public const int SlotX = 58 + 18, SlotStep = 154, SlotY = 78 + 48, SlotW = 146, SlotH = 332;

        // docs/app/hud-windows.md#nạp-lượng-comggsqag
        public static class Card
        {
            public const float InsetX = 1.8f, InsetY = 11.5f, ShrinkW = 4.3f, ShrinkH = 3;
            public const string Normal = "unclassified/iap_card", Hot = "unclassified/iap_card_hot", Off = "unclassified/iap_card_off";
            public static readonly Vector4 Slice = new Vector4(24, 24, 44, 34);
            public const float TitleY = 27, TitleH = 18;
            public const string PilePrefix = "unclassified/iap_pile_";
            public const int PileCount = 6;
            public const float PilePad = 8, PileW = 136, PileH = 116f, PileCenterY = 98.5f;
            public const float AmountY = 189, AmountW = 200, AmountH = 22, AmountGap = 2, AmountIconY = 192;
            public const string Bonus = "unclassified/iap_bonus";
            public const float BonusPad = 12, BonusMaxW = 104, BonusY = 212, BonusH = 26;
            public const float PriceMaxW = 122, PricePad = 18, PriceY = 270.5f, PriceH = 43;
            public const float PriceTextY = 294, PriceTextH = 20;
            public const string Ribbon = "unclassified/iap_ribbon";
            public static readonly Rect RibbonBox = new Rect(-6, -6, 66, 22.5f);
            public static readonly Rect RibbonText = new Rect(0, 0, 66, 22.5f);
        }

        /// <summary>Khi dọc: <c>sqag.a(FF)</c> 0x3024ddc → <c>sqf.a(FF)</c> → <c>sqf.d(FF)</c> 0x2f0e1a0 giả lập với <c>sqo.g</c>: khung
        /// (6, 42, W − 12, H − 48) co về nội dung + 64 rồi đặt giữa; tấm 340 ở đỉnh − 38, nút đóng 44 ở (phải − 40, đỉnh − 18)
        /// (<c>sqf.c(Batch)</c> 0x2f2062c); cuộn (22, đỉnh + 44, W − 44, khung − 64). Nội dung <c>com.g.g.sqai(w, h, n, true, false)</c>
        /// (dexdump <c>&lt;init&gt;</c>): đầu 78, 3 cột rộng min(150, (w − 32)/3), cách clamp((w − 20 − 3r)/2, 6, 24), cao
        /// clamp((h − 102 − 6(hàng − 1))/hàng, 272, 316); ô (u + cột·(r + t), 88 + hàng·(s + 6)) (<c>sqai.a(I)</c> 0x302b4fc,
        /// <c>b(I)</c> 0x302c258). Đầu: "Số dư:" (0, 4) rộng 108, số ở x 118, ghi chú giữa ở y 58 (<c>sqag.a(Batch,String,Z)</c>
        /// 0x300af90). Thẻ: số Lượng ở <c>sqai.a(F)</c> 0x302dcd8, nút giá ở h − <c>b(F)</c> − <c>c(F)</c> (16, 44).</summary>
        public static class Portrait
        {
            public const float FrameX = 6, FrameTrim = 12, AvailTop = 42, AvailTrim = 48, Chrome = 64;
            public const float PlateMax = 340, PlateTrim = 132, PlateRise = 38, PlateH = 80;
            public const float CloseInset = 40, CloseRise = 18, CloseSize = 44;
            public const float ScrollX = 22, ScrollTrim = 44, ScrollDy = 44;
            public const float Head = 78, CardTop = 10, Columns = 3, MaxCard = 150, MinGap = 6, MaxGap = 24, RowGap = 6, MinCardH = 272, MaxCardH = 316;
            public static string Have => L.T("topup.balance");
            public static readonly Rect HaveLabel = new Rect(0, 4, 108, 26.5f);
            public const float HaveValueX = 118, NoteMid = 58;
            public const float TroughInset = 2;

            /// <summary>Tâm số Lượng trong thẻ cao h: <c>sqai.a(F)</c> 0x302dcd8 giả lập 200…400 (272 → 167,9, 316 → 184,84, 332 → 190,28).</summary>
            public static float AmountMid(float h) => h > 290 ? 0.34f * h + 77.4f : 0.45f * h + 45.5f;
            /// <summary>Lề đáy và chiều cao nút giá: <c>sqai.b(F)</c> 0x302de64 (16, 13 khi h ≤ 282), <c>c(F)</c> 0x302dfc8 (44, 40 khi h ≤ 290).</summary>
            public static float PriceBottom(float h) => h > 282 ? 16 : 13;
            public static float PriceH(float h) => h > 290 ? 44 : 40;
            public static float PriceTop(float h) => h - PriceBottom(h) - PriceH(h);

            public static float CardW(float w) => Mathf.Min(MaxCard, (w - 20 - 12) / Columns);
            public static float Gap(float w) => Mathf.Clamp((w - 20 - CardW(w) * Columns) / 2, MinGap, MaxGap);
            public static int Rows(int n) => (Mathf.Max(1, n) + 2) / 3;
            public static float CardH(float h, int n) => Mathf.Clamp((h - 4 - Head - 20 - (Rows(n) - 1) * RowGap) / Rows(n), MinCardH, MaxCardH);
            public static float ContentH(float h, int n) => Head + Rows(n) * CardH(h, n) + (Rows(n) - 1) * RowGap + 20 + 4;
            public static float Left(float w) => (w - CardW(w) * Columns - Gap(w) * 2) / 2;
            public static Vector2 Slot(int i, float w, float h, int n) =>
                new Vector2(Left(w) + (i % 3) * (CardW(w) + Gap(w)), Head + CardTop + (i / 3) * (CardH(h, n) + RowGap));

            /// <summary>Khung (x, đỉnh, rộng, cao) trên stage dọc.</summary>
            public static Rect Frame(float stageW, float stageH, int packs)
            {
                float avail = stageH - AvailTrim;
                float h = Mathf.Min(avail, ContentH(avail - Chrome, packs) + Chrome);
                return new Rect(FrameX, AvailTop + (avail - h) / 2, stageW - FrameTrim, h);
            }

            public static Rect Scroll(Rect frame) => new Rect(ScrollX, frame.y + ScrollDy, frame.width + FrameTrim - ScrollTrim, frame.height - Chrome);
            public static Rect Plate(Rect frame)
            {
                float w = Mathf.Min(PlateMax, frame.width + FrameTrim - PlateTrim);
                return new Rect(frame.x + (frame.width - w) / 2, frame.y - PlateRise, w, PlateH);
            }
            public static Rect Close(Rect frame) => new Rect(frame.xMax - CloseInset, frame.y - CloseRise, CloseSize, CloseSize);
        }
    }
}
