namespace Games.Core.Specs
{
    // docs/app/map-entities.md#đồ-rơi-trên-bản-đồ
    public static class DropSpec
    {
        public const int Width = 38, Height = 27;
        public const int Lift = 3;
        public const int FallCap = 4;
        public const int SideOpen = TileSpec.PassLeft | TileSpec.PassSides;
        public const int PhaseRest = 0, PhaseUp = 1, PhaseDown = 2;
        public const int MillisPerSecond = 1000;

        public const int FocusLift = 4;

        public const string Pick = "Nhặt", Skip = "Bỏ qua";
    }
}
