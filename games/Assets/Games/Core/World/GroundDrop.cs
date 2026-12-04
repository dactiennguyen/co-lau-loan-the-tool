using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    public struct GroundDropRecord
    {
        public string Uid;
        public int ItemId;
        public int Seconds;
        public int X, Y;
    }

    // docs/app/map-entities.md#đồ-rơi-trên-bản-đồ
    public sealed class GroundDrop
    {
        public readonly string Uid;
        public readonly int ItemId;
        public readonly int Life;
        public readonly long BornMs;
        public int Dir { get; private set; }
        /// <summary>Left, top (<c>A</c>, <c>B</c> of the original entity).</summary>
        public int X, Y;
        public int Phase { get; private set; } = DropSpec.PhaseUp;
        public int Speed { get; private set; }
        public bool Visible { get; private set; } = true;
        public bool Gone { get; private set; }
        /// <summary>Width (<c>C</c> of the original entity).</summary>
        public int Width => DropSpec.Width;
        /// <summary>Height (<c>D</c> of the original entity).</summary>
        public int Height => DropSpec.Height;

        public GroundDrop(GroundDropRecord r, long nowMs, int dir)
        {
            Uid = r.Uid;
            ItemId = r.ItemId;
            Life = r.Seconds;
            BornMs = nowMs;
            Dir = dir < 0 ? -1 : 1;
            X = r.X;
            Y = r.Y - DropSpec.Height;
            Speed = PlatformBody.Server(DropSpec.Lift);
        }

        public long AgeSeconds(long nowMs) => (nowMs - BornMs) / DropSpec.MillisPerSecond;

        public void Tick(MapLayout layout, long nowMs)
        {
            Move(layout);
            Age(nowMs);
        }

        void Move(MapLayout layout)
        {
            if (Phase == DropSpec.PhaseUp)
            {
                Y -= Speed;
                if (--Speed == 0) Phase = DropSpec.PhaseDown;
                Side(layout);
            }
            else if (Phase == DropSpec.PhaseDown)
            {
                Y += Speed;
                if (Speed < DropSpec.FallCap) Speed++;
                if (Ground(layout, Y + Height) is int top)
                {
                    Y = top - Height;
                    Phase = DropSpec.PhaseRest;
                }
            }
            Side(layout);
        }

        static int Cell(MapLayout layout, int row, int col) =>
            row < 0 || col < 0 || row >= layout.rows || col >= layout.cols ? 0 : layout.types[row * layout.cols + col];

        int? Ground(MapLayout layout, int bottom)
        {
            if (layout == null) return null;
            int tile = (int)MapSpec.ClientTile;
            int row = bottom / tile, top = row * tile;
            int right = (X + Width) / tile, left = X / tile;
            if ((Cell(layout, row, right) & TileSpec.SlopeUp) == TileSpec.SlopeUp) return top + tile - Width - (X - right * tile);
            if ((Cell(layout, row, left) & TileSpec.SlopeDown) == TileSpec.SlopeDown) return top + (X - left * tile);
            if ((Cell(layout, row, (X + Width / 2) / tile) & TileSpec.Ground) != 0) return top;
            return null;
        }

        void Side(MapLayout layout)
        {
            if (layout == null) return;
            int tile = (int)MapSpec.ClientTile;
            X = Math.Max(0, Math.Min(X, layout.cols * tile - Width));
            if (Dir == 0) return;
            int row = (Y + Height / 2) / tile, col = Dir > 0 ? (X + Width) / tile : X / tile;
            if ((Cell(layout, row, col) & DropSpec.SideOpen) != 0) return;
            X = (Dir > 0 ? col - 1 : col + 1) * tile;
            Dir = 0;
        }

        void Age(long nowMs)
        {
            long h = AgeSeconds(nowMs);
            if (h >= Life + 1)
            {
                Gone = true;
                Visible = false;
                return;
            }
            if (h >= Life) Visible = !Visible;
        }

        public void Remove() => Gone = true;

        public (int x, int bottom) Focus => (X + Width / 2, Y - PlatformBody.Server(DropSpec.FocusLift));
    }
}
