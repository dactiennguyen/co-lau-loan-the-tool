using System;
using Games.Core.Art;
using Games.Core.Map;

namespace Games.Core.Pet
{
    public static class PetGround
    {
        public const int None = int.MaxValue;
        const int NotHere = int.MinValue;

        public static int Type(MapLayout layout, int row, int col) =>
            layout == null || row < 0 || col < 0 || row >= layout.rows || col >= layout.cols ? 0 : layout.types[row * layout.cols + col];

        public static int Surface(int type, int row, int offset)
        {
            int top = row * PetSpec.Ground.Tile;
            if ((type & PetSpec.Ground.SlopeBit) != 0 && (type & PetSpec.Ground.DownRightBit) != 0) return top + offset;
            if ((type & PetSpec.Ground.SlopeBit) != 0 && (type & PetSpec.Ground.UpRightBit) != 0) return top + PetSpec.Ground.Tile - offset;
            if ((type & PetSpec.StandBit) != 0) return top;
            return NotHere;
        }

        public static int Column(MapLayout layout, int x, int y)
        {
            if (layout == null) return None;
            int tile = PetSpec.Ground.Tile;
            int col = Math.Max(0, x / tile);
            int offset = x - col * tile;
            for (int row = Math.Max(0, y / tile); row < layout.rows; row++)
            {
                int g = Surface(Type(layout, row, col), row, offset);
                if (g != NotHere && g >= y) return g;
            }
            return None;
        }

        public static int Under(MapLayout layout, int x, int y, int halfWidth) =>
            Math.Min(Column(layout, x, y), Math.Min(Column(layout, x - halfWidth, y), Column(layout, x + halfWidth, y)));
    }
}
