using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Specs;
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
        readonly Image _frame, _frameRed;
        readonly PieceView[] _cells = new PieceView[N * N];
        readonly List<PieceView> _all = new List<PieceView>();
        readonly SheetView _cursor, _arrow, _hint, _cursorTheirs, _arrowTheirs;
        readonly RectTransform _arrowPivot, _hintPivot;
        readonly BoardInput _input;
        int _cursorSide, _cursorX, _cursorY, _glideX, _glideY, _cursorTick, _hintTick;
        bool _cursorOn, _gliding, _arrowOn;
        int _hintDir;
        Move _hintMove;
        bool _hintOn;

        public int X { get; private set; }
        public int Y { get; private set; }
        public int U { get; private set; }
        public float Zoom => BattleGeometry.Zoom(U);
        public int Selected { get; private set; } = -1;
        public event Action<Move> Swiped;
        public Func<bool> CanTouch;

        public BoardView(Transform parent, int x, int y, int u, int pad)
        {
            _checker = Bu.Node(parent, "Checker", 0, 0, N * Cell, N * Cell);
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                {
                    Image sq = Bu.Sprite(_checker, $"Square {r},{c}", null, c * Cell, r * Cell, Cell, Cell);
                    sq.color = new Color(0, 0, 0, BattleGeometry.CheckerAlpha(r, c));
                }
            _frame = Bu.Nine(parent, "Frame", BattleViewSpec.BoardFrame, BattleLayoutSpec.Frame.Slice, 0, 0, 0, 0);
            _frameRed = Bu.Nine(parent, "Frame Red", BattleViewSpec.BoardFrameRed, BattleLayoutSpec.Frame.Slice, 0, 0, 0, 0);
            _frameRed.gameObject.SetActive(false);
            _root = Bu.Node(parent, "Board");
            _root.gameObject.AddComponent<RectMask2D>();
            Image hit = UiKit.Image("Hit", _root, new Color(0, 0, 0, 0));
            UiKit.Stretch(hit.rectTransform);
            _input = hit.gameObject.AddComponent<BoardInput>();
            _input.Board = this;
            _grid = Bu.Node(_root, "Grid", 0, 0, N * Cell, N * Cell);
            _pieces = Bu.Node(_grid, "Pieces");
            for (int i = 0; i < N * N; i++) _all.Add(new PieceView(_pieces, i));
            _cursor = new SheetView(_grid, "Cursor", BattleViewSpec.CursorSheetMine, BattleViewSpec.SheetDivisor);
            _arrowPivot = Bu.Node(_grid, "ArrowPivot");
            _arrow = new SheetView(_arrowPivot, "Arrow", BattleViewSpec.ArrowMine, BattleViewSpec.SheetDivisor);
            _cursorTheirs = new SheetView(_grid, "Cursor Theirs", BattleViewSpec.CursorSheetTheirs, BattleViewSpec.SheetDivisor);
            _arrowTheirs = new SheetView(_arrowPivot, "Arrow Theirs", BattleViewSpec.ArrowTheirs, BattleViewSpec.SheetDivisor);
            _hintPivot = Bu.Node(_grid, "HintPivot");
            _hint = new SheetView(_hintPivot, "Hint", BattleViewSpec.ArrowMine, BattleViewSpec.SheetDivisor);
            _cursor.Hide();
            _arrow.Hide();
            _hint.Hide();
            _cursorTheirs.Hide();
            _arrowTheirs.Hide();
            Layout(x, y, u, pad);
        }

        public void Layout(int x, int y, int u, int pad)
        {
            X = x;
            Y = y;
            U = u;
            float side = N * u;
            Bu.Box(_frame.rectTransform, x - pad, y - pad, side + 2 * pad, side + 2 * pad);
            Bu.Box(_frameRed.rectTransform, x - pad, y - pad, side + 2 * pad, side + 2 * pad);
            Bu.Box(_root, x, y, side, side);
            _grid.localScale = new Vector3(Zoom, Zoom, 1);
            Bu.At(_checker, x, y);
            _checker.localScale = _grid.localScale;
        }

        public RectTransform Root => _root;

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

        public int CodeAt(int cell) => _cells[cell]?.Motion.Code ?? -1;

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
            List<(int cell, int start)> starts = BattleFlow.SpawnStarts(w, N);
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
        }

        public void CursorAt(int side, int cell)
        {
            _cursorSide = side;
            _cursorOn = true;
            _gliding = false;
            _arrowOn = false;
            _cursorX = _glideX = PieceMotion.CellX(cell % N);
            _cursorY = _glideY = PieceMotion.CellY(cell / N);
        }

        public void Glide(int side, int from, int to)
        {
            if (!_cursorOn) CursorAt(side, from);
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
            _hintTick = 0;
        }

        public void HideHint() => _hintOn = false;

        static int Direction(Move m) => m.C2 > m.C1 ? 0 : m.C2 < m.C1 ? 2 : m.R2 > m.R1 ? 1 : 3;

        public void Step()
        {
            foreach (PieceView p in _all) p.Motion.Step();
            _cursorTick = (_cursorTick + 1) % BattleBoardSpec.Cursor.Loop;
            _hintTick = (_hintTick + 1) % BattleBoardSpec.Cursor.HintCycle;
            if (_gliding)
            {
                _cursorX = GlideStep(_cursorX, _glideX);
                _cursorY = GlideStep(_cursorY, _glideY);
                if (_cursorX == _glideX && _cursorY == _glideY) _gliding = false;
            }
        }

        static int GlideStep(int a, int b)
        {
            int d = Math.Abs(b - a);
            if (d == 0) return a;
            int step = Math.Max(BattleBoardSpec.Cursor.GlideMin, d / BattleBoardSpec.Cursor.GlideDivisor);
            return a < b ? Math.Min(b, a + step) : Math.Max(b, a - step);
        }

        public void Present(float alpha)
        {
            foreach (PieceView p in _all) p.Present(alpha);
            _frameRed.gameObject.SetActive(_cursorSide != 0);
            _frame.gameObject.SetActive(_cursorSide == 0);
            SheetView cursor = _cursorSide == 0 ? _cursor : _cursorTheirs, arrow = _cursorSide == 0 ? _arrow : _arrowTheirs;
            (_cursorSide == 0 ? _cursorTheirs : _cursor).Hide();
            (_cursorSide == 0 ? _arrowTheirs : _arrow).Hide();
            if (_cursorOn) cursor.Show(0, 0, _cursorX * 1f, _cursorY * 1f);
            else cursor.Hide();
            if (_cursorOn && _arrowOn) PlaceArrow(_arrowPivot, arrow, _cursorX, _cursorY, _hintDir, _cursorTick);
            else arrow.Hide();
            if (_hintOn)
            {
                int from = _hintMove.From(N);
                PlaceArrow(_hintPivot, _hint, PieceMotion.CellX(from % N), PieceMotion.CellY(from / N), Direction(_hintMove), _hintTick);
            }
            else _hint.Hide();
        }

        static readonly float[] Angles = { 0, -90, 180, 90 };
        static readonly int[] Dx = { 1, 0, -1, 0 }, Dy = { 0, 1, 0, -1 };

        static void PlaceArrow(RectTransform pivot, SheetView view, int x, int y, int dir, int tick)
        {
            int nudge = tick < BattleBoardSpec.Cursor.HintSwitch ? BattleBoardSpec.Cursor.HintNear : BattleBoardSpec.Cursor.HintFar;
            Bu.At(pivot, x + Dx[dir] * nudge, y + Dy[dir] * nudge);
            pivot.localEulerAngles = new Vector3(0, 0, Angles[dir]);
            view.Show(0, 0, 0, 0);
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
            int dr = cell / N - Selected / N, dc = cell % N - Selected % N;
            int r2 = Selected / N, c2 = Selected % N;
            if (Math.Abs(dc) >= Math.Abs(dr)) c2 += Math.Sign(dc);
            else r2 += Math.Sign(dr);
            Move m = new Move(Selected / N, Selected % N, r2, c2);
            Deselect();
            Swiped?.Invoke(m);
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
