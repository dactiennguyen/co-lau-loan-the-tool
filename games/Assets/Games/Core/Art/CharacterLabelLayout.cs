using System;
using Games.Core.Specs;

namespace Games.Core.Art
{
    [Serializable]
    public sealed class ClanTag
    {
        public int id;
        public string name = "";
        public int icon;
        public int role;

        public bool Visible => id > 0;

        public string RoleName => role >= 0 && role < LabelSpec.ClanRoleNames.Length ? LabelSpec.ClanRoleNames[role] : "";
    }

    public static class CharacterLabelLayout
    {
        public const int IconSize = LabelSpec.IconSize;

        public static int CenterX(int frameLeft, int frameWidth = LabelSpec.FrameWidth) => frameLeft + frameWidth / 2;

        public static int NameTop(int frameTop, int lineHeight) => frameTop - lineHeight - LabelSpec.NameGap;

        public static int RowHeight(int lineHeight) => Math.Max(LabelSpec.IconSize, lineHeight);

        public static int RowTop(int nameTop, int lineHeight) => nameTop - RowHeight(lineHeight);

        public static int IconLeft(int centerX, int textWidth) => centerX - (textWidth + LabelSpec.IconSize + LabelSpec.IconGap) / 2;

        public static int TextLeft(int centerX, int textWidth) => IconLeft(centerX, textWidth) + LabelSpec.IconSize + LabelSpec.IconGap;

        public static int IconTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - LabelSpec.IconSize) / 2;

        public static int TextTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - lineHeight) / 2;

        public static uint NameColor(bool self) => self ? LabelSpec.SelfNameColor : LabelSpec.OtherNameColor;

        public const uint TagColor = LabelSpec.TagColor;

        public const int NameLineHeight = LabelSpec.NameLineHeight;
        public const int NameFontSize = LabelSpec.NameFontSize;
        public const uint ShadowColor = LabelSpec.ShadowColor;
    }
}
