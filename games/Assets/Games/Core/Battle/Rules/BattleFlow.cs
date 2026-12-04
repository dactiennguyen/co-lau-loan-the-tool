using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Match3;

namespace Games.Core.Battle.Rules
{
    public interface IBattleStage
    {
        void FillBoard(Board board);
        void ClearBoard(Board board);
        void SwapPieces(Move move);
        void SwapBack(Move move);
        void ClearWave(Wave wave, int index, int side);
        void DropWave(Wave wave);
        void ShowTurn(int side, bool changed);
        void ShowCount(int side, int count);
        void ClockStarted(int startTick, int turnMs);
        void ClockStopped();
        void ShowHint(Move move);
        void HideHint();
        void ApplyUnits(MoveResult result);
        bool FightersSettled { get; }
        void TakeEnd(bool won);
        void ShowEnd(bool won);
        void ShowNoMoves();
        void Leave();
        void MobGlide(Move move);
        void MobCursor(Move move);
        void Waiting(bool on);
        void Sound(string key);
        void SendSwap(Move move);
        void SendSkill(int skill);
        void SendItem(int slot);
        int CastSkill(MoveResult result);
        void RequestMobMove();
    }

    public sealed class BattleFlow
    {
        public const string SoundFill = "board_fill", SoundFail = "board_swap_fail", SoundTurn = "board_turn";

        readonly IBattleStage _stage;
        readonly BattleStart _start;
        readonly Random _rng, _autoRng;
        readonly Queue<MoveResult> _results = new Queue<MoveResult>();
        MoveResult? _abort;
        int _turnMs;
        bool _clockSet;
        // Đòn theo giờ tới khi kết quả nước của mình chưa áp: áp sau nước đó (kết quả nước mang HP tuyệt đối từ trước đòn).
        MoveResult? _heldBlow;
        Board _board;
        Move _move;
        MoveResult? _active, _pendingMob, _end;
        List<Wave> _waves = new List<Wave>();
        int _wave;
        int? _pendingTurn;
        int _bannerSide = -1;
        int _turnsLeft;
        bool _awaiting, _keepTimer, _turnOpen, _hinted, _cast, _turnKnown, _waiting, _firstTurn, _rejected, _rejectedThisTurn;
        int _turnStart, _hintStart, _endBlowTick = -1;
        int _resultTick = NoResult;
        const int NoResult = int.MinValue;
        readonly IBattleAdvisor _advisor;
        readonly AutoPlayConfig _autoPlay;
        Outcome? _settled;

        /// <param name="advisor">thuật toán tự đánh của trận này (<c>Games.Core.Ai.AutoAi</c>), một đối tượng cho một trận.</param>
        /// <param name="autoPlay">cài đặt tự chơi (cửa sổ Tự động) dùng chung của phiên; null: cài đặt mặc định riêng của trận này.</param>
        public BattleFlow(IBattleStage stage, BattleStart start, IBattleAdvisor advisor, Random? rng = null, Random? autoRng = null, AutoPlayConfig? autoPlay = null)
        {
            _stage = stage;
            _advisor = advisor;
            _autoPlay = autoPlay ?? new AutoPlayConfig();
            _start = start;
            _rng = rng ?? new Random();
            _autoRng = autoRng ?? new Random();
            _board = new Board(start.Board);
            _turnMs = (start.TurnSeconds > 0 ? start.TurnSeconds : BattleFlowSpec.DefaultTurnSeconds) * BattleFlowSpec.SecondMs;
            Side = start.PlayerFirst ? 0 : 1;
            Kind = start.Kind;
            State = BattleState.Gone;
        }

        public event Action<BattleState>? Entered;
        /// <summary>Bàn của client sau một nước khác bàn server (CRC trong gói kết quả): (CRC server, CRC client).</summary>
        public event Action<uint, uint>? Desynced;
        public BattleState State { get; private set; }
        public int Kind { get; }
        public int Wait { get; private set; }
        public int Side { get; private set; }
        public int Now { get; private set; }
        public int MobDelay { get; private set; }
        public int AutoDelay { get; private set; }
        public int Pause { get; private set; }
        public bool Auto { get; private set; }
        public bool AutoStopped { get; private set; }
        public bool AutoActive => Auto && !AutoStopped;
        public bool Ended { get; private set; }
        public bool Won { get; private set; }
        public BattleReward? Reward { get; private set; }
        public Board Board => _board;
        public int TurnMs => _turnMs;
        public int TurnElapsedMs => (Now - _turnStart) * BattleFlowSpec.TickMs;
        public int TurnRemainingMs => _turnMs - TurnElapsedMs;

        /// <summary>Số ms của thanh thời gian (trận tính giờ): như <see cref="TurnElapsedMs"/>, đòn hết trận đếm lại từ lúc tới.</summary>
        public int BlowElapsedMs => (Now - (_endBlowTick >= 0 ? _endBlowTick : _turnStart)) * BattleFlowSpec.TickMs;
        public bool AcceptsInput => State == BattleState.Input && Side == 0 && !Ended && !_turnLost;
        public bool Awaiting => _awaiting;
        public IReadOnlyList<Wave> Waves => _waves;
        /// <summary>Cài đặt tự chơi của trận này (<c>com.mh.a.sqa</c>).</summary>
        public AutoPlayConfig AutoConfig => _autoPlay;

        // docs/app/battle-screen.md#nhịp-bước-của-hình-sqjv
        public bool PacedPieces => State == BattleState.Skill;

        public void Begin()
        {
            _autoPlay.Clear();
            AutoStopped = false;
            // Trận tính giờ: server đếm tới đòn đầu từ lúc gửi BattleStart, không chờ màn rải viên.
            if (Timed)
            {
                _turnStart = Now;
                _clockSet = true;
            }
            if (BattleFlowSpec.Open.OpenWithFill) Change(BattleState.Fill);
            else Change(BattleState.Idle);
        }

        public void SetAuto(bool on)
        {
            Auto = on;
            AutoDelay = AutoActive && AcceptsInput ? AutoWait() : 0;
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public void StopAutoThisBattle()
        {
            AutoStopped = true;
            AutoDelay = 0;
        }

        bool _turnLost;

        /// <summary>Server đã bỏ lượt của mình (chế độ Online): thôi nhận nước ngay, tới khi lượt quái tới.</summary>
        // docs/app/battle-screen.md#số-thứ-tự-gói-trận
        public void LoseTurn()
        {
            if (Ended) return;
            _turnLost = true;
            AutoDelay = 0;
        }

        public void OnTurn(bool playerTurn)
        {
            if (Ended) return;
            if (!playerTurn) _turnLost = false;
            _pendingTurn = playerTurn ? 0 : 1;
            _firstTurn = !_turnKnown;
            _turnKnown = true;
            MobDelay = 0;
            if (_waiting)
            {
                _waiting = false;
                _stage.Waiting(false);
            }
            // docs/app/battle-screen.md#lượt-quái-chưa-diễn
            if (State == BattleState.Input && _active == null && _pendingMob == null && !MobResultWaiting) TakeTurn();
        }

        bool MobResultWaiting => Side == 1 && _results.Count > 0;

        public void OnResult(MoveResult r)
        {
            if (r == null || Ended) return;
            r.ArrivedTick = Now;
            if (r.Blow)
            {
                OnBlow(r);
                return;
            }
            if (r.Aborted)
            {
                // Không có nước nào để diễn: nước đổi chỗ đang chờ thì đổi lại; hết trận khi tới Idle/Input.
                _abort = r;
                if (_awaiting && _active == null)
                {
                    _awaiting = false;
                    if (State == BattleState.Swap) _rejected = true;
                }
                return;
            }
            if (r.Side == 0 && _awaiting && _active == null)
            {
                _active = r;
                return;
            }
            _results.Enqueue(r);
        }

        /// <summary>Trận tính giờ (kiểu <see cref="BattleFlowSpec.TimedKind"/>): lượt luôn là của mình, quái không đi viên.</summary>
        public bool Timed => Kind == BattleFlowSpec.TimedKind;

        // game-server/docs/rules/battle.md#trận-tính-giờ: đòn theo đồng hồ của quái tới bất cứ lúc nào. Máu trừ ngay, nước đang diễn không bị
        // ngắt, lượt không đổi, đồng hồ đếm lại tới đòn kế. Đòn hết trận đi đường hết trận không qua nước (như Aborted).
        void OnBlow(MoveResult r)
        {
            if (r.End)
            {
                // docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ: đòn hết trận cũng đặt lại thanh thời gian (w69 đặt lại trước khi xét kiểu
                // gói); đồng hồ số giữ nguyên tới lúc dừng.
                _endBlowTick = r.ArrivedTick;
                _abort = r;
                if (_awaiting && _active == null)
                {
                    _awaiting = false;
                    if (State == BattleState.Swap) _rejected = true;
                }
                return;
            }
            if (_active != null)
            {
                _heldBlow = r;
                return;
            }
            _stage.ApplyUnits(r);
            if (r.NextMs > 0) _turnMs = r.NextMs;
            _turnStart = r.ArrivedTick;
            _clockSet = true;
            if (State != BattleState.Fill && State != BattleState.End) _stage.ClockStarted(_turnStart, _turnMs);
        }

        /// <summary>
        /// Server từ chối nước vừa gửi (chế độ Online: chỉ có Notice, như "Chưa tới lượt", "Không đủ nội lực"): thôi chờ, nước đổi chỗ thì
        /// đổi lại, rồi trả lượt (hay nhận lượt server đã chuyển). Tự đánh không thử lại kỹ năng, bình trong lượt này.
        /// </summary>
        public void Reject()
        {
            if (!_awaiting || _active != null || Ended) return;
            _awaiting = false;
            _rejectedThisTurn = true;
            if (State == BattleState.Swap) _rejected = true;
        }

        public bool TryMove(Move m)
        {
            if (!AcceptsInput || !m.IsAdjacent) return false;
            if (m.R1 < 0 || m.C1 < 0 || m.R2 < 0 || m.C2 < 0 || m.R1 >= _board.Size || m.R2 >= _board.Size || m.C1 >= _board.Size || m.C2 >= _board.Size) return false;
            bool legal = Match3.Rules.IsLegal(_board, m);
            AutoDelay = 0;
            if (legal)
            {
                _awaiting = true;
                _active = null;
                _stage.SendSwap(m);
            }
            _move = m;
            Change(BattleState.Swap);
            return true;
        }

        public bool TryCast(int skill)
        {
            if (!AcceptsInput) return false;
            AutoDelay = 0;
            _awaiting = true;
            _active = null;
            _stage.SendSkill(skill);
            Change(BattleState.Idle);
            return true;
        }

        public bool TryItem(int slot)
        {
            if (!AcceptsInput) return false;
            AutoDelay = 0;
            _awaiting = true;
            _active = null;
            _stage.SendItem(slot);
            Change(BattleState.Idle);
            return true;
        }

        public void Tick()
        {
            if (State == BattleState.Gone) return;
            Now++;
            if (MobDelay > 0 && --MobDelay == 0) _stage.RequestMobMove();
            if (AutoDelay > 0 && --AutoDelay == 0 && AcceptsInput) PlayAuto();
            if (Pause > 0)
            {
                if (--Pause == 0) StartMobSwap();
                return;
            }
            if (Wait >= 1)
            {
                Wait--;
                return;
            }
            Run();
        }

        void Run()
        {
            switch (State)
            {
                case BattleState.Fill:
                    if (!_turnKnown)
                    {
                        _waiting = true;
                        _stage.Waiting(true);
                    }
                    Change(BattleState.Idle);
                    break;
                case BattleState.Swap:
                    if (_awaiting && _active == null) return;
                    _awaiting = false;
                    if (_rejected)
                    {
                        _rejected = false;
                        Change(BattleState.SwapBack);
                        break;
                    }
                    if (_active != null)
                    {
                        Outcome o = Match3.Rules.Settle(_board, new ListRefill(_active.Refill));
                        _settled = o;
                        _waves = o.Waves;
                        _wave = 0;
                        Change(_waves.Count > 0 ? BattleState.Clear : BattleState.SwapBack);
                    }
                    else Change(Match3.Rules.HasRun(_board) ? BattleState.Clear : BattleState.SwapBack);
                    break;
                case BattleState.SwapBack:
                    Change(BattleState.Idle);
                    break;
                case BattleState.Clear:
                    Change(BattleState.Drop);
                    break;
                case BattleState.Drop:
                    Change(BattleState.Scan);
                    break;
                case BattleState.Scan:
                    Change(BattleState.Clear);
                    break;
                case BattleState.Turn:
                    Change(BattleState.Input);
                    break;
                case BattleState.Input:
                    if (_abort != null) Change(BattleState.Idle);
                    else if (MobResultWaiting && _results.Peek().Skill > 0) BeginCast(_results.Dequeue());
                    else if (MobResultWaiting) BeginMobMove();
                    else if (TimedOut) TimeOut();
                    else if (Side == 0 && !_hinted && (Now - _hintStart) * BattleFlowSpec.TickMs >= BattleFlowSpec.HintMs) Hint();
                    break;
                case BattleState.End:
                    _stage.ShowEnd(Won);
                    Change(BattleState.Leave);
                    break;
                case BattleState.NewBoard:
                    Change(BattleState.Fill);
                    break;
                case BattleState.NoMove:
                    Change(BattleState.NewBoard);
                    break;
                case BattleState.Idle:
                    RunIdle();
                    break;
                case BattleState.Skill:
                    _waves = Match3.Rules.Settle(_board, new ListRefill(_active!.Refill), _active.Fire ? null : _active.Cells).Waves;
                    _wave = 0;
                    Change(BattleState.Clear);
                    break;
                case BattleState.Leave:
                    State = BattleState.Gone;
                    _stage.Leave();
                    break;
            }
        }

        // docs/app/battle-screen.md#đồng-hồ-lượt
        bool TimedOut => Side == 0 && !Ended && Kind == BattleFlowSpec.TimeoutKind && TurnElapsedMs >= _turnMs;

        void TimeOut()
        {
            _turnOpen = false;
            Change(BattleState.Idle);
        }

        void BeginCast(MoveResult r)
        {
            _active = r;
            _cast = false;
            Change(BattleState.Idle);
        }

        void RunIdle()
        {
            if (_end != null)
            {
                TryEnd();
                return;
            }
            if (_abort != null && _pendingMob == null)
            {
                _active = _abort;
                _abort = null;
                _heldBlow = null;
                _awaiting = false;
                _results.Clear();
            }
            if (_awaiting && _active == null) return;
            if (_active != null && _active.Skill > 0 && !_cast)
            {
                // docs/app/battle-skills.md#chờ-hai-người-rảnh-trước-kỹ-năng
                if (!_stage.FightersSettled) return;
                _awaiting = false;
                _cast = true;
                if (_active.Fire)
                    foreach (int cell in _active.Cells) _board[cell] = Piece.FireSword;
                Change(BattleState.Skill);
                return;
            }
            _cast = false;
            if (_active != null)
            {
                MoveResult r = _active;
                _active = null;
                // Kết quả của nước đang chờ (bình) đã tới: thôi chờ, không thì RunIdle dừng mãi ở dòng "_awaiting && _active == null"
                // và trận đứng im sau khi dùng bình (Online: server đã đi lượt quái, client không hỏi tới).
                _awaiting = false;
                _waves = new List<Wave>();
                if (r.Skill <= 0) _resultTick = r.ArrivedTick;
                // Bên đi trong _start chưa nhận kết quả này: tự đánh học giá trị quân từ trước/sau (docs/app/auto-fight-levels.md#học-giá-trị-quân).
                _advisor.Observe(r, r.Skill > 0 ? null : _settled, _start.Side(r.Side), r.Side);
                _settled = null;
                _stage.ApplyUnits(r);
                if (_heldBlow != null && !r.End)
                {
                    MoveResult b = _heldBlow;
                    _heldBlow = null;
                    OnBlow(b);
                }
                CheckCrc(r);
                if (Kind != BattleFlowSpec.Count.SkipKind) _turnsLeft += r.ExtraTurns;
                if (r.End)
                {
                    Ended = true;
                    Won = r.Won;
                    _end = r;
                    TryEnd();
                    return;
                }
                if (r.Reshuffle != null)
                {
                    _board = new Board(r.Reshuffle);
                    Change(BattleState.NoMove);
                    return;
                }
                if (!r.ExtraTurn) _turnOpen = false;
            }
            if (Side == 1 && _results.Count > 0 && _turnOpen)
            {
                if (_results.Peek().Skill > 0) BeginCast(_results.Dequeue());
                else BeginMobMove();
                return;
            }
            if (_pendingTurn.HasValue)
            {
                TakeTurn();
                return;
            }
            if (Side == 0 && _turnOpen && !Ended)
            {
                _keepTimer = true;
                Change(BattleState.Input);
            }
        }

        // docs/app/battle-screen.md#bàn-client-lệch-bàn-server
        void CheckCrc(MoveResult r)
        {
            if (!r.Crc.HasValue || r.Reshuffle != null) return;
            uint mine = BoardHash.Crc32(_board);
            if (mine != r.Crc.Value) Desynced?.Invoke(r.Crc.Value, mine);
        }

        // docs/app/battle-screen.md#hết-trận-dòng-thời-gian
        void TryEnd()
        {
            if (!_stage.FightersSettled) return;
            Reward = _end!.Reward;
            _end = null;
            _stage.TakeEnd(Won);
            Change(BattleState.End);
        }

        void TakeTurn()
        {
            int side = _pendingTurn ?? Side;
            _pendingTurn = null;
            Side = side;
            _turnOpen = true;
            _hinted = false;
            _rejectedThisTurn = false;
            // Trận tính giờ: đồng hồ là của đòn quái (BattleBlow), nước của mình không đặt lại.
            if (!Timed || !_clockSet) _turnStart = Now;
            _clockSet = true;
            _hintStart = Now;
            Change(BattleState.Turn);
            if (side != 1) return;
            if (_firstTurn) MobDelay = BattleFlowSpec.Mob.RequestDelay;
            else _stage.RequestMobMove();
            _firstTurn = false;
        }

        void BeginMobMove()
        {
            _pendingMob = _results.Dequeue();
            _stage.MobGlide(_pendingMob.Move);
            Pause = BattleFlowSpec.Mob.GlidePause;
        }

        void StartMobSwap()
        {
            MoveResult? r = _pendingMob;
            _pendingMob = null;
            if (r == null) return;
            _stage.MobCursor(r.Move);
            _active = r;
            _awaiting = false;
            _move = r.Move;
            Change(BattleState.Swap);
        }

        // docs/app/auto-fight-levels.md: thuật toán riêng của bản làm lại, chạy một lần mỗi lượt của mình (không chạy mỗi tick).
        void PlayAuto()
        {
            AutoPlayConfig cfg = _autoPlay;
            AutoChoice c = _advisor.Decide(_board, _start, cfg, _rejectedThisTurn, _turnsLeft);
            switch (c.Kind)
            {
                case AutoChoiceKind.Skill:
                    TryCast(c.SkillId);
                    break;
                case AutoChoiceKind.Item:
                    if (c.HpPotion) cfg.PotionTaken = true;
                    TryItem(c.Slot);
                    break;
                case AutoChoiceKind.Swap:
                    TryMove(c.Move);
                    break;
            }
        }

        void Hint()
        {
            _hinted = true;
            List<Move> moves = Match3.Rules.LegalMoves(_board);
            if (moves.Count == 0) return;
            _stage.ShowHint(moves[_rng.Next(moves.Count)]);
        }

        public static int DropTicks(int distance)
        {
            int s = 0, n = 0, v = BattleBoardSpec.FallStep;
            while (s < distance)
            {
                s += v;
                n++;
                v += BattleBoardSpec.FallStep;
            }
            return n;
        }

        // docs/app/battle-skills.md#chờ-sau-kỹ-năng-sqnca46
        /// <param name="skillWait">Wait returned by the skill script (<c>a74</c>).</param>
        public static int CastWait(int code, int skillWait) =>
            StepPacer.Ticks(Math.Max(skillWait, code == BattleFlowSpec.Cast.Phoenix ? BattleFlowSpec.Cast.PhoenixFloor : 0) + BattleFlowSpec.Cast.Add);

        public static int DropRows(Wave w, int size)
        {
            int rows = 0;
            foreach (Fall f in w.Falls) rows = Math.Max(rows, f.To / size - f.From / size);
            foreach ((int cell, int start) in SpawnStarts(w, size)) rows = Math.Max(rows, cell / size - start);
            return rows;
        }

        public static List<(int cell, int startRow)> SpawnStarts(Wave w, int size)
        {
            var list = new List<(int, int)>();
            var perColumn = new int[size];
            foreach (Spawn s in w.Spawns)
            {
                int c = s.Cell % size;
                list.Add((s.Cell, BattleBoardSpec.RefillStartRow - perColumn[c]));
                perColumn[c]++;
            }
            return list;
        }

        void Change(BattleState s)
        {
            _stage.HideHint();
            bool timed = s == BattleState.Swap || s == BattleState.SwapBack || s == BattleState.Turn || s == BattleState.Input;
            // Trận tính giờ: đồng hồ tới đòn quái chạy cả lúc diễn nước của mình.
            if (!timed && !_keepTimer && !(Timed && s != BattleState.End && !Ended)) _stage.ClockStopped();
            _keepTimer = false;
            State = s;
            Wait = 0;
            switch (s)
            {
                case BattleState.Fill:
                    _stage.Sound(SoundFill);
                    _stage.FillBoard(_board);
                    Wait = BattleFlowSpec.FillWait;
                    break;
                case BattleState.Swap:
                    _stage.SwapPieces(_move);
                    _board.Swap(_move);
                    Wait = BattleFlowSpec.SwapWait;
                    break;
                case BattleState.SwapBack:
                    _stage.Sound(SoundFail);
                    _stage.SwapBack(_move);
                    _board.Swap(_move);
                    Wait = BattleFlowSpec.SwapBackWait;
                    break;
                case BattleState.Clear:
                    if (_wave >= _waves.Count)
                    {
                        if (_waves.Count == 0 && Match3.Rules.HasRun(_board))
                        {
                            Outcome local = Match3.Rules.Settle(_board, null);
                            _waves = local.Waves;
                        }
                        else
                        {
                            Change(BattleState.Idle);
                            return;
                        }
                    }
                    _stage.ClearWave(_waves[_wave], _wave, Side);
                    Wait = BattleFlowSpec.ClearWait;
                    break;
                case BattleState.Drop:
                    Wave w = _waves[_wave++];
                    _stage.DropWave(w);
                    Wait = DropTicks(BattleBoardSpec.Cell * DropRows(w, _board.Size)) + BattleFlowSpec.DropExtra;
                    break;
                case BattleState.Turn:
                    ShowCount();
                    bool changed = Side != _bannerSide;
                    if (TurnSound(changed, Kind)) _stage.Sound(SoundTurn);
                    _bannerSide = Side;
                    _stage.ShowTurn(Side, changed);
                    Wait = TurnWait(Side, changed);
                    break;
                case BattleState.Input:
                    _stage.ClockStarted(_turnStart, _turnMs);
                    if (AutoActive && Side == 0) AutoDelay = AutoWait();
                    break;
                case BattleState.End:
                    Wait = BattleFlowSpec.End.PauseTicks;
                    break;
                case BattleState.NewBoard:
                    _stage.Sound(SoundFill);
                    _stage.ClearBoard(_board);
                    Wait = BattleFlowSpec.ClearBoardWait;
                    break;
                case BattleState.NoMove:
                    _stage.ShowNoMoves();
                    Wait = BattleFlowSpec.NoMoveWait;
                    break;
                case BattleState.Leave:
                    Wait = BattleFlowSpec.End.LeaveTicks;
                    break;
                case BattleState.Skill:
                    Wait = CastWait(_active!.Skill, _stage.CastSkill(_active));
                    break;
            }
            Entered?.Invoke(s);
        }

        // docs/app/battle-screen.md#còn-n-lượt
        void ShowCount()
        {
            _turnsLeft = Math.Max(BattleFlowSpec.Count.Floor, _turnsLeft);
            if (_turnsLeft < BattleFlowSpec.Count.MinShown) return;
            _stage.ShowCount(Side, _turnsLeft);
            _turnsLeft--;
        }

        public int TurnsLeft => _turnsLeft;

        // docs/app/battle-skills.md#nhịp-tự-chơi
        int AutoWait()
        {
            int ticks = Ceil(BattleFlowSpec.Auto.BaseMs + _autoRng.Next(BattleFlowSpec.Auto.SpreadMs + 1));
            if (_resultTick != NoResult)
                ticks = Math.Max(ticks, _resultTick + Ceil(BattleFlowSpec.Auto.AfterResultMs + BattleFlowSpec.Auto.GapMs) - Now);
            return Math.Max(1, ticks);
        }

        static int Ceil(int ms) => (ms + BattleFlowSpec.TickMs - 1) / BattleFlowSpec.TickMs;

        // docs/app/battle-screen.md#máy-trạng-thái-sqnc
        public static int TurnWait(int side, bool changed) =>
            side == 1 ? BattleFlowSpec.TurnWaitMob : changed ? BattleFlowSpec.TurnWaitPlayer : 0;

        // docs/app/battle-screen.md#biển-báo-lượt-commhosqd
        public static bool TurnBanner(bool changed, int kind) => changed && BattleFlowSpec.NoBannerKinds.IndexOf(kind) < 0;

        // docs/app/battle-screen.md#lượt-của-đối-thủ
        public static bool TurnSound(bool changed, int kind) => changed && kind != BattleFlowSpec.NoTurnSoundKind;
    }
}
