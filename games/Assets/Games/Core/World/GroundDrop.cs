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
        public int A, B;
        public int Phase { get; private set; } = DropSpec.PhaseUp;
        public int Speed { get; private set; }
        public bool Visible { get; private set; } = true;
        public bool Gone { get; private set; }
        public int C => DropSpec.Width;
        public int D => DropSpec.Height;

        public GroundDrop(GroundDropRecord r, long nowMs, int dir)
        {
            Uid = r.Uid;
            ItemId = r.ItemId;
            Life = r.Seconds;
            BornMs = nowMs;
            Dir = dir < 0 ? -1 : 1;
            A = r.X;
            B = r.Y - DropSpec.Height;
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
                B -= Speed;
                if (--Speed == 0) Phase = DropSpec.PhaseDown;
                Side(layout);
            }
            else if (Phase == DropSpec.PhaseDown)
            {
                B += Speed;
                if (Speed < DropSpec.FallCap) Speed++;
                if (Ground(layout, B + D) is int top)
                {
                    B = top - D;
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
            int right = (A + C) / tile, left = A / tile;
            if ((Cell(layout, row, right) & TileSpec.SlopeUp) == TileSpec.SlopeUp) return top + tile - C - (A - right * tile);
            if ((Cell(layout, row, left) & TileSpec.SlopeDown) == TileSpec.SlopeDown) return top + (A - left * tile);
            if ((Cell(layout, row, (A + C / 2) / tile) & TileSpec.Ground) != 0) return top;
            return null;
        }

        void Side(MapLayout layout)
        {
            if (layout == null) return;
            int tile = (int)MapSpec.ClientTile;
            A = Math.Max(0, Math.Min(A, layout.cols * tile - C));
            if (Dir == 0) return;
            int row = (B + D / 2) / tile, col = Dir > 0 ? (A + C) / tile : A / tile;
            if ((Cell(layout, row, col) & DropSpec.SideOpen) != 0) return;
            A = (Dir > 0 ? col - 1 : col + 1) * tile;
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

        public (int x, int bottom) Focus => (A + C / 2, B - PlatformBody.Server(DropSpec.FocusLift));
    }
}
