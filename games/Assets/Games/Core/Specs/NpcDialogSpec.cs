namespace Games.Core.Specs
{
    // docs/app/map-entities.md#hộp-thoại-npc
    public static class NpcDialogSpec
    {
        public const int ButtonRow = 114, ButtonSize = 114, ButtonPitch = 120, ButtonPad = 16, RowBottom = 2;
        public const int TextInset = 20, BoxExtra = 40, PortraitLeft = 8, PortraitSink = 6;
        public const double BoxMargin = 0.4, BoxShare = 0.6;
        // Màn dọc (Vertical*, docs/remake/portrait-mode.md; Portrait* ở trên là chân dung NPC): sqey.layout 0x2b2b678 đọc sqo.g (0x2b2bba8) → g = 8, h = W − 16, i = h − 40 (giả lập W 500 / 600 / 777);
        // sqg.b() 0x304b780 = sqag.a(sqo.g, 2) = max(2, 60 + R) (0x36a2158), R = max(0, round(H·60/889) − 60): 72 ở H 1068.
        public const int VerticalBoxX = 8, VerticalBoxTrim = 16, VerticalRowBase = 60;
    }
}
