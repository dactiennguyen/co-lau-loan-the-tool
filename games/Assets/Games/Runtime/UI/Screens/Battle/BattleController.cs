using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Specs;
using Games.UI.Specs;

namespace Games.UI.Screens
{
    sealed class BattleController : IBattleStage
    {
        readonly BattleStart _start;
        readonly IBattleSource _source;
        readonly BattleStage _view;
        readonly System.Random _rng;
        int _mobCell = -1;
        int _clockStart = -1;
        bool _left;

        public readonly BattleFlow Flow;
        public event Action Left;
        public bool Finished { get; private set; }

        public BattleController(BattleStart start, IBattleSource source, BattleStage view, System.Random rng)
        {
            _start = start;
            _source = source;
            _view = view;
            _rng = rng;
            Flow = new BattleFlow(this, start, rng);
            view.Board.Swiped += m => Flow.TryMove(m);
            view.Board.CanTouch = () => Flow.AcceptsInput;
            if (source != null)
            {
                source.Turn += OnTurn;
                source.Moved += OnMoved;
            }
        }

        public BattleStart Start => _start;

        void OnTurn(bool mine) => Flow.OnTurn(mine);

        void OnMoved(MoveResult r) => Flow.OnResult(r);

        public void Begin()
        {
            _view.Board.Show(Flow.Board);
            Flow.Begin();
            _source?.Join();
        }

        public void Detach()
        {
            if (_source == null) return;
            _source.Turn -= OnTurn;
            _source.Moved -= OnMoved;
        }

        public void Step()
        {
            _source?.Tick();
            Flow.Tick();
            _view.Step();
            if (_clockStart >= 0) _view.Clock.Run(Flow.TurnLeftMs);
        }

        public void Present(float alpha) => _view.Present(alpha);

        public void SetAuto(bool on) => Flow.SetAuto(on);

        public bool Cast(int skill) => Flow.TryCast(skill);

        public void Surrender()
        {
            if (Finished) return;
            _source?.Surrender();
            Leave();
        }

        public void FillBoard(Board board) => _view.Board.Fill(board);

        public void ClearBoard(Board board) => _view.Board.ClearAll();

        public void SwapPieces(Move move) => _view.Board.Swap(move);

        public void SwapBack(Move move) => _view.Board.Swap(move);

        public void ClearWave(Wave wave, int index, int side)
        {
            List<(int cell, int code)> cleared = _view.Board.Clear(wave);
            float sx = 0, sy = 0;
            foreach ((int cell, int code) in cleared)
            {
                (float x, float y) = _view.Board.CellCenter(cell);
                sx += x;
                sy += y;
                int kind = Piece.KindIndex((short)code);
                (float tx, float ty) = _view.CrystalTarget(side, kind);
                _view.Effects.Fly(x, y, tx, ty, kind);
                if (code == BattleBoardSpec.FireSwordCode)
                    _view.Effects.Explode(BattleBoardSpec.Fire.Sheets[BattleBoardSpec.Fire.Variant], x, y, BattleViewSpec.Open.ExplosionDelay);
            }
            if (cleared.Count > 0 && index + 1 >= BattleParticleSpec.ComboFirst)
                _view.Effects.Combo(index + 1, sx / cleared.Count, sy / cleared.Count);
        }

        public void DropWave(Wave wave) => _view.Board.Drop(wave);

        public void ShowTurn(int side, bool changed)
        {
            _view.TurnBanner.Show(side == 0 ? BattleBannerSpec.Mine : BattleBannerSpec.Theirs);
            if (_view.Notice.Kind == BattleBannerSpec.Waiting) _view.Notice.Hide();
            _view.Buttons.SetEnabled(side == 0);
        }

        public void ClockStarted(int startTick, int turnMs)
        {
            _clockStart = startTick;
            _view.Clock.Run(Flow.TurnLeftMs);
        }

        public void ClockStopped()
        {
            _clockStart = -1;
            _view.Clock.Stop();
        }

        public void ShowHint(Move move) => _view.Board.ShowHint(move);

        public void HideHint() => _view.Board.HideHint();

        public void ApplyUnits(MoveResult r)
        {
            Fighter actor = _start.Side(r.Side), target = _start.Side(1 - r.Side);
            bool full = actor.PowerFull;
            int dealt = 0;
            foreach (UnitChange u in r.Units)
            {
                Fighter f = u.Id == _start.Player.Id ? _start.Player : u.Id == _start.Opponent.Id ? _start.Opponent : null;
                if (f == null) continue;
                if (u.Hp != UnitChange.Same) f.Hp = u.Hp;
                if (u.Mana != UnitChange.Same) f.Mana = u.Mana;
                if (u.Power != UnitChange.Same) f.Power = u.Power;
                if (f == actor && u.Damage >= 1) dealt = u.Damage;
            }
            _view.Panel(0).Set(_start.Player);
            _view.Panel(1).Set(_start.Opponent);
            if (dealt >= 1)
            {
                FighterView a = _view.Fighter(r.Side), t = _view.Fighter(1 - r.Side);
                if (r.Skill <= 0) a.Lunge((int)(t.Box.x + t.Box.w / 2));
                (float x, float y, float w, float h) box = t.Box;
                _view.Effects.Damage(1 - r.Side, BattleNumbers.Damage(dealt), BattleNumbers.ColorRow(r.ColorFlag, full, -dealt), box.x + box.w / 2, box.y);
            }
            if (r.End && target.Hp <= 0 && target.IsMob) _view.Fighter(1 - r.Side).Die();
            else if (r.End && actor.Hp <= 0 && actor.IsMob) _view.Fighter(r.Side).Die();
        }

        public void ShowEnd(bool won)
        {
            Finished = true;
            _view.End.Show(won);
        }

        public void ShowNoMoves() => _view.Notice.Show(BattleBannerSpec.NoMove);

        public void Leave()
        {
            if (_left) return;
            _left = true;
            Finished = true;
            Left?.Invoke();
        }

        public void MobGlide(Move move)
        {
            int from = move.From(BattleBoardSpec.Grid);
            if (_mobCell < 0) _mobCell = from;
            _view.Board.Glide(1, _mobCell, from);
            _mobCell = from;
        }

        public void MobCursor(Move move) => _view.Board.Point(1, move);

        public void Waiting(bool on) { }

        public void Sound(string key) => Bu.Play(key);

        public void SendSwap(Move move) => _source?.Swap(move);

        public void SendSkill(int skill) => _source?.UseSkill(skill);

        public void CastSkill(MoveResult result) => _view.Skills.Cast(result);

        public void RequestMobMove() => _source?.RequestMobMove();
    }
}
