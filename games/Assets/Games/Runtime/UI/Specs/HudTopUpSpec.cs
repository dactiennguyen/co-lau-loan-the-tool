using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#nạp-lượng-comggsqag
    public static class HudTopUpSpec
    {
        public const string Frame = "ui/gift_frame";
        public static readonly Vector4 FrameSlice = new Vector4(40, 40, 40, 40);
        public static readonly Rect FrameBox = new Rect(34, 42, 1000, 454);
        public const string Plate = "ui/gift_title_orange";
        public static readonly Rect PlateBox = new Rect(372, 4, 331, 88.3f);
        public const float TitleSize = 19;
        public static readonly Rect Title = new Rect(0, 17, 331, 34);
        public const string Close = "ui/gift_btn_close";
        public static readonly Rect CloseBox = new Rect(1011, 28, 36, 36);

        public const string HaveLabel = "ui/gift_label_gold";
        public static readonly Rect HaveLabelBox = new Rect(58, 82, 175, 26.5f);
        public static readonly Rect HaveText = new Rect(58 + 88 - 100, 88, 200, 20);
        public static readonly Rect HaveValue = new Rect(58 + 190, 87, 200, 22);
        public const float HaveIconX = 248, HaveIconGap = 3, HaveIconY = 89.5f;
        public const float GoldW = 26, GoldH = 16;
        public static readonly Rect Note = new Rect(510, 85, 500, 26);

        public const string Trough = "ui/gift_trough";
        public static readonly Vector4 TroughSlice = new Vector4(24, 24, 24, 24);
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
            public const string PriceOff = "ui/x1/btn_gray", PriceOn = "ui/x1/btn_yellow";
            public const float PriceTextY = 294, PriceTextH = 20;
            public const string Ribbon = "unclassified/iap_ribbon";
            public static readonly Rect RibbonBox = new Rect(-6, -6, 66, 22.5f);
            public static readonly Rect RibbonText = new Rect(0, 0, 66, 22.5f);
        }
    }
}
