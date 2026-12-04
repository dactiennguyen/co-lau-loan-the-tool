using System;

namespace Games.Core.Art
{
    public static class CharacterLabelLayout
    {
        public static int CenterX(int frameLeft, int frameWidth = LabelSpec.FrameWidth) => frameLeft + frameWidth / 2;

        public static int NameTop(int frameTop, int lineHeight) => frameTop - lineHeight - LabelSpec.NameGap;

        public static int RowHeight(int lineHeight) => Math.Max(LabelSpec.IconSize, lineHeight);

        public static int RowTop(int nameTop, int lineHeight) => nameTop - RowHeight(lineHeight);

        public static int IconLeft(int centerX, int textWidth) => centerX - (textWidth + LabelSpec.IconSize + LabelSpec.IconGap) / 2;

        public static int TextLeft(int centerX, int textWidth) => IconLeft(centerX, textWidth) + LabelSpec.IconSize + LabelSpec.IconGap;

        public static int IconTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - LabelSpec.IconSize) / 2;

        public static int TextTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - lineHeight) / 2;

        public static uint NameColor(bool self) => self ? LabelSpec.SelfNameColor : LabelSpec.OtherNameColor;
    }
}
