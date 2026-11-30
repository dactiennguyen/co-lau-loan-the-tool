namespace Games.Core.Specs
{
    // docs/app/events/06-map-mobs.md#toạ-độ-và-di-chuyển
    public static class MapSpec
    {
        public const int ServerTile = 32;
        public const float ClientPerServer = 1.5f;
        public const float ClientTile = ServerTile * ClientPerServer;
        public const int TilesetCell = 96;
        public const string FileMagic = "CLMP";
        public const int FileVersion = 1;
    }
}
