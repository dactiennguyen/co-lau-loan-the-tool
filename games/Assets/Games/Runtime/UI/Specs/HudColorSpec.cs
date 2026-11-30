using Games.Core.Specs;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#màu-và-font-theo-code
    public static class HudColorSpec
    {
        public const uint InputPlaceholder = 0x8A94A8;

        public const uint QuestHint = 0xD1D1D1;

        public const uint SliderMark = 0x5A6A80;
        public const uint SegmentSelected = 0x3A2400;

        public const uint SkillLink = 0xE8B04A;
        public const uint SkillSlot = 0x22305E;

        public const uint MailDivider = 0x9FB8D8;
        public const uint LuckyCard = 0xDCC6F2;
        public const uint BossTopRow = 0xF4C9CC;
        public const uint BossRow = 0xE6EEF8;
        public const uint WorldSand = 0xE9D2A0;
        public const uint TownLocked = 0xFF7366;

        public const uint GuideRule = 0xCBAB74;
        public const uint GuideDiamond = 0xE8BB5F;

        public const uint GiftLockedCell = 0x50607A;
        public const uint GiftDimQuantity = 0x737373;

        public static readonly Color MissingSprite = new Color(1, 1, 1, 0.25f);
        public static readonly Color TextShadow = new Color(0, 0, 0, Palette.ShadowAlpha);
        public const float DisabledAlpha = 0.35f;

        // docs/app/hud-windows.md#bảng-màu-nhóm-b
        public static class Gdx
        {
            public static readonly Color Gray = new Color(0.5f, 0.5f, 0.5f, 1);
            public static readonly Color DarkGray = new Color(0.25f, 0.25f, 0.25f, 1);
            public static readonly Color LightGray = new Color(0.75f, 0.75f, 0.75f, 1);
        }
    }
}
