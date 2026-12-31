using System;
using System.Collections.Generic;
using Games.Core.Ai;
using Games.Core.Match3;

namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Máy trạng thái của một trận (docs/app/battle-screen.md#máy-trạng-thái-sqnc): nhận lượt và kết quả nước, chạy từng trạng thái theo
    /// tick, điều khiển <see cref="IBattleStage"/>. Phần riêng nằm ở <see cref="TurnClock"/> (đồng hồ lượt), <see cref="HintTimer"/>
    /// (gợi ý), <see cref="AutoDriver"/> (tự đánh), <see cref="ResultQueue"/> (kết quả chờ diễn), <see cref="BattlePacing"/> (nhịp
    /// hoạt cảnh).
    /// </summary>
    public sealed class BattleFlow
    {
        public const string SoundFill = "board_fill", SoundFail = "board_swap_fail", SoundTurn = "board_turn";

        /// <summary>Lượt server báo (OnTurn) tới đâu: chưa có (màn rải viên xong thì hiện chờ), lượt đầu vừa tới (lượt quái đầu
        /// hỏi nước sau <see cref="BattleFlowSpec.Mob.RequestDelay"/>), đã qua lượt đầu.</summary>
        enum TurnNotice
        {
            None,
            Waiting,
            First,
            Seen,
        }

        /// <summary>Nước của mình đã gửi: không chờ gì, đang chờ kết quả server, server từ chối nước đổi chỗ (phải đổi lại).</summary>
        enum MoveRequest
        {
            None,
            Awaiting,
            Rejected,
        }

        readonly IBattleStage _stage;
        readonly BattleStart _start;
        readonly TurnClock _clock;
        readonly HintTimer _hint;
        readonly AutoDriver _auto;
        readonly ResultQueue _queue = new ResultQueue();
        Board _board;
        Move _move;
        MoveResult? _active, _pendingMob, _end;
        Move? _autoSwap;
        /// <summary>Đòn theo giờ vừa diễn, hai người chưa về chỗ.</summary>
        bool _blowShowing;
        int _autoPause;
        Outcome? _settled;
        List<Wave> _waves = new List<Wave>();
        int _wave;
        int? _pendingTurn;
        int _bannerSide = -1;
        int _turnsLeft;
        TurnNotice _notice;
        MoveRequest _request;
        /// <summary>Bên đang giữ lượt còn được đi (chưa hết lượt, chưa hết giờ).</summary>
        bool _turnOpen;
        /// <summary>Xem trận vào giữa lượt: số ms còn lại của lượt đầu (<see cref="BattleStart.TurnLeft"/>), dùng một lần.</summary>
        int _resumeMs;
        /// <summary>Server đã bỏ lượt của mình, tới khi lượt quái tới.</summary>
        bool _turnLost;
        /// <summary>Hoạt cảnh kỹ năng của <c>_active</c> đã chạy: lần tới Idle sau đó thì áp kết quả.</summary>
        bool _casting;
        /// <summary>Số tick đã chờ hai người rảnh (<see cref="FightersReady"/>).</summary>
        int _settleWait;
        /// <summary>Số lần gửi không được liền nhau; tới <see cref="BattleFlowSpec.Auto.MaxSendFails"/> thì tự đánh thôi thử tới khi có
        /// lượt hay kết quả mới.</summary>
        int _sendFails;

        /// <param name="advisor">thuật toán tự đánh của trận này (<c>Games.Core.Ai.AutoAi</c>), một đối tượng cho một trận.</param>
        /// <param name="autoPlay">cài đặt tự chơi (cửa sổ Tự động) dùng chung của phiên; null: cài đặt mặc định riêng của trận này.</param>
        public BattleFlow(IBattleStage stage, BattleStart start, IBattleAdvisor advisor, Random? rng = null, AutoPlayConfig? autoPlay = null)
        {
            _stage = stage;
            AutoPlayConfig config = autoPlay ?? new AutoPlayConfig();
            _start = start;
            rng ??= new Random();
            _hint = new HintTimer(rng);
            _auto = new AutoDriver(advisor, config, rng);
            _board = new Board(start.Board);
            _clock = new TurnClock((start.TurnSeconds > 0 ? start.TurnSeconds : BattleFlowSpec.DefaultTurnSeconds) * BattleFlowSpec.SecondMs,
                start.Kind == BattleFlowSpec.TimedKind);
            Side = start.PlayerFirst ? 0 : 1;
            Kind = start.Kind;
            if (Watching) _resumeMs = start.TurnLeft * BattleFlowSpec.SecondMs;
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
        public int AutoDelay => _auto.Delay;
        public int Pause { get; private set; }
        /// <summary>Tick còn lại trước khi nước tự chơi đã chọn được tráo (con trỏ đang lướt, chờ).</summary>
        public int AutoPause => _autoPause;
        public bool Auto => _auto.On;
        public bool AutoStopped => _auto.Stopped;
        public bool AutoActive => _auto.Active;
        public bool Ended { get; private set; }
        public bool Won { get; private set; }
        public BattleReward? Reward { get; private set; }
        public Board Board => _board;
        public int TurnMs => _clock.TurnMs;
        public int TurnElapsedMs => _clock.ElapsedMs(Now);
        public int TurnRemainingMs => _clock.RemainingMs(Now);

        /// <summary>Số ms của thanh thời gian (trận tính giờ): từ lần quái chém gần nhất (<see cref="TurnClock.BlowElapsedMs"/>).</summary>
        public int BlowElapsedMs => _clock.BlowElapsedMs(Now);
        /// <summary>Thanh thời gian đầy khi <see cref="BlowElapsedMs"/> tới số này.</summary>
        public int BlowBarMs => _clock.BlowBarMs;
        /// <summary>Nhận nước của mình. Không nhận khi một kết quả đang chờ diễn hay đang lướt con trỏ (<c>_pendingMob</c>: nước của mình
        /// tới muộn sau khi bị coi là từ chối, diễn như nước quái); trước đây tự chơi tráo viên giữa lúc đó và bàn lệch server.
        /// Đòn quái đang chờ diễn hay đang chém thì không nhận nước trên bàn (<see cref="BlowBusy"/>).</summary>
        public bool AcceptsInput => AcceptsAction && !BlowBusy;

        /// <summary>
        /// Bấm Kỹ năng, Túi được: như <see cref="AcceptsInput"/> nhưng không chờ đòn quái diễn xong. Kỹ năng chờ hai người về chỗ rồi mới
        /// đánh (<c>StartCast</c>), bình chỉ rải lên thanh, nên không chồng lên quái chém; nút không tắt bật theo mỗi đòn.
        /// </summary>
        public bool AcceptsAction => State == BattleState.Input && Side == 0 && !Ended && !_turnLost && !Watching && !MobResultWaiting && _pendingMob == null;

        /// <summary>
        /// Trận tính giờ: có đòn quái chờ diễn hay đang diễn. Không nhận nước mới tới khi quái chém xong và về chỗ, để nước của mình không
        /// chồng lên đòn quái (game-server/docs/rules/battle.md#trận-tính-giờ).
        /// </summary>
        bool BlowBusy => _blowShowing || _queue.BlowShows > 0;
        /// <summary>Người chơi chạm bàn cờ được: như <see cref="AcceptsInput"/> nhưng máy không đang đánh (Tự động hay Đánh hộ). Chủ game 29/12:
        /// đang tự đánh mà tay vẫn tráo viên được; muốn đi tay thì bấm "Tự chơi" trước. Máy đã thôi gửi (mất mạng, gửi hỏng liền mấy lần)
        /// thì tay chạm được, kẻo kẹt tới hết lượt.</summary>
        public bool AcceptsTouch => AcceptsInput && (!AutoActive || AutoSendsFailing);
        public bool Awaiting => _request == MoveRequest.Awaiting;
        public IReadOnlyList<Wave> Waves => _waves;
        /// <summary>Cài đặt tự chơi của trận này (<c>com.mh.a.sqa</c>).</summary>
        public AutoPlayConfig AutoConfig => _auto.Config;
        public int TurnsLeft => _turnsLeft;

        // docs/app/battle-screen.md#nhịp-bước-của-hình-sqjv
        public bool PacedPieces => State == BattleState.Skill;

        /// <summary>Trận tính giờ (kiểu <see cref="BattleFlowSpec.TimedKind"/>): lượt luôn là của mình, quái không đi viên.</summary>
        public bool Timed => Kind == BattleFlowSpec.TimedKind;

        /// <summary>Xem trận người khác (kiểu <see cref="BattleFlowSpec.WatchKind"/>, game-server/docs/rules/arena.md#xem-trận): không nhận nước,
        /// không gợi ý, không tự đánh; lượt của bên 0 cũng hỏi nước (<see cref="IBattleStage.RequestMobMove"/>) và diễn như lượt quái.</summary>
        public bool Watching => Kind == BattleFlowSpec.WatchKind;

        public void Begin()
        {
            _auto.Config.Clear();
            _auto.Stopped = false;
            _auto.Assisting = false;
            CancelAutoSwap();
            // Trận tính giờ: server đếm tới đòn đầu từ lúc gửi BattleStart, không chờ màn rải viên.
            if (Timed) _clock.StartAt(Now);
            if (BattleFlowSpec.Open.OpenWithFill) Change(BattleState.Fill);
            else Change(BattleState.Idle);
        }

        public void SetAuto(bool on)
        {
            _auto.On = on;
            _auto.Delay = AutoActive && AcceptsInput ? _auto.NextWait(Now) : 0;
        }

        // docs/app/auto-fight-original.md#đánh-hộ
        /// <summary>Bật tự đánh giữa trận, kể cả trận đã bấm "Tự chơi" (<see cref="StopAutoThisBattle"/>). Đang tới lượt mình thì hẹn nước
        /// ngay, không thì tới lượt sau.</summary>
        public void StartAutoThisBattle()
        {
            _auto.Stopped = false;
            _auto.Assisting = true;
            _sendFails = 0;
            SetAuto(true);
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public void StopAutoThisBattle()
        {
            _auto.Stopped = true;
            _auto.Delay = 0;
            CancelAutoSwap();
        }

        /// <summary>Server đã bỏ lượt của mình (chế độ Online): thôi nhận nước ngay, tới khi lượt quái tới.</summary>
        // docs/app/battle-screen.md#số-thứ-tự-gói-trận
        public void LoseTurn()
        {
            if (Ended) return;
            _turnLost = true;
            _auto.Delay = 0;
            CancelAutoSwap();
        }

        public void OnTurn(bool playerTurn)
        {
            if (Ended) return;
            _sendFails = 0;
            if (!playerTurn) _turnLost = false;
            _pendingTurn = playerTurn ? 0 : 1;
            bool wasWaiting = _notice == TurnNotice.Waiting;
            _notice = TurnUnknown ? TurnNotice.First : TurnNotice.Seen;
            MobDelay = 0;
            if (wasWaiting) _stage.Waiting(false);
            // docs/app/battle-screen.md#lượt-quái-chưa-diễn
            if (State == BattleState.Input && _active == null && _pendingMob == null && !MobResultWaiting) TakeTurn();
        }

        bool TurnUnknown => _notice == TurnNotice.None || _notice == TurnNotice.Waiting;

        /// <summary>
        /// Kết quả của bên đang đi chờ diễn: lượt quái, hay mọi lượt khi xem trận. Lượt mình: kết quả nước của mình tới lúc không chờ gì
        /// (Online: nước client đã tưởng bị từ chối vì Notice khác + mạng chậm, server vẫn đi) diễn như nước quái, không thì bàn lệch.
        /// </summary>
        bool MobResultWaiting => _queue.Count > 0 && (Side == 1 || Watching || _queue.NextSide == 0);

        public void OnResult(MoveResult r)
        {
            if (r == null || Ended) return;
            _sendFails = 0;
            r.ArrivedTick = Now;
            if (r.Blow)
            {
                OnBlow(r);
                return;
            }
            if (r.Aborted)
            {
                // Không có nước nào để diễn: nước đổi chỗ đang chờ thì đổi lại; hết trận khi tới Idle/Input.
                _queue.Abort = r;
                if (Awaiting && _active == null) DropRequest();
                return;
            }
            if (r.Side == 0 && Awaiting && _active == null)
            {
                _active = r;
                return;
            }
            _queue.Add(r);
        }

        // game-server/docs/rules/battle.md#trận-tính-giờ: đòn theo đồng hồ của quái tới bất cứ lúc nào. Máu áp ngay theo thứ tự gói (sau
        // nước tới trước nó), nước đang diễn không bị ngắt, lượt không đổi, đồng hồ đếm lại tới đòn kế. Quái lao lên chém thì chờ hai người
        // rảnh (PlayBlows). Đòn hết trận đi đường hết trận không qua nước (như Aborted).
        void OnBlow(MoveResult r)
        {
            if (r.End)
            {
                // docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ: đòn hết trận cũng đặt lại thanh thời gian lúc quái chém (w69 đặt lại trước
                // khi xét kiểu gói, ShowBlow); đồng hồ số giữ nguyên tới lúc dừng.
                _queue.Abort = r;
                if (Awaiting && _active == null) DropRequest();
                return;
            }
            if (_active != null)
            {
                _queue.HoldBlow(r);
                return;
            }
            if (!Watching) _auto.Observe(r, null, _start.Side(r.Side), r.Side);
            _stage.ApplyUnits(r);
            _queue.ShowLater(r);
            _clock.Restart(r.ArrivedTick, r.NextMs);
            if (State != BattleState.Fill && State != BattleState.End) _stage.ClockStarted(_clock.StartTick, _clock.TurnMs);
        }

        /// <summary>
        /// Server từ chối nước vừa gửi (chế độ Online: chỉ có Notice, như "Chưa tới lượt", "Không đủ nội lực"): thôi chờ, nước đổi chỗ thì
        /// đổi lại, rồi trả lượt (hay nhận lượt server đã chuyển). Tự đánh không thử lại kỹ năng, bình trong lượt này.
        /// </summary>
        public void Reject()
        {
            if (!Awaiting || _active != null || Ended) return;
            _auto.RejectedThisTurn = true;
            DropRequest();
        }

        /// <summary>Thôi chờ kết quả nước đã gửi; đang diễn nước đổi chỗ thì đánh dấu phải đổi lại.</summary>
        void DropRequest() => _request = State == BattleState.Swap ? MoveRequest.Rejected : MoveRequest.None;

        /// <summary>Thôi chờ kết quả (không đụng tới cờ đổi lại).</summary>
        void StopAwaiting()
        {
            if (_request == MoveRequest.Awaiting) _request = MoveRequest.None;
        }

        public bool TryMove(Move m)
        {
            if (!AcceptsInput || !m.IsAdjacent) return false;
            if (m.R1 < 0 || m.C1 < 0 || m.R2 < 0 || m.C2 < 0 || m.R1 >= _board.Size || m.R2 >= _board.Size || m.C1 >= _board.Size || m.C2 >= _board.Size) return false;
            bool legal = Match3.Rules.IsLegal(_board, m);
            _auto.Delay = 0;
            CancelAutoSwap();
            if (legal)
            {
                _request = MoveRequest.Awaiting;
                _active = null;
                // docs/app/battle-screen.md#gửi-không-được-hay-không-có-trả-lời: không gửi được thì đổi lại như bị từ chối, không chờ mãi.
                if (!_stage.SendSwap(m))
                {
                    _request = MoveRequest.Rejected;
                    _sendFails++;
                }
            }
            _move = m;
            Change(BattleState.Swap);
            return true;
        }

        public bool TryCast(int skill)
        {
            if (!AcceptsAction) return false;
            _auto.Delay = 0;
            CancelAutoSwap();
            // docs/app/battle-screen.md#gửi-không-được-hay-không-có-trả-lời: không gửi được thì giữ lượt; tự đánh không thử lại kỹ năng,
            // bình trong lượt này.
            if (!_stage.SendSkill(skill))
            {
                _auto.RejectedThisTurn = true;
                _sendFails++;
                return false;
            }
            _request = MoveRequest.Awaiting;
            _active = null;
            Change(BattleState.Idle);
            return true;
        }

        public bool TryItem(int slot)
        {
            if (!AcceptsAction) return false;
            _auto.Delay = 0;
            CancelAutoSwap();
            if (!_stage.SendItem(slot))
            {
                _auto.RejectedThisTurn = true;
                _sendFails++;
                return false;
            }
            _request = MoveRequest.Awaiting;
            _active = null;
            Change(BattleState.Idle);
            return true;
        }

        public void Tick()
        {
            if (State == BattleState.Gone) return;
            Now++;
            if (MobDelay > 0 && --MobDelay == 0) _stage.RequestMobMove();
            if (_autoPause > 0 && --_autoPause == 0) PlayAutoSwap();
            if (_auto.CountDown() && AcceptsInput) PlayAuto();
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
                    RunFill();
                    break;
                case BattleState.Swap:
                    RunSwap();
                    break;
                case BattleState.Input:
                    RunInput();
                    break;
                case BattleState.End:
                    _stage.ShowEnd(Won);
                    Change(BattleState.Leave);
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
                default:
                    BattleState? next = BattlePacing.Follows(State);
                    if (next.HasValue) Change(next.Value);
                    break;
            }
        }

        void RunFill()
        {
            if (TurnUnknown)
            {
                _notice = TurnNotice.Waiting;
                _stage.Waiting(true);
            }
            Change(BattleState.Idle);
        }

        void RunSwap()
        {
            if (Awaiting && _active == null) return;
            if (_request == MoveRequest.Rejected)
            {
                _request = MoveRequest.None;
                Change(BattleState.SwapBack);
                return;
            }
            _request = MoveRequest.None;
            if (_active != null)
            {
                Outcome o = Match3.Rules.Settle(_board, new ListRefill(_active.Refill));
                _settled = o;
                _waves = o.Waves;
                _wave = 0;
                Change(_waves.Count > 0 ? BattleState.Clear : BattleState.SwapBack);
            }
            else Change(Match3.Rules.HasRun(_board) ? BattleState.Clear : BattleState.SwapBack);
        }

        void RunInput()
        {
            if (_queue.Abort != null) Change(BattleState.Idle);
            else if (PlayBlows()) { }
            else if (MobResultWaiting && _queue.NextIsCast) BeginCast(_queue.Take());
            else if (MobResultWaiting) BeginMobMove();
            else if (TimedOut) TimeOut();
            else
            {
                if (Side == 0 && !Watching && _hint.Due(Now)) Hint();
                RearmAuto();
            }
        }

        /// <summary>
        /// Diễn đòn theo giờ đang chờ khi rảnh: không chờ kết quả nước, không còn nước chưa áp, hai người đã về chỗ. True khi còn đòn chờ
        /// hay đang diễn (không nhận nước, không hẹn tự đánh).
        /// </summary>
        bool PlayBlows()
        {
            if (_blowShowing)
            {
                if (!FightersReady()) return true;
                _blowShowing = false;
            }
            if (_queue.BlowShows == 0) return false;
            if (Awaiting || _active != null || !FightersReady()) return true;
            ShowBlow(_queue.TakeShow()!);
            _blowShowing = true;
            return true;
        }

        /// <summary>Quái chém: diễn đòn, thanh thời gian về 0 từ lúc này (<see cref="TurnClock.MarkSwing"/>).</summary>
        void ShowBlow(MoveResult blow)
        {
            _clock.MarkSwing(Now, blow.End);
            _stage.ShowBlow(blow);
        }

        /// <summary>
        /// Bản làm lại (12/12): tự đánh chỉ được hẹn giờ lúc vào Input (<c>Enter</c>) và lúc bật. Lần đếm xong mà chưa đi được (lúc đó
        /// không nhận nước, chưa chọn được nước, gửi không được) thì trước đây tự đánh đứng tới hết trận, nhất là trận tính giờ (đòn quái
        /// không đưa lại về Input). Còn ở Input, nhận nước, không hẹn gì thì hẹn lại (docs/app/battle-skills.md#nhịp-tự-chơi).
        /// </summary>
        void RearmAuto()
        {
            if (AutoActive && AcceptsInput && _auto.Delay == 0 && _autoPause == 0 && _autoSwap == null && !AutoSendsFailing)
                _auto.Delay = _auto.NextWait(Now);
        }

        bool AutoSendsFailing => _sendFails >= BattleFlowSpec.Auto.MaxSendFails;

        // docs/app/battle-screen.md#đồng-hồ-lượt
        bool TimedOut => Side == 0 && !Ended && Kind == BattleFlowSpec.TimeoutKind && _clock.ElapsedMs(Now) >= _clock.TurnMs;

        void TimeOut()
        {
            _turnOpen = false;
            Change(BattleState.Idle);
        }

        void BeginCast(MoveResult r)
        {
            _active = r;
            _casting = false;
            Change(BattleState.Idle);
        }

        void RunIdle()
        {
            if (_end != null)
            {
                TryEnd();
                return;
            }
            if (_queue.Abort != null && _pendingMob == null)
            {
                // Kết quả đã tới mà chưa áp (nước đang diễn, kỹ năng chưa đánh) và các đòn giữ sau nó: áp máu, nội lực trước rồi mới hết trận.
                if (_active != null) ApplyBeforeAbort();
                _active = _queue.TakeAbort();
                StopAwaiting();
            }
            if (Awaiting && _active == null) return;
            if (_active != null && _active.Skill > 0 && !_casting)
            {
                StartCast();
                return;
            }
            _casting = false;
            // Đòn hết trận: chờ nước của mình diễn xong rồi quái mới chém.
            if (_active != null && _active.Blow && !FightersReady()) return;
            if (_active != null)
            {
                bool item = _active.ItemUsed;
                if (!ApplyActive()) return;
                // docs/app/battle-screen.md#dùng-bình-trong-trận
                if (item)
                {
                    Change(BattleState.Item);
                    return;
                }
            }
            NextAfterResult();
        }

        // docs/app/battle-skills.md#chờ-hai-người-rảnh-trước-kỹ-năng
        void StartCast()
        {
            if (!FightersReady()) return;
            StopAwaiting();
            _casting = true;
            if (_active!.Fire)
                foreach (int cell in _active.Cells) _board[cell] = Piece.FireSword;
            Change(BattleState.Skill);
        }

        /// <summary>Áp kết quả nước vừa diễn xong; false khi trận đổi hướng (hết trận, bàn mới) và Idle dừng ở đây.</summary>
        bool ApplyActive()
        {
            MoveResult r = _active!;
            _active = null;
            // Hết trận ghi trước mọi lời gọi màn/tự đánh: một lỗi ném ra giữa chừng không làm mất gói hết trận (Idle tick sau vẫn TryEnd).
            if (r.End)
            {
                Ended = true;
                Won = r.Won;
                _end = r;
            }
            // Kết quả của nước đang chờ (bình) đã tới: thôi chờ, không thì RunIdle dừng mãi ở dòng "Awaiting && _active == null"
            // và trận đứng im sau khi dùng bình (Online: server đã đi lượt quái, client không hỏi tới).
            StopAwaiting();
            _waves = new List<Wave>();
            if (r.Skill <= 0) _auto.NoteResult(r.ArrivedTick);
            // Bên đi trong _start chưa nhận kết quả này: tự đánh học giá trị quân từ trước/sau (docs/app/auto-fight-levels.md#học-giá-trị-quân).
            // Xem trận: nước của người khác, không phải quái của mình, nên không học.
            if (_settled != null && r.Side == 0) TrialPlan.Drown(_settled, _start.Trial);
            if (!Watching) _auto.Observe(r, r.Skill > 0 ? null : _settled, _start.Side(r.Side), r.Side);
            _settled = null;
            _stage.ApplyUnits(r);
            if (r.Blow) ShowBlow(r);
            if (!r.End)
                while (_queue.TakeHeldBlow() is MoveResult blow) OnBlow(blow);
            CheckCrc(r);
            if (Kind != BattleFlowSpec.Count.SkipKind) _turnsLeft += r.ExtraTurns;
            if (r.End)
            {
                TryEnd();
                return false;
            }
            if (r.Reshuffle != null)
            {
                _board = new Board(r.Reshuffle);
                Change(BattleState.NoMove);
                return false;
            }
            if (!r.ExtraTurn) _turnOpen = false;
            return true;
        }

        /// <summary>Hết trận tới trước khi áp <c>_active</c>: chỉ áp đơn vị (gói mang giá trị tuyệt đối), không diễn, không xét lượt.</summary>
        void ApplyBeforeAbort()
        {
            MoveResult r = _active!;
            _active = null;
            _casting = false;
            _settled = null;
            _stage.ApplyUnits(r);
            while (_queue.TakeHeldBlow() is MoveResult blow) _stage.ApplyUnits(blow);
        }

        /// <summary>Idle không còn nước để áp: diễn nước quái kế, nhận lượt mới, hay về chờ nước trong lượt của mình.</summary>
        void NextAfterResult()
        {
            if (MobResultWaiting && _turnOpen)
            {
                if (_queue.NextIsCast) BeginCast(_queue.Take());
                else BeginMobMove();
                return;
            }
            if (_pendingTurn.HasValue)
            {
                TakeTurn();
                return;
            }
            if (Side == 0 && _turnOpen && !Ended && !Watching)
            {
                _clock.KeepRunningOnce();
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
            if (!FightersReady()) return;
            Reward = _end!.Reward;
            _end = null;
            _stage.TakeEnd(Won);
            Change(BattleState.End);
        }

        /// <summary>
        /// Hai người đã rảnh (game gốc chờ mãi). Bản làm lại (khác gốc, 12/12): chờ quá <see cref="BattleFlowSpec.End.SettleTicks"/> thì
        /// đưa cả hai về chỗ đứng rồi đi tiếp, để một hoạt cảnh kẹt không làm treo trận sau khi server đã xong
        /// (docs/app/battle-screen.md#lưới-an-toàn-chờ-hai-người-rảnh).
        /// </summary>
        bool FightersReady()
        {
            if (_stage.FightersSettled)
            {
                _settleWait = 0;
                return true;
            }
            if (++_settleWait < BattleFlowSpec.End.SettleTicks) return false;
            _settleWait = 0;
            _stage.SettleFighters();
            return true;
        }

        void TakeTurn()
        {
            int side = _pendingTurn ?? Side;
            _pendingTurn = null;
            Side = side;
            _turnOpen = true;
            _auto.RejectedThisTurn = false;
            // Trận tính giờ: đồng hồ là của đòn quái (BattleBlow), nước của mình không đặt lại.
            _clock.OpenTurn(Now);
            // Xem trận vào giữa lượt: lượt đầu chỉ còn số giây server báo (WatchStart).
            if (_resumeMs > 0)
            {
                _clock.Resume(Now, _resumeMs);
                _resumeMs = 0;
            }
            _hint.Restart(Now);
            Change(BattleState.Turn);
            if (side != 1 && !Watching) return;
            if (_notice == TurnNotice.First)
            {
                MobDelay = BattleFlowSpec.Mob.RequestDelay;
                _notice = TurnNotice.Seen;
            }
            else _stage.RequestMobMove();
        }

        void BeginMobMove()
        {
            _pendingMob = _queue.Take();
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
            StopAwaiting();
            _move = r.Move;
            Change(BattleState.Swap);
        }

        void PlayAuto()
        {
            if (AutoSendsFailing) return;
            AutoChoice c = _auto.Decide(_board, _start, _turnsLeft);
            switch (c.Kind)
            {
                case AutoChoiceKind.Skill:
                    TryCast(c.SkillId);
                    break;
                case AutoChoiceKind.Item:
                    // Bình máu gửi không được: chưa uống, còn được chọn lại trong trận (Decide đã đếm PotionsTaken trước khi gửi).
                    if (!TryItem(c.Slot) && c.HpPotion) _auto.Config.PotionsTaken--;
                    break;
                case AutoChoiceKind.Swap:
                    _autoSwap = c.Move;
                    _autoPause = BattleFlowSpec.Auto.CursorPause;
                    _stage.AutoGlide(c.Move);
                    break;
            }
        }

        void PlayAutoSwap()
        {
            Move? m = _autoSwap;
            _autoSwap = null;
            if (m.HasValue && AcceptsInput && AutoActive) TryMove(m.Value);
        }

        void CancelAutoSwap()
        {
            _autoSwap = null;
            _autoPause = 0;
        }

        void Hint()
        {
            Move? move = _hint.Pick(_board);
            if (move.HasValue) _stage.ShowHint(move.Value);
        }

        void Change(BattleState s)
        {
            _stage.HideHint();
            if (_clock.StopsOn(s, Ended)) _stage.ClockStopped();
            State = s;
            Wait = 0;
            _settleWait = 0;
            if (!Enter(s)) return;
            Entered?.Invoke(s);
        }

        /// <summary>Việc lúc vào trạng thái <paramref name="s"/> và số tick chờ của nó; false khi đã đổi tiếp sang trạng thái khác.</summary>
        bool Enter(BattleState s)
        {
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
                    return EnterClear();
                case BattleState.Drop:
                    Wave w = _waves[_wave++];
                    _stage.DropWave(w);
                    Wait = BattlePacing.DropWait(w, _board.Size);
                    break;
                case BattleState.Turn:
                    EnterTurn();
                    break;
                case BattleState.Input:
                    _stage.ClockStarted(_clock.StartTick, _clock.TurnMs);
                    if (AutoActive && Side == 0) _auto.Delay = _auto.NextWait(Now);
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
                case BattleState.Item:
                    Wait = BattleFlowSpec.ItemWait;
                    break;
                case BattleState.Skill:
                    Wait = BattlePacing.CastWait(_active!.Skill, _stage.CastSkill(_active));
                    break;
            }
            return true;
        }

        /// <summary>Đợt ăn quân kế; hết đợt thì về Idle (false). Không có đợt nào mà bàn còn hàng ba thì tự tính trên bàn.</summary>
        bool EnterClear()
        {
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
                    return false;
                }
            }
            _stage.ClearWave(_waves[_wave], _wave, Side);
            Wait = BattleFlowSpec.ClearWait;
            return true;
        }

        void EnterTurn()
        {
            ShowCount();
            bool changed = Side != _bannerSide;
            if (BattlePacing.TurnSound(changed, Kind)) _stage.Sound(SoundTurn);
            _bannerSide = Side;
            _stage.ShowTurn(Side, changed);
            Wait = BattlePacing.TurnWait(Side, changed);
        }

        // docs/app/battle-screen.md#còn-n-lượt
        void ShowCount()
        {
            _turnsLeft = Math.Max(BattleFlowSpec.Count.Floor, _turnsLeft);
            if (_turnsLeft < BattleFlowSpec.Count.MinShown) return;
            _stage.ShowCount(Side, _turnsLeft);
            _turnsLeft--;
        }
    }
}
