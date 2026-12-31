using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class BoardView
    {
        const int N = BattleBoardSpec.Grid;
        const int Cell = BattleBoardSpec.Cell;

        readonly RectTransform _root, _grid, _pieces, _checker;
        /// <summary>Vùng phủ lên viên: nền, rồi bốn mép (trên, dưới, trái, phải).</summary>
        readonly Image[] _zone = new Image[5];
        readonly Image _frame, _frameRed, _flash, _flashRed;
        readonly BoardFlash _flashTimer = new BoardFlash();
        readonly RegionImage _hint, _arrow, _arrowTheirs;
        readonly PieceView[] _cells = new PieceView[N * N];
        readonly Image[] _squares = new Image[N * N];
        readonly Color[] _squareInk = new Color[N * N];
        bool _tinted;
        readonly List<PieceView> _all = new List<PieceView>();
        readonly SheetView _cursor, _cursorTheirs;
        readonly BoardInput _input;
        int _cursorSide, _cursorX, _cursorY, _glideX, _glideY, _cursorTick, _hintTick, _lastCell = BattleBoardSpec.Cursor.StartCell;
        bool _cursorOn, _gliding, _arrowOn;
        int _hintDir;
        Move _hintMove;
        bool _hintOn;

        public int X { get; private set; }
        public int Y { get; private set; }
        /// <summary>Cell size on screen, in layout units.</summary>
        public int CellSize { get; private set; }
        public float Zoom => BattleGeometry.Zoom(CellSize);
        public int Selected { get; private set; } = -1;
        public event Action<Move> Swiped;
        public Func<bool> CanTouch;

        public BoardView(Transform parent, int x, int y, int u, int pad, bool portrait = false, bool tower = false)
        {
            _checker = UiKit.Node(parent, "Checker", 0, 0, N * Cell, N * Cell);
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                {
                    Image sq = UiKit.SpriteImg(_checker, $"Square {r},{c}", null, c * Cell, r * Cell, Cell, Cell);
                    _squares[r * N + c] = sq;
                    sq.color = portrait ? UiColor.Of(BattleViewSpec.Portrait.Checker[(r + c) % 2]) : new Color(0, 0, 0, BattleGeometry.CheckerAlpha(r, c, tower));
                }
            _frame = UiKit.Nine(parent, "Frame", UiArt.Battle, BattleViewSpec.BoardFrame, BattleLayoutSpec.Frame.Slice, 0, 0, 0, 0);
            _frameRed = UiKit.Nine(parent, "Frame Red", UiArt.Battle, BattleViewSpec.BoardFrameRed, BattleLayoutSpec.Frame.Slice, 0, 0, 0, 0);
            _frameRed.gameObject.SetActive(false);
            _flash = UiKit.Nine(parent, "Frame Flash", UiArt.Battle, BattleBoardSpec.Flash.Frame, BattleLayoutSpec.Frame.Slice, 0, 0, 0, 0);
            _flashRed = UiKit.Nine(parent, "Frame Red Flash", UiArt.Battle, BattleBoardSpec.Flash.FrameRed, BattleLayoutSpec.Frame.Slice, 0, 0, 0, 0);
            _flash.gameObject.SetActive(false);
            _flashRed.gameObject.SetActive(false);
            _root = UiKit.Node(parent, "Board");
            _root.gameObject.AddComponent<RectMask2D>();
            Image hit = UiKit.Image("Hit", _root, new Color(0, 0, 0, 0));
            UiKit.Stretch(hit.rectTransform);
            _input = hit.gameObject.AddComponent<BoardInput>();
            _input.Board = this;
            _grid = UiKit.Node(_root, "Grid", 0, 0, N * Cell, N * Cell);
            _pieces = UiKit.Node(_grid, "Pieces");
            for (int i = 0; i < N * N; i++) _all.Add(new PieceView(_pieces, i));
            for (int i = 0; i < _zone.Length; i++)
            {
                _zone[i] = UiKit.Image("Zone " + i, _grid, Color.clear);
                _zone[i].raycastTarget = false;
                _zone[i].gameObject.SetActive(false);
            }
            Overlay = UiKit.Node(_grid, "Overlay");
            _cursor = new SheetView(_grid, "Cursor", BattleViewSpec.CursorSheetMine, BattleViewSpec.SheetDivisor);
            _cursorTheirs = new SheetView(_grid, "Cursor Theirs", BattleViewSpec.CursorSheetTheirs, BattleViewSpec.SheetDivisor);
            _arrow = new RegionImage(_grid, "Arrow", BattleViewSpec.ArrowMine);
            _arrowTheirs = new RegionImage(_grid, "Arrow Theirs", BattleViewSpec.ArrowTheirs);
            _hint = new RegionImage(_grid, "Hint", BattleViewSpec.ArrowMine);
            _cursor.Hide();
            _cursorTheirs.Hide();
            Layout(x, y, u, pad);
        }

        public void Layout(int x, int y, int u, int pad)
        {
            X = x;
            Y = y;
            CellSize = u;
            float side = N * u;
            UiKit.Box(_frame.rectTransform, x - pad, y - pad, side + 2 * pad, side + 2 * pad);
            UiKit.Box(_frameRed.rectTransform, x - pad, y - pad, side + 2 * pad, side + 2 * pad);
            UiKit.Box(_flash.rectTransform, x - pad, y - pad, side + 2 * pad, side + 2 * pad);
            UiKit.Box(_flashRed.rectTransform, x - pad, y - pad, side + 2 * pad, side + 2 * pad);
            UiKit.Box(_root, x, y, side, side);
            _grid.localScale = new Vector3(Zoom, Zoom, 1);
            UiKit.At(_checker, x, y);
            _checker.localScale = _grid.localScale;
        }

        public RectTransform Root => _root;

        /// <summary>Lớp nằm trên viên, dưới con trỏ, tính theo điểm của bàn.</summary>
        public RectTransform Overlay { get; }

        public (float x, float y) BoardPoint(int x, int y) => (X + x * Zoom, Y + y * Zoom);

        public (float x, float y) CellCenter(int cell) =>
            (X + (cell % N * Cell + BattleBoardSpec.Half) * Zoom, Y + (cell / N * Cell + BattleBoardSpec.Half) * Zoom);

        public bool Busy
        {
            get
            {
                foreach (PieceView p in _all) if (p.Motion.Busy) return true;
                return false;
            }
        }

        /// <summary>
        /// Phủ một vùng lên viên; <paramref name="at"/> tính theo ô bàn, có thể lẻ, rỗng thì bỏ vùng. <paramref name="framed"/>: kẻ cả bốn mép, không thì
        /// chỉ mép trên (mặt nước).
        /// </summary>
        public void Zone(Rect at, Color fill, Color edge, float line, bool framed)
        {
            bool on = at.width > 0 && at.height > 0;
            for (int i = 0; i < _zone.Length; i++) _zone[i].gameObject.SetActive(on && (framed || i < 2));
            if (!on) return;
            var r = new Rect(at.x * Cell, at.y * Cell, at.width * Cell, at.height * Cell);
            for (int i = 0; i < _zone.Length; i++)
            {
                _zone[i].color = i == 0 ? fill : edge;
                UiKit.Put(_zone[i].rectTransform, i switch
                {
                    0 => r,
                    1 => new Rect(r.x, r.y, r.width, line),
                    2 => new Rect(r.x, r.yMax - line, r.width, line),
                    3 => new Rect(r.x, r.y, line, r.height),
                    _ => new Rect(r.xMax - line, r.y, line, r.height),
                });
            }
        }

        /// <summary>
        /// Tô ô bàn theo số ô và loại viên đang nằm trên đó (<see cref="Piece.KindIndex"/>, viên lửa tính như viên thường); hàm trả null: ô như thường. Gọi mỗi khung
        /// (viên đổi chỗ liên tục), ô không đổi màu thì không đụng tới. <paramref name="of"/> null: bỏ hết màu.
        /// </summary>
        public void Tint(Func<int, int, Color?> of)
        {
            if (of == null && !_tinted) return;
            if (!_tinted)
                for (int i = 0; i < _squares.Length; i++) _squareInk[i] = _squares[i].color;
            _tinted = of != null;
            for (int i = 0; i < _squares.Length; i++)
            {
                int code = CodeAt(i);
                Color ink = (code >= 0 ? of?.Invoke(i, Piece.KindIndex((short)code)) : null) ?? _squareInk[i];
                if (_squares[i].color != ink) _squares[i].color = ink;
            }
        }

        public int CodeAt(int cell) => _cells[cell]?.Motion.Code ?? -1;

        internal PieceMotion MotionAt(int cell) => _cells[cell]?.Motion;

        public void Show(Board b)
        {
            Array.Clear(_cells, 0, _cells.Length);
            foreach (PieceView p in _all) p.Motion.Hide();
            for (int i = 0; i < N * N; i++)
            {
                _cells[i] = _all[i];
                _all[i].Motion.Place(i % N, i / N, b[i]);
            }
        }

        public void Fill(Board b)
        {
            Show(b);
            for (int i = 0; i < N * N; i++)
            {
                int r = i / N, c = i % N;
                _cells[i].Motion.Fall(c, r - (N + 1), c, r, b[i], (N - 1 - r) + c);
            }
        }

        public void Morph(IReadOnlyList<int> cells, int code)
        {
            for (int i = 0; i < cells.Count; i++)
                _cells[cells[i]]?.Motion.Morph(code, BattleSkillSpec.Morph.First + i * BattleSkillSpec.Morph.Step);
        }

        public void ClearAll()
        {
            for (int i = 0; i < N * N; i++) _cells[i]?.Motion.BoxClear(i / N + i % N);
        }

        public void Swap(Move m)
        {
            int a = m.From(N), b = m.To(N);
            PieceView pa = _cells[a], pb = _cells[b];
            pa?.Motion.Slide(m.C2, m.R2);
            pb?.Motion.Slide(m.C1, m.R1);
            _cells[a] = pb;
            _cells[b] = pa;
            Deselect();
        }

        public List<(int cell, int code)> Clear(Wave w)
        {
            var list = new List<(int, int)>();
            foreach (int cell in w.Cleared)
            {
                PieceView p = _cells[cell];
                if (p == null) continue;
                list.Add((cell, p.Motion.Code));
                p.Motion.Clear(0);
                _cells[cell] = null;
            }
            return list;
        }

        public void Drop(Wave w)
        {
            foreach (Fall f in w.Falls)
            {
                PieceView p = _cells[f.From];
                if (p == null) continue;
                p.Motion.Fall(f.From % N, f.From / N, f.To % N, f.To / N, p.Motion.Code, 0);
                _cells[f.To] = p;
                _cells[f.From] = null;
            }
            List<(int cell, int start)> starts = BattlePacing.SpawnStarts(w, N);
            for (int i = 0; i < w.Spawns.Count; i++)
            {
                Spawn s = w.Spawns[i];
                PieceView p = TakeFree();
                p.Motion.Fall(s.Cell % N, starts[i].start, s.Cell % N, s.Cell / N, s.Value, 0);
                _cells[s.Cell] = p;
            }
        }

        PieceView TakeFree()
        {
            foreach (PieceView p in _all)
                if (p.Free && Array.IndexOf(_cells, p) < 0) return p;
            var extra = new PieceView(_pieces, _all.Count);
            _all.Add(extra);
            return extra;
        }

        public void Select(int cell)
        {
            Selected = cell;
            CursorAt(0, cell);
        }

        public void Deselect()
        {
            Selected = -1;
            _cursorOn = false;
            _arrowOn = false;
            _gliding = false;
        }

        public void CursorAt(int side, int cell)
        {
            _cursorSide = side;
            _cursorOn = true;
            _gliding = false;
            _arrowOn = false;
            _cursorX = _glideX = PieceMotion.CellX(cell % N);
            _cursorY = _glideY = PieceMotion.CellY(cell / N);
            _lastCell = cell;
        }

        public int LastCell => _lastCell;

        public void MobTurn() => CursorAt(1, _lastCell);

        /// <summary>Lượt về mình (cả lượt đầu trận): khung xanh đứng ở ô cuối, không cần chạm. Khác game gốc có chủ ý: game gốc chỉ giữ
        /// khung ở trận Bạch Hổ (sqmb.g == 1), trận thường ẩn tới lần chạm đầu.</summary>
        // docs/app/battle-screen.md#lượt-về-mình-không-con-trỏ
        public void MyTurn() => CursorAt(0, _lastCell);

        internal bool CursorOn => _cursorOn;
        internal int CursorSide => _cursorSide;

        public void Flash(int side) => _flashTimer.Restart(side);

        public void Glide(int side, int to)
        {
            if (!_cursorOn) CursorAt(side, _lastCell);
            _lastCell = to;
            _cursorSide = side;
            _gliding = true;
            _arrowOn = false;
            _glideX = PieceMotion.CellX(to % N);
            _glideY = PieceMotion.CellY(to / N);
        }

        public void Point(int side, Move m)
        {
            CursorAt(side, m.From(N));
            _arrowOn = true;
            _hintDir = Direction(m);
        }

        public void ShowHint(Move m)
        {
            _hintMove = m;
            _hintOn = true;
        }

        public void HideHint() => _hintOn = false;

        internal int HintPhase => _hintTick;
        internal int ArrowPhase => _cursorTick;
        internal bool Gliding => _gliding;

        static int Direction(Move m) => m.C2 > m.C1 ? 0 : m.C2 < m.C1 ? 2 : m.R2 > m.R1 ? 1 : 3;

        public void Step()
        {
            StepPieces();
            StepMarks();
        }

        // docs/app/battle-screen.md#nhịp-bước-của-hình-sqjv
        public void StepPieces()
        {
            foreach (PieceView p in _all) p.Motion.Step();
        }

        // docs/app/battle-screen.md#chạm-chọn-gợi-ý
        public void StepMarks()
        {
            _flashTimer.Step();
            if (_cursorOn && (_arrowOn || _gliding)) _cursorTick = (_cursorTick + 1) % BattleBoardSpec.Cursor.Loop;
            if (_hintOn) _hintTick = (_hintTick + 1) % BattleBoardSpec.Cursor.HintCycle;
            if (_gliding)
            {
                _cursorX = GlideStep(_cursorX, _glideX);
                _cursorY = GlideStep(_cursorY, _glideY);
                if (_cursorX == _glideX && _cursorY == _glideY) _gliding = false;
            }
        }

        internal static int GlideStep(int a, int b)
        {
            int d = Math.Abs(b - a);
            if (d == 0) return a;
            int step = Math.Max(BattleBoardSpec.Cursor.GlideMin, d / BattleBoardSpec.Cursor.GlideDivisor);
            return a < b ? Math.Min(b, a + step) : Math.Max(b, a - step);
        }

        public void Present(float alpha)
        {
            foreach (PieceView p in _all) p.Present(alpha);
            float flash = _flashTimer.Alpha;
            _frameRed.gameObject.SetActive(_cursorSide != 0 && flash < 1);
            _frame.gameObject.SetActive(_cursorSide == 0 && flash < 1);
            Image glow = _cursorSide == 0 ? _flash : _flashRed;
            (_cursorSide == 0 ? _flashRed : _flash).gameObject.SetActive(false);
            glow.gameObject.SetActive(flash > 0);
            glow.color = new Color(1, 1, 1, flash);
            SheetView cursor = _cursorSide == 0 ? _cursor : _cursorTheirs;
            RegionImage arrow = _cursorSide == 0 ? _arrow : _arrowTheirs;
            (_cursorSide == 0 ? _cursorTheirs : _cursor).Hide();
            (_cursorSide == 0 ? _arrowTheirs : _arrow).Hide();
            if (_cursorOn) cursor.Show(0, 0, _cursorX * 1f, _cursorY * 1f);
            else cursor.Hide();
            if (_cursorOn && _arrowOn)
            {
                (int x, int y, int transform, int anchor) a = ArrowAt(_cursorX, _cursorY, _hintDir, _cursorTick);
                arrow.Place(a.x, a.y, a.transform, a.anchor);
            }
            else arrow.Hide();
            if (_hintOn)
            {
                int from = _hintMove.From(N);
                int dir = Direction(_hintMove);
                int nudge = _hintTick < BattleBoardSpec.Cursor.HintSwitch ? BattleBoardSpec.Cursor.HintNear : BattleBoardSpec.Cursor.HintFar;
                _hint.Place(PieceMotion.CellX(from % N) + BattleBoardSpec.Cursor.HintDx[dir] * nudge, PieceMotion.CellY(from / N) + BattleBoardSpec.Cursor.HintDy[dir] * nudge,
                    BattleBoardSpec.Cursor.HintTransform[dir], BattleBoardSpec.Cursor.HintAnchor[dir]);
            }
            else _hint.Hide();
        }

        // docs/app/battle-screen.md#chạm-chọn-gợi-ý
        internal static (int x, int y, int transform, int anchor) ArrowAt(int x, int y, int dir, int tick)
        {
            bool near = tick < BattleBoardSpec.Cursor.ArrowSwitch;
            int dx = near ? BattleBoardSpec.Cursor.ArrowNearDx[dir] : BattleBoardSpec.Cursor.ArrowFarDx[dir];
            int dy = near ? BattleBoardSpec.Cursor.ArrowNearDy[dir] : BattleBoardSpec.Cursor.ArrowFarDy[dir];
            return (x + dx, y + dy, BattleBoardSpec.Cursor.ArrowTransform[dir], BattleBoardSpec.Cursor.ArrowAnchor[dir]);
        }

        sealed class RegionImage
        {
            readonly RawImage _image;
            readonly float _w, _h;
            readonly bool _ready;

            public RegionImage(Transform parent, string name, int sheet)
            {
                _image = UiKit.Node(name, parent).gameObject.AddComponent<RawImage>();
                _image.raycastTarget = false;
                _image.rectTransform.anchorMin = _image.rectTransform.anchorMax = _image.rectTransform.pivot = new Vector2(0, 1);
                FxSheet fx = BattleArt.Load() != null ? BattleArt.Load().Fx(sheet) : null;
                FxAction action = fx?.Action(0);
                Texture2D tex = BattleArt.Load() != null ? BattleArt.Load().Picture(sheet) : null;
                if (action != null && action.Steps.Length > 0 && action.Steps[0].Length > 0 && tex != null)
                {
                    FxFrame f = fx.Frames[action.Steps[0][0].Frame];
                    _ready = true;
                    _w = f.Width / (float)BattleViewSpec.SheetDivisor;
                    _h = f.Height / (float)BattleViewSpec.SheetDivisor;
                    _image.texture = tex;
                    _image.uvRect = new Rect(f.X / (float)tex.width, 1 - (f.Y + f.Height) / (float)tex.height, f.Width / (float)tex.width, f.Height / (float)tex.height);
                }
                _image.gameObject.SetActive(false);
            }

            public void Place(int x, int y, int transform, int anchor)
            {
                if (!_ready)
                {
                    Hide();
                    return;
                }
                (float px, float py, float angle) = DrawRegion.Place(x, y, _w, _h, transform, anchor);
                RectTransform rt = _image.rectTransform;
                rt.sizeDelta = new Vector2(_w, _h) * HudStageSpec.Scale;
                rt.anchoredPosition = new Vector2(px, -py) * HudStageSpec.Scale;
                rt.localEulerAngles = new Vector3(0, 0, angle);
                _image.gameObject.SetActive(true);
            }

            public void Hide() => _image.gameObject.SetActive(false);
        }

        public int CellAt(Vector2 screen, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, cam, out Vector2 local)) return -1;
            Rect r = _root.rect;
            float fx = (local.x - r.xMin) / r.width, fy = (r.yMax - local.y) / r.height;
            if (fx < 0 || fy < 0 || fx >= 1 || fy >= 1) return -1;
            return (int)(fy * N) * N + (int)(fx * N);
        }

        internal void Down(int cell)
        {
            if (cell < 0 || CanTouch == null || !CanTouch()) return;
            if (Selected >= 0 && Adjacent(Selected, cell))
            {
                Move m = new Move(Selected / N, Selected % N, cell / N, cell % N);
                Deselect();
                Swiped?.Invoke(m);
                return;
            }
            Select(cell);
        }

        internal void Drag(int cell)
        {
            if (Selected < 0 || cell < 0 || cell == Selected || CanTouch == null || !CanTouch()) return;
            Move m = DragMove(Selected, cell);
            Deselect();
            Swiped?.Invoke(m);
        }

        internal static Move DragMove(int from, int to)
        {
            int dr = to / N - from / N, dc = to % N - from % N;
            int r2 = from / N, c2 = from % N;
            if (Math.Abs(dr) > Math.Abs(dc)) r2 += Math.Sign(dr);
            else c2 += Math.Sign(dc);
            return new Move(from / N, from % N, r2, c2);
        }

        static bool Adjacent(int a, int b) => Math.Abs(a / N - b / N) + Math.Abs(a % N - b % N) == 1;

        sealed class BoardInput : MonoBehaviour, IPointerDownHandler, IDragHandler
        {
            public BoardView Board;

            public void OnPointerDown(PointerEventData e) => Board?.Down(Board.CellAt(e.position, e.pressEventCamera));

            public void OnDrag(PointerEventData e) => Board?.Drag(Board.CellAt(e.position, e.pressEventCamera));
        }
    }
}
