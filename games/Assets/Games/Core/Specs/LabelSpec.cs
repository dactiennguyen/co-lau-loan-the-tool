namespace Games.Core.Specs
{
    // docs/app/character-sprites.md#tên-và-thẻ
    public static class LabelSpec
    {
        public const int IconSize = 20, IconGap = 4;
        public const int NameGap = 10;
        public const int FrameWidth = 84;
        public const int NameLineHeight = 17;
        public const int NameFontSize = 14;
        public const uint SelfNameColor = Palette.Opaque | Palette.NameCyan;
        public const uint OtherNameColor = Palette.Opaque | Palette.NameWhite;
        public const uint TagColor = 0xFFFFD660;
        public const uint ShadowColor = 0xBF000000;
        public static readonly string[] ClanRoleNames = { "Quân sĩ", "Tinh binh", "Thống lĩnh", "Quân sư", "Chủ soái" };
    }
}
