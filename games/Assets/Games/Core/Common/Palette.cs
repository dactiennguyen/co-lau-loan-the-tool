namespace Games.Core.Common
{
    // docs/app/ui-colors.md#bảng-màu-comtlgdxtwelvelordsqb-đo-code
    public static class Palette
    {
        public const uint White = 0xFFFFFF;
        public const uint Black = 0x000000;
        public const uint Gray = 0x666666;
        public const uint Blue = 0x416CAE;
        public const uint Navy = 0x0B1B59;
        public const uint Red = 0xFE0000;
        public const uint Orange = 0xFF7F00;
        public const uint DarkGreen = 0x165526;
        public const uint PaleBlue = 0xB4CCE0;
        public const uint Green = 0x0F7A24;
        public const uint RoyalBlue = 0x1565C0;
        public const uint Purple = 0x8E24AA;

        public const uint QualityCommon = Navy;
        public const uint QualityRare = Green;
        public const uint QualityPrecious = RoyalBlue;
        public const uint QualityEpic = Purple;

        public const uint Opaque = 0xFF000000;
        public const uint RgbMask = 0xFFFFFF;

        public const float ShadowAlpha = 0.75f;

        // docs/app/map-entities.md#quái-sqkf-sqkg
        public static class Name
        {
            public const uint Red = 0xFF0000;
            public const uint Gold = 0xFFD700;
            public const uint Cyan = 0x00FFFF;
            public const uint White = Palette.White;
        }

        // docs/app/hud-windows.md#viền-17-20-của-bản-làm-lại
        public static class Plus
        {
            public const uint FireTop = 0xFFFCE0, FireFoot = 0xFFB52E, FireStroke = 0x2A0300;
            public const uint GoldTop = 0xFFFFFF, GoldFoot = 0xFFD23A, GoldStroke = 0x3A0A78;
        }

        // docs/app/hud-windows.md#code-đặt-màu-theo-những-cách-nào
        public static class Gdx
        {
            public const uint Blue = 0x0000FF;
            public const uint Green = 0x00FF00;
            public const uint Gold = 0xFFD700;
            public const uint Orange = 0xFFA500;
            public const uint Forest = 0x228B22;
            public const uint LightGray = 0xBFBFBF;
            public const uint DarkGray = 0x3F3F3F;
        }

        // docs/app/hud-windows.md#màu-đã-đổi-theo-code
        public static class Hud
        {
            public const uint Muted = 0x5F6B85;
            public const uint Slate = 0x26324F;
            public const uint Amber = 0xD06A10;
            public const uint OwnedGreen = 0x1F8A3A;
            /// <summary>Chữ cảnh báo đỏ của bảng Hậu cần (<c>sqcj.e</c>).</summary>
            public const uint Alert = 0xCC2F27;
            public const uint GuideBody = 0x3C3C3C;
            public const uint TitleStroke = 0x123A78;
        }

        // docs/app/hud-windows.md#bảng-màu-nhóm-b
        public static class Chat
        {
            public const uint Name = 0x9FD3FF;
            public const uint Near = 0xD6D6D6;
            public const uint World = 0xFFB347;
            public const uint Clan = 0x8FE07A;
            public const uint Private = 0xFF9AC1;
            public const uint Other = 0xFF7A6E;
        }

        // docs/app/hud-windows.md#bảng-màu-nhóm-b
        public static class Gift
        {
            public const uint Ink = 0x5C2E16;
            public const uint Accent = 0x82321E;
            public const uint Muted = 0x826450;
            public const uint Cream = 0xFFF4D6;
            public const uint Dark = 0x5C2800;
            public const uint CardInk = 0x4A2C18;
            public const uint Brown = 0x6E503C;
            public const uint Gray = 0x96877D;
            // project đặt 05/12: khung ui/x1 thay gift_* (người dùng chọn): màu nhân của khung quà (HudWelfareSpec.Frames).
            public const uint NoTint = 0xFFFFFF;
            public const uint PlateInk = 0xFFFFFF;
        }

        // docs/app/auto-fight-original.md#bản-120-cửa-sổ-tự-động
        /// <summary>Màu của cửa sổ Tự động 1.2.0 (<c>com.g.b.sql</c> clinit 0x28eb6b0, <c>new Color(int)</c>): tiêu đề mục, gạch dưới,
        /// dòng gợi ý; dòng giờ dùng <see cref="Green"/>.</summary>
        public static class Auto
        {
            public const uint Header = 0xA0520C;
            public const uint Rule = 0xE2C38A;
            public const uint Hint = 0x6B7280;
        }

        // docs/app/code-sources.md#runtimeuikituikitcs
        public static class Kit
        {
            public const uint Primary = 0xD98E2B;
            public const uint Danger = 0xF06A6A;
            public const uint Success = 0x6BD38B;
            public const uint Pressed = 0xCCCCCC;
        }
    }
}
