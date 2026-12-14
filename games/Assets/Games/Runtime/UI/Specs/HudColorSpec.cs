using Games.Core.Common;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#màu-và-font-theo-code
    public static class HudColorSpec
    {
        public const uint InputPlaceholder = 0x8A94A8;

        public const uint QuestHint = 0xD1D1D1;

        /// <summary>Chữ thường và chữ mốc của Cài đặt / Cài đặt trận: nâu trung tính, để màu xanh chỉ còn ở khung và nút.</summary>
        public const uint SettingsInk = 0x40352B, SliderMark = 0x7A6F64;
        public const uint SegmentSelected = 0x4A2E00, SegmentIdle = SettingsInk;
        /// <summary>Chữ trên nút xanh lá Tiếp tục / Hủy của thanh Tự động.</summary>
        public const uint AutoGoInk = 0x0B3A14;

        public const uint MailDivider = 0x9FB8D8;
        public const uint LuckyCard = 0xDCC6F2;
        public const uint BossTopRow = 0xF4C9CC;
        public const uint BossRow = 0xE6EEF8;
        public const uint TownLocked = 0xFF7366;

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
