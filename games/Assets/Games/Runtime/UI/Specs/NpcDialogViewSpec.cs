using Games.Core.Specs;

namespace Games.UI.Specs
{
    // docs/app/events/14-npc.md#hộp-thoại
    public static class NpcDialogViewSpec
    {
        public const int NameLine = 22, TextLine = 20;
        public const float NameSize = 18, TextSize = 16, ButtonText = 16;
        public const uint TextColor = Palette.Black;
        public const uint ButtonTextColor = Palette.White;
        public const int BoxInset = 8;
        public const int ButtonInset = 14;
        public const float ButtonTextInset = 3;

        public const float BoxAnchorLeft = 0.4f * 0.5f;
        public const float BoxAnchorWidth = 0.6f;
    }
}
