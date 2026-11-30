using Games.Core.Specs;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#màu-và-font-theo-code
    public static class HudColors
    {
        public const uint GdxGreen = 0x00FF00;
        public const uint GdxOrange = 0xFFA500;
        public const uint GdxForest = 0x228B22;
        public const uint GdxLightGray = 0xBFBFBF;
        public const uint GdxDarkGray = 0x3F3F3F;

        public const uint Muted = 0x5F6B85;
        public const uint Slate = 0x26324F;
        public const uint Amber = 0xD06A10;
        public const uint OwnedGreen = 0x1F8A3A;
        public const uint InputPlaceholder = 0x8A94A8;

        public const uint QuestHint = 0xD1D1D1;

        public const uint ChatName = 0x9FD3FF;
        public const uint ChatNear = 0xD6D6D6;
        public const uint ChatWorld = 0xFFB347;
        public const uint ChatClan = 0x8FE07A;
        public const uint ChatPrivate = 0xFF9AC1;
        public const uint ChatOther = 0xFF7A6E;

        public const uint SliderMark = 0x5A6A80;
        public const uint SegmentSelected = 0x3A2400;

        public const uint SkillLink = 0xE8B04A;
        public const uint SkillSlot = 0x22305E;

        public const uint MailDivider = 0x9FB8D8;
        public const uint LuckyCard = 0xDCC6F2;
        public const uint TitleStroke = 0x123A78;
        public const uint BossTopRow = 0xF4C9CC;
        public const uint BossRow = 0xE6EEF8;
        public const uint WorldSand = 0xE9D2A0;
        public const uint TownLocked = 0xFF7366;

        public const uint GuideRule = 0xCBAB74;
        public const uint GuideDiamond = 0xE8BB5F;

        public const uint GiftInk = 0x5C2E16;
        public const uint GiftAccent = 0x82321E;
        public const uint GiftMuted = 0x826450;
        public const uint GiftCream = 0xFFF4D6;
        public const uint GiftDark = 0x5C2800;
        public const uint GiftCardInk = 0x4A2C18;
        public const uint GiftYellow = 0xFFD640;
        public const uint GiftRed = 0x96281E;
        public const uint GiftBrown = 0x6E503C;
        public const uint GiftGray = 0x96877D;
        public const uint GiftRust = 0x6E320A;
        public const uint GiftLockedCell = 0x50607A;
        public const uint GiftDimQuantity = 0x737373;

        public static readonly Color MissingSprite = new Color(1, 1, 1, 0.25f);
        public static readonly Color Pressed = new Color(0.8f, 0.8f, 0.8f, 1);
        public static readonly Color TextShadow = new Color(0, 0, 0, Palette.ShadowAlpha);
        public static readonly Color GdxLightGrayF = new Color(0.75f, 0.75f, 0.75f, 1);
        public const float DisabledAlpha = 0.35f;
    }
}
