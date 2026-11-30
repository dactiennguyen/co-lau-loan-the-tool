namespace Games.Core.Specs
{
    // docs/app/events/06-map-mobs.md#toạ-độ-và-di-chuyển
    public static class TileSpec
    {
        public const int Ground = 0x10, Ladder = 0x20, SlopeUp = 0x41, SlopeDown = 0x42, Passable = 0x08;
        public const int PassRight = 0x01, PassLeft = 0x02, PassSides = 0x40;
    }
}
