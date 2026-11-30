using System;
using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.World
{
    public static class MapEntityDraw
    {
        public const int Drop = MapEntitySpec.Drop;
    }

    public static class NpcPlacement
    {
        public static int Client(int server) => (int)Math.Floor(server * (double)MapSpec.ClientPerServer);

        public static int RecordClient(int server) => (int)Math.Ceiling(server * (double)MapSpec.ClientPerServer);

        public static int RecordLeft(int feetX) => RecordClient(feetX - MapSpec.ServerTile / 2) - MapEntitySpec.Npc.Box / 2;
        public static int RecordTop(int feetY) => RecordClient(feetY - MapSpec.ServerTile) - MapEntitySpec.Npc.Box / 2;

        public static (int left, int top) Sprite(int feetX, int feetY, int boxWidth, int boxHeight)
        {
            int c = boxWidth / MapEntitySpec.Npc.SheetDivisor, d = boxHeight / MapEntitySpec.Npc.SheetDivisor;
            return (RecordLeft(feetX) + (MapEntitySpec.Npc.Box - c) / 2, RecordTop(feetY) + MapEntitySpec.Npc.BottomLift + MapEntitySpec.Npc.Box - d);
        }

        public static int CenterX(int left, int boxWidth) => left + boxWidth / MapEntitySpec.Npc.SheetDivisor / 2;

        public static int NameTop(int top) => top - MapEntitySpec.Npc.NameGap;

        public static int BubbleBottom(int top, bool quest, int questHeight) => top - (quest ? questHeight + MapEntitySpec.Npc.QuestBubbleGap : MapEntitySpec.Npc.BubbleGap);
    }

    public static class PortalPlacement
    {
        public static (int left, int top) Box(int feetX, int feetY, int boxWidth, int boxHeight)
        {
            int w = boxWidth / MapEntitySpec.Npc.SheetDivisor, h = boxHeight / MapEntitySpec.Npc.SheetDivisor;
            return (NpcPlacement.RecordLeft(feetX) + (MapEntitySpec.Npc.Box - w) / 2, NpcPlacement.RecordTop(feetY) + (MapEntitySpec.Npc.Box - h) / 2);
        }

        public static int NameX(int left, int boxWidth) => left + boxWidth / MapEntitySpec.Npc.SheetDivisor / 2;

        public static int SignTextTop(int signHeight) => (int)Math.Floor(signHeight * MapEntitySpec.Portal.SignTextScale * MapEntitySpec.Portal.SignTextUnit + 0.5f) - MapEntitySpec.Portal.SignTextScale;

        public static (int left, int top, bool pointsLeft) Sign(int feetX, int feetY, int width, int height, int cols)
        {
            bool left = cols <= 0 || NpcPlacement.RecordLeft(feetX) / (int)MapSpec.ClientTile < cols / 2;
            int x = left ? 0 : cols * (int)MapSpec.ClientTile - width;
            int top = NpcPlacement.RecordTop(feetY) + (MapEntitySpec.Npc.Box - height) / 2;
            return (x, top, left);
        }
    }

    public sealed class MobLanes
    {
        public const int Closed = 1, Spawn = 2;
        readonly MapLayout layout;

        public MobLanes(MapLayout layout) { this.layout = layout ?? throw new ArgumentNullException(nameof(layout)); }

        public int Rows => layout.rows;
        public int Cols => layout.cols;
        public int Width => layout.cols * (int)MapSpec.ClientTile;

        public int Cell(int row, int col) =>
            row < 0 || col < 0 || row >= layout.rows || col >= layout.cols || layout.extra.Length < layout.rows * layout.cols
                ? Closed : layout.extra[row * layout.cols + col];

        public bool Open(int row, int col) { int c = Cell(row, col); return c == 0 || c == Spawn; }

        public List<(int row, int col)> SpawnCells()
        {
            var list = new List<(int, int)>();
            for (int r = 0; r < layout.rows; r++)
                for (int c = 0; c < layout.cols; c++)
                    if (Cell(r, c) == Spawn) list.Add((r, c));
            return list;
        }
    }

    public sealed class MobWalker
    {
        public const int DirLeft = MobSpec.Walker.DirLeft, DirRight = MobSpec.Walker.DirRight;

        public int A, B, C, D;
        public int Dir, Speed, Index;
        public float SpeedScale = 1f;
        float carry;

        public static int RollSpeed(Random rng) => NpcPlacement.Client(rng.Next(MobSpec.Walker.SpeedMin, MobSpec.Walker.SpeedMax + 1));

        public static int RollDir(Random rng) => rng.Next(MobSpec.Walker.DirLeft, MobSpec.Walker.DirRight + 1);

        public bool FacingRight => Dir == MobSpec.Walker.DirRight;
        public float CenterX => A + C / 2f;
        public int Row => (int)Math.Floor((B + D - MobSpec.Walker.RowLift) / MapSpec.ClientTile);
        public int HitboxWidth => C - MobSpec.Walker.HitboxTrim;

        public static MobWalker AtTile(int col, int row, int width, int height, int speed, int dir, int index = 0)
        {
            int tile = (int)MapSpec.ClientTile;
            return new MobWalker
            {
                A = col * tile + tile - width,
                B = row * tile + tile - height,
                C = width,
                D = height,
                Speed = speed,
                Dir = dir,
                Index = index,
            };
        }

        public void Step(MobLanes lanes)
        {
            carry += Speed * SpeedScale;
            int dx = (int)carry;
            carry -= dx;
            A += MobSpec.Walker.DirX[Dir] * dx;
            int front = A + (Dir == MobSpec.Walker.DirRight ? HitboxWidth : 0);
            int col = (int)Math.Floor(front / MapSpec.ClientTile);
            if (col >= 0 && col < lanes.Cols && !lanes.Open(Row, col)) Turn();
            if (A < 0) { A = 0; Turn(); }
            else if (A + C > lanes.Width) { A = lanes.Width - C; Turn(); }
        }

        void Turn() => Dir = Dir == MobSpec.Walker.DirLeft ? MobSpec.Walker.DirRight : MobSpec.Walker.DirLeft;

        public static List<(int row, int col)> ShuffledSpawnCells(MobLanes lanes, int count, int seed)
        {
            var rng = new Random(seed);
            List<(int row, int col)> cells = lanes.SpawnCells();
            var list = new List<(int, int)>();
            if (cells.Count == 0) return list;
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }
            for (int i = 0; i < count; i++) list.Add(cells[i % cells.Count]);
            return list;
        }
    }

    public static class MobLabel
    {
        public const int SpriteDrop = MobSpec.Label.SpriteDrop;
        public const int IconSize = MobSpec.Label.IconSize, IconGap = MobSpec.Label.IconGap;
        public const int Height = MobSpec.Label.Height;
        public const int LabelOffset = MobSpec.Label.LabelOffset;
        public const string BoxImage = MobSpec.Label.BoxImage;
        public const int BoxInset = MobSpec.Label.BoxInset;
        public const float BoxAlpha = MobSpec.Label.BoxAlpha;

        public static int ElementIcon(int element) => element >= 0 && element <= MobSpec.Label.MaxElement ? element >> 1 : -1;

        public static int BlobSheet(int element) => MobSpec.Label.BlobSheet + Math.Max(0, Math.Min(MobSpec.Label.BlobMaxIcon, ElementIcon(element) < 0 ? 0 : ElementIcon(element)));

        public static (float left, float top, float width) Box(MobWalker w, float nameWidth, int element)
        {
            float total = nameWidth + (ElementIcon(element) >= 0 ? MobSpec.Label.IconSize + MobSpec.Label.IconGap : 0);
            return (w.CenterX - total / 2f, w.B + MobSpec.Label.LabelOffset - MobSpec.Label.Height / 2, total);
        }
    }

    public static class MobNameColor
    {
        public const uint White = MobSpec.NameColor.White, Red = MobSpec.NameColor.Red, Gold = MobSpec.NameColor.Gold, Cyan = MobSpec.NameColor.Cyan;

        public static uint Of(int kind, int mobLevel, int playerLevel)
        {
            if (kind == MobSpec.NameColor.BossKind) return MobSpec.NameColor.Red;
            if (kind == MobSpec.NameColor.EliteKind) return MobSpec.NameColor.Gold;
            return mobLevel - playerLevel >= MobSpec.NameColor.CyanLevelGap ? MobSpec.NameColor.Cyan : MobSpec.NameColor.White;
        }
    }

    public static class NpcDialogLayout
    {
        public const int ButtonSize = NpcDialogSpec.ButtonSize, ButtonPitch = NpcDialogSpec.ButtonPitch, ButtonPad = NpcDialogSpec.ButtonPad, RowBottom = NpcDialogSpec.RowBottom;
        public const int TextInset = NpcDialogSpec.TextInset, PortraitLeft = NpcDialogSpec.PortraitLeft, PortraitSink = NpcDialogSpec.PortraitSink;

        public static int BoxX(float stageWidth) => (int)(stageWidth * NpcDialogSpec.BoxMargin * 0.5);
        public static int BoxWidth(float stageWidth) => (int)(stageWidth * NpcDialogSpec.BoxShare);
        public static int WrapWidth(float stageWidth) => BoxWidth(stageWidth) - NpcDialogSpec.BoxExtra;
        public static int BoxBottom => NpcDialogSpec.RowBottom + NpcDialogSpec.ButtonRow;
        public static int BoxHeight(int nameLine, int textLine, int lines) => nameLine + textLine * lines + NpcDialogSpec.BoxExtra;
        public static int RowWidth(int buttons) => NpcDialogSpec.ButtonPad + NpcDialogSpec.ButtonPitch * buttons + NpcDialogSpec.ButtonPad;

        public static float ButtonX(float stageWidth, int buttons, int index)
        {
            float f = RowWidth(buttons);
            float x0 = stageWidth > f ? (stageWidth - f) * 0.5f + NpcDialogSpec.ButtonPad : NpcDialogSpec.ButtonPad;
            return x0 + NpcDialogSpec.ButtonPitch * index;
        }
    }
}
