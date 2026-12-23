using Games.Core.Text;

namespace Games.Core.Map
{
    /// <summary>Pha của đồ rơi trên bản đồ (<see cref="GroundDrop"/>): nằm yên, bật lên, rơi xuống.</summary>
    public enum DropPhase
    {
        Rest = 0,
        Up = 1,
        Down = 2,
    }

    // docs/app/map-entities.md#đồ-rơi-trên-bản-đồ
    public static class DropSpec
    {
        public const int Width = 38, Height = 27;
        public const int Lift = 3;
        public const int FallCap = 4;
        public const int SideOpen = TileSpec.PassLeft | TileSpec.PassSides;
        public const int MillisPerSecond = 1000;

        public const int FocusLift = 4;

        public static string Pick => L.T("map.drop.pick");
        public static string Skip => L.T("map.drop.skip");
    }
}
