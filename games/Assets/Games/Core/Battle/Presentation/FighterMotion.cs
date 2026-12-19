using System;
using System.Collections.Generic;
using Games.Core.Art;

namespace Games.Core.Battle.Presentation
{
    public sealed class FighterMotion
    {
        readonly Func<int, int>? _length;
        readonly Func<int, bool>? _loops;
        readonly Func<int, int>? _rand;
        readonly int _motions;
        int _homeX, _homeY;
        int _hitsLeft, _delay, _pending, _speedX, _speedY, _targetX, _targetY, _hop, _lastStep, _throwLoops, _dodgeX = BattleFighterSpec.Away;
        bool _forward, _miss, _block, _heavy, _dodging, _sounded;
        int _playerMotion;

        public readonly bool IsMob;
        public readonly int Side;
        public int X, Y, W, H;
        public int State { get; private set; }
        public int Tick { get; private set; }
        public int BallTick { get; private set; } = -1;
        public bool FacingAway { get; private set; }
        public FighterMotion? Opponent;
        public bool Roars;

        public event Action<string>? Sound;
        public event Action<int>? Effect;
        public event Action<string>? Text;
        public event Action<int>? StateSet;
        public event Action? Heavy;

        /// <summary>
        /// Bản làm lại (khác game gốc, 18/12): quái bắt đầu một vòng vung mà cuối vòng sẽ trúng (<see cref="Impact"/>): số tick tới
        /// lúc trúng và có nổ ở người chơi không (trượt thì không). <c>FighterView</c> ném động tác 5 của tấm quái theo đó
        /// (docs/app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6).
        /// </summary>
        public event Action<int, bool>? Throw;

        public FighterMotion(bool mob, int side, int x, int y, int w, int h, Func<int, int>? length = null, int motions = 0, Func<int, bool>? loops = null,
            Func<int, int>? rand = null)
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
            if (mob) Tick = BattleFighterSpec.MobStartTick;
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
            BattleFighterSpec.Swing => BattleFighterSpec.Player.SwingMotion,
            BattleFighterSpec.Hurt or BattleFighterSpec.Hurt2 => BattleFighterSpec.Player.HurtMotion,
            BattleFighterSpec.Down => BattleFighterSpec.Player.DownMotion,
            BattleFighterSpec.Cast => BattleFighterSpec.Player.CastMotion,
            BattleFighterSpec.Back => BattleFighterSpec.Player.BackMotion,
            BattleFighterSpec.Lunge or BattleFighterSpec.Dodge => forward ? BattleFighterSpec.Player.LungeMotion : BattleFighterSpec.Player.BackMotion,
            _ => BattleFighterSpec.Player.StandMotion,
        };

        public static IReadOnlyList<int> PlayerSteps(int motion) => motion switch
        {
            BattleFighterSpec.Player.SwingMotion => BattleFighterSpec.Player.Swing,
            BattleFighterSpec.Player.LungeMotion => BattleFighterSpec.Player.Lunge,
            BattleFighterSpec.Player.HurtMotion => BattleFighterSpec.Player.Hurt,
            BattleFighterSpec.Player.BackMotion => BattleFighterSpec.Player.Back,
            BattleFighterSpec.Player.DownMotion => BattleFighterSpec.Player.Down,
            BattleFighterSpec.Player.CastMotion => BattleFighterSpec.Player.Cast,
            _ => MotionSpec.Stand,
        };

        int Length(int motion) => IsMob ? (_length?.Invoke(motion) ?? 1) : PlayerSteps(motion).Count;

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
            for (int action = 0; action <= BattleFighterSpec.Rage.LastAction; action++)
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

        public static (float x, float y) RageSpot(float x, float y, IReadOnlyList<int> spot, int frameH) => (x + spot[0], y + spot[1] - spot[4] * frameH);

        public static bool RageFront(int action, int entry) => action == BattleFighterSpec.Rage.FrontAction && entry >= BattleFighterSpec.Rage.FrontFrom && entry <= BattleFighterSpec.Rage.FrontTo;

        public static (int x, int y) BallAt(int boxX, int boxTop, int boxW, int ballW, bool mirrored) =>
            (mirrored ? boxX + boxW - ballW + BattleFighterSpec.Ball.Right : boxX - BattleFighterSpec.Ball.Left, boxTop + BattleFighterSpec.Ball.Drop);

        public bool Leading => State == BattleFighterSpec.Swing || State == BattleFighterSpec.Lunge || State == BattleFighterSpec.Back;

        public bool Busy => State != BattleFighterSpec.Idle && State != BattleFighterSpec.Down;

        // docs/app/battle-screen.md#hết-trận-dòng-thời-gian
        public bool Settled => State == BattleFighterSpec.Idle || State == BattleFighterSpec.Cast;

        public static int Speed(int a, int b, int n) => Math.Abs(b - a) <= n ? 1 : Math.Abs(b - a) / n;

        // docs/app/battle-fighters.md#đổi-trạng-thái
        int StandStart() => _rand != null ? _rand(PlayerSteps(BattleFighterSpec.Player.StandMotion).Count) : 0;

        void Set(int state)
        {
            if (!IsMob || state != State) Tick = 0;
            State = state;
            if (!IsMob)
            {
                _playerMotion = PlayerMotion(state, _forward);
                _delay = 0;
                _pending = 0;
                if (state == BattleFighterSpec.Idle) Tick = StandStart();
            }
            StateSet?.Invoke(state);
        }

        void Dash()
        {
            _sounded = false;
            Sound?.Invoke(BattleFighterSpec.Fx.Dash);
            if (Roars) Sound?.Invoke(BattleFighterSpec.Fx.Roar);
        }

        // docs/app/battle-fighters.md#âm-thanh
        public static bool RoarsFor(string name) => name != null && name.Trim().StartsWith(BattleFighterSpec.Fx.RoarName, StringComparison.Ordinal);

        // docs/app/battle-fighters.md#âm-thanh
        void SwingStart()
        {
            _sounded = false;
            _lastStep = 0;
            Sound?.Invoke(BattleFighterSpec.Fx.Swing);
        }

        void SwingStep()
        {
            if (Tick < _lastStep) SwingStart();
            _lastStep = Tick;
        }

        public void Attack(FighterMotion target, int hits, bool miss, bool block, bool heavy, bool rage, bool slash)
        {
            Opponent = target;
            bool idle = _delay < 1 && (IsMob || State == BattleFighterSpec.Idle || State == BattleFighterSpec.Cast);
            int mid = target.X + target.W / 2;
            _miss = miss;
            _block = block;
            _heavy = _heavy || heavy;
            if (IsMob)
            {
                _targetX = Side == 1 ? mid - BattleFighterSpec.MobReach : mid - W;
                _speedX = Speed(_targetX, X, BattleFighterSpec.Steps);
                _targetY = target.Y;
                _speedY = Speed(_targetY, Y, BattleFighterSpec.MobRiseSteps);
            }
            else
            {
                _targetX = Side == 1 ? mid : mid - W;
                _targetY = target.Y;
                if (idle)
                {
                    _speedX = Math.Max(BattleFighterSpec.PlayerMinSpeed, Speed(_targetX, X, BattleFighterSpec.Steps));
                    _speedY = Speed(_targetY, Y, BattleFighterSpec.Steps);
                }
            }
            _hitsLeft = Math.Max(hits, BattleFighterSpec.MinHits);
            _forward = true;
            if (IsMob) FacingAway = false;
            if (rage || (slash && !IsMob))
            {
                Effect?.Invoke(rage ? BattleFighterSpec.Fx.Rage : BattleFighterSpec.Flags.Slash);
                _delay = BattleFighterSpec.Delay;
                _pending = BattleFighterSpec.Lunge;
            }
            else if (idle)
            {
                Dash();
                Set(BattleFighterSpec.Lunge);
            }
        }

        public void Hit(bool miss, bool block)
        {
            if (miss)
            {
                if (_dodgeX != BattleFighterSpec.Away)
                {
                    _dodging |= IsMob;
                    return;
                }
                Text?.Invoke(BattleFighterSpec.Fx.Miss);
                int step = IsMob ? BattleFighterSpec.MobDodge : BattleFighterSpec.PlayerDodge;
                _dodging |= IsMob;
                _dodgeX = X;
                _targetX = Side == 0 ? X - step : X + step;
                _speedX = IsMob ? BattleFighterSpec.MobDodgeSpeed : BattleFighterSpec.PlayerDodgeSpeed;
                _forward = false;
                if (!IsMob) Set(BattleFighterSpec.Dodge);
                return;
            }
            if (block && !IsMob)
            {
                Effect?.Invoke(BattleFighterSpec.Fx.Shield);
                Text?.Invoke(BattleFighterSpec.Fx.Block);
                return;
            }
            if (!IsMob) Set(BattleFighterSpec.Hurt);
            else if (_motions >= BattleFighterSpec.MobHurtMinMotions) Set(BattleFighterSpec.Hurt);
        }

        // docs/app/battle-fighters.md#thua
        public void Die()
        {
            if (IsMob && _motions < BattleFighterSpec.MobDownMinMotions) return;
            Set(BattleFighterSpec.Down);
        }

        public void Cast()
        {
            if (IsMob) return;
            BallTick = 0;
            Set(BattleFighterSpec.Cast);
        }

        void Impact()
        {
            if (!_sounded)
            {
                _sounded = true;
                Sound?.Invoke(_miss ? BattleFighterSpec.Fx.HitMiss : _block ? BattleFighterSpec.Fx.HitBlock : _heavy ? BattleFighterSpec.Fx.HitHeavy : BattleFighterSpec.Fx.Hit);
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
            if (_hitsLeft > 0) _hitsLeft--;
            if (_delay > 0 && --_delay == 0 && _pending == BattleFighterSpec.Lunge)
            {
                _pending = 0;
                Dash();
                Set(BattleFighterSpec.Lunge);
            }
            if (BallTick >= 0 && ++BallTick >= BattleFighterSpec.Ball.Ticks) BallTick = -1;
            if (IsMob) StepMob();
            else StepPlayer();
            Advance();
        }

        void StepPlayer()
        {
            switch (State)
            {
                case BattleFighterSpec.Swing:
                    SwingStep();
                    if (Tick == Length(Motion) - BattleFighterSpec.ImpactFromEnd) Impact();
                    if (AtEnd && _hitsLeft <= 0) GoHome();
                    break;
                case BattleFighterSpec.Lunge when _forward:
                    if (MoveTo(_targetX, _targetY, _speedX, _speedY)) { SwingStart(); Set(BattleFighterSpec.Swing); }
                    break;
                case BattleFighterSpec.Lunge:
                case BattleFighterSpec.Back:
                    Y = _homeY + (_hop < BattleFighterSpec.Hop.Count ? BattleFighterSpec.Hop[_hop++] : 0);
                    if (MoveX(_homeX, _speedX)) { Y = _homeY; Set(BattleFighterSpec.Idle); }
                    break;
                case BattleFighterSpec.Hurt:
                    if (AtEnd) Set(BattleFighterSpec.Idle);
                    break;
                case BattleFighterSpec.Cast:
                    if (BallTick < 0) Set(BattleFighterSpec.Idle);
                    break;
                case BattleFighterSpec.Dodge when !_forward:
                    if (MoveX(_targetX, _speedX)) { _forward = true; Set(BattleFighterSpec.Dodge); _targetX = _dodgeX; _speedX = BattleFighterSpec.PlayerDodgeSpeed; }
                    else if (_speedX >= BattleFighterSpec.SpeedFloor) _speedX -= BattleFighterSpec.SpeedStep;
                    break;
                case BattleFighterSpec.Dodge:
                    if (MoveX(_targetX, _speedX)) { Set(BattleFighterSpec.Idle); _dodgeX = BattleFighterSpec.Away; }
                    break;
            }
        }

        void GoHome()
        {
            if (IsMob) DropDodge();
            _hitsLeft--;
            _hop = 0;
            _speedX = Speed(_homeX, X, BattleFighterSpec.Steps);
            _forward = false;
            if (IsMob)
            {
                FacingAway = true;
                Set(BattleFighterSpec.Lunge);
            }
            else
            {
                _speedY = Speed(_homeY, Y, BattleFighterSpec.Steps);
                Set(BattleFighterSpec.Back);
            }
        }

        void StepMob()
        {
            if (_dodging && !_forward && (State == BattleFighterSpec.Lunge || State == BattleFighterSpec.Back)) DropDodge();
            switch (State)
            {
                case BattleFighterSpec.Swing:
                    SwingStep();
                    if (Tick == 0)
                    {
                        Impact();
                        ThrowIfStrikes();
                    }
                    if (AtEnd && _hitsLeft <= 0) GoHome();
                    break;
                case BattleFighterSpec.Lunge:
                case BattleFighterSpec.Back:
                    if (_forward)
                    {
                        if (MoveTo(_targetX, _targetY, _speedX, _speedY))
                        {
                            SwingStart();
                            Set(BattleFighterSpec.Swing);
                            _throwLoops = 0;
                            ThrowIfStrikes();
                        }
                    }
                    else if (MoveTo(_homeX, _homeY, _speedX, _speedY))
                    {
                        FacingAway = false;
                        Set(BattleFighterSpec.Idle);
                    }
                    break;
                case BattleFighterSpec.Hurt:
                    if (AtEnd) Set(BattleFighterSpec.Idle);
                    break;
            }
            StepDodge();
        }

        /// <summary>
        /// Bản làm lại (khác game gốc, 18/12): gọi ở tick 0 của một vòng vung (vừa tới nơi hoặc vừa trúng). Vòng này dài
        /// <c>L</c> tick; tick cuối vòng về chỗ nếu số nhát còn lại khi đó <c>≤ 0</c>, không thì vòng sau mở bằng một lần trúng
        /// đúng <c>L</c> tick sau. Số nhát giảm 1 mỗi tick, nên trúng khi số nhát bây giờ <c>≥ L</c> và động tác vung lặp.
        /// Vòng ngắn hơn <see cref="BattleFighterSpec.Throw.MinFlight"/> thì bay qua vài vòng (vẫn nổ đúng một lần trúng), cái trước tới
        /// nơi rồi mới ném cái sau (docs/app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6).
        /// </summary>
        void ThrowIfStrikes()
        {
            if (_throwLoops > 0 && --_throwLoops > 0) return; // cái trước còn đang bay
            int length = Math.Max(1, Length(BattleFighterSpec.Swing));
            int loops = (BattleFighterSpec.Throw.MinFlight + length - 1) / length;
            int flight = loops * length;
            if (Throw == null || !Loops(BattleFighterSpec.Swing) || _hitsLeft < flight) return;
            _throwLoops = loops;
            Throw(flight, !_miss);
        }

        /// <summary>
        /// Bản làm lại (khác game gốc, 12/12): quái đang về chỗ thì bỏ phần né. Né và về chỗ dùng chung đích, tốc độ, hướng
        /// (<c>f</c>, <c>e</c>, <c>c</c> như gốc), nên né ra sau lúc quái đang về kéo X ngược chiều mãi, quái đứng ở động tác lao và
        /// trận không bao giờ hết (docs/app/battle-fighters.md#quái-né-lúc-về-chỗ).
        /// </summary>
        void DropDodge()
        {
            if (!_dodging && _dodgeX == BattleFighterSpec.Away) return;
            _dodging = false;
            _dodgeX = BattleFighterSpec.Away;
            _speedX = Speed(_homeX, X, BattleFighterSpec.Steps);
        }

        /// <summary>
        /// Lưới an toàn của <see cref="Rules.BattleFlow"/> (bản làm lại): đưa về chỗ đứng, đứng yên, bỏ mọi đòn, né đang dở.
        /// </summary>
        public void Settle()
        {
            _dodging = false;
            _dodgeX = BattleFighterSpec.Away;
            _hitsLeft = 0;
            _delay = 0;
            _pending = 0;
            _forward = false;
            _heavy = _miss = _block = false;
            _hop = 0;
            X = _homeX;
            Y = _homeY;
            FacingAway = false;
            Set(BattleFighterSpec.Idle);
        }

        // docs/app/battle-fighters.md#quái-né
        void StepDodge()
        {
            if (!_dodging) return;
            if (!_forward)
            {
                if (MoveX(_targetX, _speedX)) { _targetX = _dodgeX; _forward = true; _speedX = BattleFighterSpec.MobDodgeSpeed; }
                else if (_speedX >= BattleFighterSpec.SpeedFloor) _speedX -= BattleFighterSpec.SpeedStep;
            }
            else if (MoveX(_targetX, _speedX))
            {
                Set(BattleFighterSpec.Idle);
                _dodgeX = BattleFighterSpec.Away;
                _dodging = false;
            }
        }
    }
}
