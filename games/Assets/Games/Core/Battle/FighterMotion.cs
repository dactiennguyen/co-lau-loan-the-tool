using System;
using Games.Core.Art;
using Games.Core.Specs;
using F = Games.Core.Specs.BattleFighterSpec;

namespace Games.Core.Battle
{
    public sealed class FighterMotion
    {
        readonly Func<int, int> _length;
        readonly Func<int, bool> _loops;
        readonly Func<int, int> _rand;
        readonly int _motions;
        int _homeX, _homeY;
        int _g, _delay, _pending, _speedX, _speedY, _targetX, _targetY, _hop, _lastStep, _dodgeX = F.Away;
        bool _forward, _miss, _block, _heavy, _dodging, _sounded;
        int _playerMotion;

        public readonly bool IsMob;
        public readonly int Side;
        public int X, Y, W, H;
        public int State { get; private set; }
        public int Tick { get; private set; }
        public int BallTick { get; private set; } = -1;
        public bool FacingAway { get; private set; }
        public FighterMotion Opponent;
        public bool Roars;

        public event Action<string> Sound;
        public event Action<int> Effect;
        public event Action<string> Text;
        public event Action<int> StateSet;
        public event Action Heavy;

        public FighterMotion(bool mob, int side, int x, int y, int w, int h, Func<int, int> length = null, int motions = 0, Func<int, bool> loops = null,
            Func<int, int> rand = null)
        {
            _loops = loops;
            _rand = rand;
            IsMob = mob;
            Side = side;
            W = w;
            H = h;
            _length = length;
            _motions = motions;
            Place(x, y);
            if (mob) Tick = F.MobStartTick;
            else
            {
                _playerMotion = PlayerMotion(State, _forward);
                Tick = StandStart();
            }
        }

        public void Place(int x, int y)
        {
            X = _homeX = x;
            Y = _homeY = y;
        }

        public void Shift(int dx, int dy)
        {
            X += dx;
            Y += dy;
            _homeX += dx;
            _homeY += dy;
        }

        public int HomeX => _homeX;
        public int HomeY => _homeY;

        // docs/app/battle-fighters.md#đổi-trạng-thái
        public int Motion => IsMob ? State : _playerMotion;

        public static int PlayerMotion(int state, bool forward) => state switch
        {
            F.Swing => F.Player.SwingMotion,
            F.Hurt or F.Hurt2 => F.Player.HurtMotion,
            F.Down => F.Player.DownMotion,
            F.Cast => F.Player.CastMotion,
            F.Back => F.Player.BackMotion,
            F.Lunge or F.Dodge => forward ? F.Player.LungeMotion : F.Player.BackMotion,
            _ => F.Player.StandMotion,
        };

        public static int[] PlayerSteps(int motion) => motion switch
        {
            F.Player.SwingMotion => F.Player.Swing,
            F.Player.LungeMotion => F.Player.Lunge,
            F.Player.HurtMotion => F.Player.Hurt,
            F.Player.BackMotion => F.Player.Back,
            F.Player.DownMotion => F.Player.Down,
            F.Player.CastMotion => F.Player.Cast,
            _ => MotionSpec.Stand,
        };

        int Length(int motion) => IsMob ? (_length?.Invoke(motion) ?? 1) : PlayerSteps(motion).Length;

        bool AtEnd => Tick >= Length(Motion) - 1;

        bool Loops(int motion) => !IsMob || _loops == null || _loops(motion);

        void Advance()
        {
            int length = Math.Max(1, Length(Motion));
            Tick = Loops(Motion) ? (Tick + 1) % length : Math.Min(Tick + 1, length - 1);
        }

        public static (int action, int entry) RageAt(int tick, Func<int, int> length)
        {
            if (tick < 0) return (-1, -1);
            for (int action = 0; action <= F.Rage.LastAction; action++)
            {
                int shown = length(action) - 1;
                if (shown < 0) break;
                if (tick < shown) return (action, tick);
                tick -= shown;
            }
            return (-1, -1);
        }

        public static (float x, float y) RageFrontTopLeft(float x, float y, float w, float h, int anchor, bool turned)
        {
            if ((anchor & FxAction.HCenter) != 0) x -= w / 2;
            else if ((anchor & FxAction.Right) != 0) x -= w;
            if ((anchor & FxAction.VCenter) != 0) y -= h / 2;
            else if ((anchor & FxAction.Bottom) != 0) y -= h;
            return turned ? (x + w - h, y) : (x, y);
        }

        public static (float x, float y) RageSpot(float x, float y, int[] spot, int frameH) => (x + spot[0], y + spot[1] - spot[4] * frameH);

        public static bool RageFront(int action, int entry) => action == F.Rage.FrontAction && entry >= F.Rage.FrontFrom && entry <= F.Rage.FrontTo;

        public static (int x, int y) BallAt(int boxX, int boxTop, int boxW, int ballW, bool mirrored) =>
            (mirrored ? boxX + boxW - ballW + F.Ball.Right : boxX - F.Ball.Left, boxTop + F.Ball.Drop);

        public bool Leading => State == F.Swing || State == F.Lunge || State == F.Back;

        public bool Busy => State != F.Idle && State != F.Down;

        // docs/app/battle-screen.md#hết-trận-dòng-thời-gian
        public bool Settled => State == F.Idle || State == F.Cast;

        public static int Speed(int a, int b, int n) => Math.Abs(b - a) <= n ? 1 : Math.Abs(b - a) / n;

        // docs/app/battle-fighters.md#đổi-trạng-thái
        int StandStart() => _rand != null ? _rand(PlayerSteps(F.Player.StandMotion).Length) : 0;

        void Set(int state)
        {
            if (!IsMob || state != State) Tick = 0;
            State = state;
            if (!IsMob)
            {
                _playerMotion = PlayerMotion(state, _forward);
                _delay = 0;
                _pending = 0;
                if (state == F.Idle) Tick = StandStart();
            }
            StateSet?.Invoke(state);
        }

        void Dash()
        {
            _sounded = false;
            Sound?.Invoke(F.Fx.Dash);
            if (Roars) Sound?.Invoke(F.Fx.Roar);
        }

        // docs/app/battle-fighters.md#âm-thanh
        public static bool RoarsFor(string name) => name != null && name.Trim().StartsWith(F.Fx.RoarName, StringComparison.Ordinal);

        // docs/app/battle-fighters.md#âm-thanh
        void SwingStart()
        {
            _sounded = false;
            _lastStep = 0;
            Sound?.Invoke(F.Fx.Swing);
        }

        void SwingStep()
        {
            if (Tick < _lastStep) SwingStart();
            _lastStep = Tick;
        }

        public void Attack(FighterMotion target, int hits, bool miss, bool block, bool heavy, bool rage, bool slash)
        {
            Opponent = target;
            bool idle = _delay < 1 && (IsMob || State == F.Idle || State == F.Cast);
            int mid = target.X + target.W / 2;
            _miss = miss;
            _block = block;
            _heavy = _heavy || heavy;
            if (IsMob)
            {
                _targetX = Side == 1 ? mid - F.MobReach : mid - W;
                _speedX = Speed(_targetX, X, F.Steps);
                _targetY = target.Y;
                _speedY = Speed(_targetY, Y, F.MobRiseSteps);
            }
            else
            {
                _targetX = Side == 1 ? mid : mid - W;
                _targetY = target.Y;
                if (idle)
                {
                    _speedX = Math.Max(F.PlayerMinSpeed, Speed(_targetX, X, F.Steps));
                    _speedY = Speed(_targetY, Y, F.Steps);
                }
            }
            _g = Math.Max(hits, F.MinHits);
            _forward = true;
            if (IsMob) FacingAway = false;
            if (rage || (slash && !IsMob))
            {
                Effect?.Invoke(rage ? F.Fx.Rage : F.Flags.Slash);
                _delay = F.Delay;
                _pending = F.Lunge;
            }
            else if (idle)
            {
                Dash();
                Set(F.Lunge);
            }
        }

        public void Hit(bool miss, bool block)
        {
            if (miss)
            {
                if (_dodgeX != F.Away)
                {
                    _dodging |= IsMob;
                    return;
                }
                Text?.Invoke(F.Fx.Miss);
                int step = IsMob ? F.MobDodge : F.PlayerDodge;
                _dodging |= IsMob;
                _dodgeX = X;
                _targetX = Side == 0 ? X - step : X + step;
                _speedX = IsMob ? F.MobDodgeSpeed : F.PlayerDodgeSpeed;
                _forward = false;
                if (!IsMob) Set(F.Dodge);
                return;
            }
            if (block && !IsMob)
            {
                Effect?.Invoke(F.Fx.Shield);
                Text?.Invoke(F.Fx.Block);
                return;
            }
            if (!IsMob) Set(F.Hurt);
            else if (_motions >= F.MobHurtMinMotions) Set(F.Hurt);
        }

        // docs/app/battle-fighters.md#thua
        public void Die()
        {
            if (IsMob && _motions < F.MobDownMinMotions) return;
            Set(F.Down);
        }

        public void Cast()
        {
            if (IsMob) return;
            BallTick = 0;
            Set(F.Cast);
        }

        void Impact()
        {
            if (!_sounded)
            {
                _sounded = true;
                Sound?.Invoke(_miss ? F.Fx.HitMiss : _block ? F.Fx.HitBlock : _heavy ? F.Fx.HitHeavy : F.Fx.Hit);
            }
            if (_heavy) Heavy?.Invoke();
            _heavy = false;
            Opponent?.Hit(_miss, _block);
        }

        bool MoveX(int to, int speed)
        {
            X = X < to ? Math.Min(to, X + speed) : Math.Max(to, X - speed);
            return X == to;
        }

        bool MoveTo(int tx, int ty, int sx, int sy)
        {
            bool ax = MoveX(tx, sx);
            Y = Y < ty ? Math.Min(ty, Y + sy) : Math.Max(ty, Y - sy);
            return ax && Y == ty;
        }

        public void Step()
        {
            if (_g > 0) _g--;
            if (_delay > 0 && --_delay == 0 && _pending == F.Lunge)
            {
                _pending = 0;
                Dash();
                Set(F.Lunge);
            }
            if (BallTick >= 0 && ++BallTick >= F.Ball.Ticks) BallTick = -1;
            if (IsMob) StepMob();
            else StepPlayer();
            Advance();
        }

        void StepPlayer()
        {
            switch (State)
            {
                case F.Swing:
                    SwingStep();
                    if (Tick == Length(Motion) - F.ImpactFromEnd) Impact();
                    if (AtEnd && _g == 0) GoHome();
                    break;
                case F.Lunge when _forward:
                    if (MoveTo(_targetX, _targetY, _speedX, _speedY)) { SwingStart(); Set(F.Swing); }
                    break;
                case F.Lunge:
                case F.Back:
                    Y = _homeY + (_hop < F.Hop.Length ? F.Hop[_hop++] : 0);
                    if (MoveX(_homeX, _speedX)) { Y = _homeY; Set(F.Idle); }
                    break;
                case F.Hurt:
                    if (AtEnd) Set(F.Idle);
                    break;
                case F.Cast:
                    if (BallTick < 0) Set(F.Idle);
                    break;
                case F.Dodge when !_forward:
                    if (MoveX(_targetX, _speedX)) { _forward = true; Set(F.Dodge); _targetX = _dodgeX; _speedX = F.PlayerDodgeSpeed; }
                    else if (_speedX >= F.SpeedFloor) _speedX -= F.SpeedStep;
                    break;
                case F.Dodge:
                    if (MoveX(_targetX, _speedX)) { Set(F.Idle); _dodgeX = F.Away; }
                    break;
            }
        }

        void GoHome()
        {
            _g--;
            _hop = 0;
            _speedX = Speed(_homeX, X, F.Steps);
            _forward = false;
            if (IsMob)
            {
                FacingAway = true;
                Set(F.Lunge);
            }
            else
            {
                _speedY = Speed(_homeY, Y, F.Steps);
                Set(F.Back);
            }
        }

        void StepMob()
        {
            switch (State)
            {
                case F.Swing:
                    SwingStep();
                    if (Tick == 0) Impact();
                    if (AtEnd && _g == 0) GoHome();
                    break;
                case F.Lunge:
                case F.Back:
                    if (_forward)
                    {
                        if (MoveTo(_targetX, _targetY, _speedX, _speedY)) { SwingStart(); Set(F.Swing); }
                    }
                    else if (MoveTo(_homeX, _homeY, _speedX, _speedY))
                    {
                        FacingAway = false;
                        Set(F.Idle);
                    }
                    break;
                case F.Hurt:
                    if (AtEnd) Set(F.Idle);
                    break;
            }
            StepDodge();
        }

        // docs/app/battle-fighters.md#quái-né
        void StepDodge()
        {
            if (!_dodging) return;
            if (!_forward)
            {
                if (MoveX(_targetX, _speedX)) { _targetX = _dodgeX; _forward = true; _speedX = F.MobDodgeSpeed; }
                else if (_speedX >= F.SpeedFloor) _speedX -= F.SpeedStep;
            }
            else if (MoveX(_targetX, _speedX))
            {
                Set(F.Idle);
                _dodgeX = F.Away;
                _dodging = false;
            }
        }
    }
}
