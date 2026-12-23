using System;
using System.Collections.Generic;

namespace Games.Core.Map
{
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

        public static (int left, int top, int w, int h) SelectHit(int centerX, int bubbleBottom) =>
            (centerX - MapEntitySpec.Npc.SelectHitWidth / 2, bubbleBottom - MapEntitySpec.Npc.SelectHitHeight,
                MapEntitySpec.Npc.SelectHitWidth + 1, MapEntitySpec.Npc.SelectHitHeight + 1);

        public static bool SelectHits(int centerX, int bubbleBottom, int x, int y)
        {
            (int left, int top, int w, int h) = SelectHit(centerX, bubbleBottom);
            return x >= left && x < left + w && y >= top && y < top + h;
        }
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

        // docs/app/events/06-map-mobs.md#qua-cổng, docs/app/map-travel.md#hộp-cổng (Frida MT1 03/12, game 1.2.0): mọi bản ghi
        // d = ceil(1,5·x) − f/2, e = ceil(1,5·y) − g/2 với (x, y) của s2c/11 (= chân − (16, 32)), f = 1,5·w, g = 1,5·h, kể cả biển
        // "Bản đồ" rộng 64 (x 0 → d −48). Chỗ s2c/11 không đổi theo w, h nên lấy ô chân trừ nửa ô, không trừ w/2, h.
        public static (int left, int top, int width, int height) Record(MapPlace p)
        {
            int f = NpcPlacement.RecordClient(p.w), g = NpcPlacement.RecordClient(p.h);
            return (NpcPlacement.RecordClient(p.x - MapSpec.ServerTile / 2) - f / 2, NpcPlacement.RecordClient(p.y - MapSpec.ServerTile) - g / 2, f, g);
        }

        // docs/app/events/06-map-mobs.md#qua-cổng
        public static int Dir(MapPlace p, int cols) =>
            cols <= 0 || Record(p).left / (int)MapSpec.ClientTile < cols / 2 ? MapEntitySpec.Portal.FacesLeft : MapEntitySpec.Portal.FacesRight;

        public static bool EntersByKey(int type, int dir, int key, float heroLeft, int signLeft, int signWidth)
        {
            if (type != MapPlace.Portal) return false;
            int mid = signLeft + signWidth / 2;
            if (key == AttackSpec.Key.Right && dir == MapEntitySpec.Portal.FacesRight) return heroLeft + PhysicsSpec.Width >= mid - MapEntitySpec.Portal.KeyReach;
            if (key == AttackSpec.Key.Left && dir == MapEntitySpec.Portal.FacesLeft) return heroLeft <= mid;
            return false;
        }

        public static bool Touches((int left, int top, int width, int height) r, float left, float top) =>
            left < r.left + r.width && left + PhysicsSpec.Width > r.left && top < r.top + r.height && top + PhysicsSpec.Height > r.top;
    }

    public sealed class MobLanes
    {
        public const int Closed = 1, Spawn = 2;
        readonly MapLayout _layout;
        int _shutRow = -1, _shutFrom, _shutTo;
        bool _roomLeft, _roomRight;

        public MobLanes(MapLayout layout) { _layout = layout ?? throw new ArgumentNullException(nameof(layout)); }

        public int Rows => _layout.rows;
        public int Cols => _layout.cols;
        public int Width => _layout.cols * (int)MapSpec.ClientTile;

        public int Cell(int row, int col) =>
            row < 0 || col < 0 || row >= _layout.rows || col >= _layout.cols || _layout.extra.Length < _layout.rows * _layout.cols || InShut(row, col)
                ? Closed : _layout.extra[row * _layout.cols + col];

        public bool Open(int row, int col) { int c = Cell(row, col); return c == 0 || c == Spawn; }

        bool InShut(int row, int col) => row == _shutRow && col >= _shutFrom && col <= _shutTo;

        /// <summary>
        /// Khác game gốc: chặn thêm các ô <paramref name="from"/>…<paramref name="to"/> của một hàng để quái không đi trước NPC của sự
        /// kiện. Bên nào còn lại ngắn hơn <see cref="MobSpec.Walker.MinRun"/> ô thì chặn luôn; cả hai bên đều ngắn thì không chặn
        /// gì, quái đi như thường.
        /// </summary>
        // docs/app/mob-paths.md#chừa-chỗ-cho-npc-sự-kiện
        public void Shut(int row, int from, int to)
        {
            Reopen();
            int left = 0, right = 0;
            while (Open(row, from - 1 - left)) left++;
            while (Open(row, to + 1 + right)) right++;
            (_roomLeft, _roomRight) = (left >= MobSpec.Walker.MinRun, right >= MobSpec.Walker.MinRun);
            if (!_roomLeft && !_roomRight) return;
            (_shutRow, _shutFrom, _shutTo) = (row, _roomLeft ? from : from - left, _roomRight ? to : to + right);
        }

        public void Reopen() => _shutRow = -1;

        /// <summary>Ô <paramref name="col"/> đang bị chặn (<see cref="Shut"/>): ô đi được ngay cạnh khoảng chặn, bên gần hơn; null khi không bị chặn.</summary>
        public int? Aside(int row, int col)
        {
            if (!InShut(row, col)) return null;
            bool left = _roomLeft && (!_roomRight || col - _shutFrom <= _shutTo - col);
            return left ? _shutFrom - 1 : _shutTo + 1;
        }

        /// <summary>Đường quái đi (dãy ô mở liền nhau) chứa ô này: cột đầu bên trái của nó; −1 khi ô chặn.</summary>
        public int LaneStart(int row, int col)
        {
            if (!Open(row, col)) return -1;
            while (Open(row, col - 1)) col--;
            return col;
        }

        public List<(int row, int col)> SpawnCells()
        {
            var list = new List<(int, int)>();
            for (int r = 0; r < _layout.rows; r++)
                for (int c = 0; c < _layout.cols; c++)
                    if (Cell(r, c) == Spawn) list.Add((r, c));
            return list;
        }
    }

    public sealed class MobWalker
    {
        /// <summary>Left, top, width, height (<c>sqkv.A</c>, <c>B</c>, <c>C</c>, <c>D</c>).</summary>
        public int X, Y, Width, Height;
        /// <summary>Position at the previous tick, for drawing between ticks.</summary>
        public int PrevX, PrevY;
        public int Dir, Speed, Index;
        /// <summary>Cột ô sinh: ô chắc chắn nằm trên đường của con này (hộp hình có thể thò ra ngoài đường).</summary>
        public int SpawnCol;
        public int Frame;
        public float SpeedScale = 1f;
        float _carry;
        int? _hitLeft;

        public static int RollSpeed(Random rng) => NpcPlacement.Client(rng.Next(MobSpec.Walker.SpeedMin, MobSpec.Walker.SpeedMax + 1));

        public static int RollDir(Random rng) => rng.Next(MobSpec.Walker.DirLeft, MobSpec.Walker.DirRight + 1);

        public bool FacingRight => Dir == MobSpec.Walker.DirRight;
        public float CenterX => X + Width / 2f;
        public int Row => (int)Math.Floor((Y + Height - MobSpec.Walker.RowLift) / MapSpec.ClientTile);
        public int HitboxWidth => Width - MobSpec.Walker.HitboxTrim;
        public int HitShift => (Width - HitboxWidth) >> 1;
        public int HitLeft => _hitLeft ?? X + HitShift;

        public static MobWalker AtTile(int col, int row, int width, int height, int speed, int dir, int index = 0)
        {
            int tile = (int)MapSpec.ClientTile;
            return new MobWalker
            {
                X = col * tile + tile - width,
                Y = row * tile + tile - height,
                Width = width,
                Height = height,
                PrevX = col * tile + tile - width,
                PrevY = row * tile + tile - height,
                Speed = speed,
                Dir = dir,
                Index = index,
                SpawnCol = col,
            };
        }

        public void Record()
        {
            PrevX = X;
            PrevY = Y;
        }

        public void Tick(MobLanes lanes)
        {
            Frame++;
            _hitLeft = X + HitShift;
            if (Speed > 0 && lanes != null) Step(lanes);
        }

        public void Step(MobLanes lanes)
        {
            _carry += Speed * SpeedScale;
            int dx = (int)_carry;
            _carry -= dx;
            X += MobSpec.Walker.DirX[Dir] * dx;
            int front = X + (Dir == MobSpec.Walker.DirRight ? HitboxWidth : 0);
            int col = (int)Math.Floor(front / MapSpec.ClientTile);
            if (col >= 0 && col < lanes.Cols && !lanes.Open(Row, col)) Turn();
            if (X < 0) { X = 0; Turn(); }
            else if (X + Width > lanes.Width) { X = lanes.Width - Width; Turn(); }
        }

        /// <summary>Đang đứng trong khoảng chặn (<see cref="MobLanes.Shut"/>) thì dời ra mép gần hơn, hộp hình nằm trọn ngoài khoảng đó.</summary>
        public void StepAside(MobLanes lanes)
        {
            int tile = (int)MapSpec.ClientTile, from = (int)Math.Floor(CenterX / tile);
            if (!(lanes?.Aside(Row, from) is int col)) return;
            X = PrevX = col < from ? (col + 1) * tile - Width : col * tile;
            SpawnCol = col;
            _hitLeft = null;
        }

        void Turn()
        {
            Dir = Dir == MobSpec.Walker.DirLeft ? MobSpec.Walker.DirRight : MobSpec.Walker.DirLeft;
            Frame = 0;
        }

        /// <summary>
        /// Khác game gốc (chủ game chọn 14/12): quái đi cùng đường với boss không được trùng tốc độ với boss, trùng thì đổi sang mức
        /// khác trong ba mức 3/4/6, để hai con không đi dính nhau mãi. Con đang đánh (tốc độ 0) bỏ qua, hết trận thì gọi lại.
        /// </summary>
        // docs/app/mob-paths.md#tách-quái-khỏi-boss
        public static void SplitFromBosses(MobLanes lanes, IReadOnlyList<MobWalker> bosses, IReadOnlyList<MobWalker> mobs)
        {
            if (lanes == null || bosses.Count == 0) return;
            var taken = new Dictionary<(int row, int lane), HashSet<int>>();
            foreach (MobWalker b in bosses) Split(b, true);
            foreach (MobWalker m in mobs) Split(m, false);

            void Split(MobWalker w, bool boss)
            {
                int row = w.Row, lane = lanes.LaneStart(row, w.SpawnCol);
                if (w.Speed <= 0 || lane < 0) return;
                bool any = taken.TryGetValue((row, lane), out HashSet<int> speeds);
                if (any && speeds.Contains(w.Speed)) w.Speed = FreeSpeed(speeds, w.Index, w.Speed);
                if (!boss) return;
                if (!any) taken[(row, lane)] = speeds = new HashSet<int>();
                speeds.Add(w.Speed);
            }
        }

        static int FreeSpeed(HashSet<int> taken, int index, int keep)
        {
            const int n = MobSpec.Walker.SpeedMax - MobSpec.Walker.SpeedMin + 1;
            for (int i = 0; i < n; i++)
            {
                int speed = NpcPlacement.Client(MobSpec.Walker.SpeedMin + (index + i) % n);
                if (!taken.Contains(speed)) return speed;
            }
            return keep;
        }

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
        public static int ElementIcon(int element) => element >= 0 && element <= MobSpec.Label.MaxElement ? element >> 1 : -1;

        public static int BlobSheet(int element) => MobSpec.Label.BlobSheet + Math.Max(0, Math.Min(MobSpec.Label.BlobMaxIcon, ElementIcon(element) < 0 ? 0 : ElementIcon(element)));

        public static (float left, float top, float width) Box(MobWalker w, float nameWidth, int element)
        {
            float total = nameWidth + (ElementIcon(element) >= 0 ? MobSpec.Label.IconSize + MobSpec.Label.IconGap : 0);
            return (w.CenterX - total / 2f, w.Y + MobSpec.Label.LabelOffset - MobSpec.Label.Height / 2, total);
        }
    }

    public static class MobNameColor
    {
        public static uint Of(int kind, int mobLevel, int playerLevel)
        {
            if (kind == MobSpec.NameColor.RedKind) return MobSpec.NameColor.Red;
            if (kind == MobSpec.NameColor.GoldKind) return MobSpec.NameColor.Gold;
            return mobLevel - playerLevel >= MobSpec.NameColor.CyanLevelGap ? MobSpec.NameColor.Cyan : MobSpec.NameColor.White;
        }
    }

    public static class NpcDialogLayout
    {
        public static int BoxX(float stageWidth) => (int)(stageWidth * NpcDialogSpec.BoxMargin * 0.5);
        public static int BoxWidth(float stageWidth) => (int)(stageWidth * NpcDialogSpec.BoxShare);
        public static int WrapWidth(float stageWidth) => BoxWidth(stageWidth) - NpcDialogSpec.BoxExtra;
        public static int BoxBottom => NpcDialogSpec.RowBottom + NpcDialogSpec.ButtonRow;
        /// <summary>Đáy hàng nút khi dọc (<c>sqg.b()</c>), <paramref name="lift"/> = R của nút lệnh HUD.</summary>
        public static int VerticalRowBottom(int lift) => Math.Max(NpcDialogSpec.RowBottom, NpcDialogSpec.VerticalRowBase + lift);
        public static int VerticalBoxBottom(int lift) => VerticalRowBottom(lift) + NpcDialogSpec.ButtonRow;
        public static int VerticalBoxWidth(float stageWidth) => (int)stageWidth - NpcDialogSpec.VerticalBoxTrim;
        public static int VerticalWrapWidth(float stageWidth) => VerticalBoxWidth(stageWidth) - NpcDialogSpec.BoxExtra;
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
