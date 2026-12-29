namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Đồng hồ lượt của <see cref="BattleFlow"/> (docs/app/battle-screen.md#đồng-hồ-lượt): tick bắt đầu lượt, độ dài lượt, và thanh thời
    /// gian của trận tính giờ (docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ). Đếm bằng tick của trận (<see cref="BattleFlow.Now"/>).
    /// </summary>
    public sealed class TurnClock
    {
        readonly bool _timed;
        /// <summary>Mốc và độ dài của thanh thời gian từ lần quái chém đầu (hay đòn đầu tới); -1: thanh theo <see cref="StartTick"/>.</summary>
        int _barTick = -1, _barMs;
        bool _keepRunning;

        /// <param name="timed">trận tính giờ: đồng hồ là của đòn quái, nước của mình không đặt lại.</param>
        public TurnClock(int turnMs, bool timed)
        {
            TurnMs = turnMs;
            _timed = timed;
        }

        public int TurnMs { get; private set; }
        /// <summary>Tick bắt đầu lượt (hay tới đòn kế, trận tính giờ).</summary>
        public int StartTick { get; private set; }
        /// <summary>Đã đặt mốc lần nào chưa (lượt đầu, hay BattleStart của trận tính giờ).</summary>
        public bool Started { get; private set; }

        public int ElapsedMs(int now) => (now - StartTick) * BattleFlowSpec.TickMs;
        public int RemainingMs(int now) => TurnMs - ElapsedMs(now);

        /// <summary>
        /// Số ms của thanh thời gian (trận tính giờ), đếm từ lần quái chém gần nhất (<see cref="MarkSwing"/>), không từ lúc gói đòn tới:
        /// quái chém có thể chờ nước của mình diễn xong.
        /// </summary>
        public int BlowElapsedMs(int now) => (now - (_barTick >= 0 ? _barTick : StartTick)) * BattleFlowSpec.TickMs;

        /// <summary>Độ dài thanh thời gian (đầy khi <see cref="BlowElapsedMs"/> tới đây): từ lần quái chém tới đòn kế.</summary>
        public int BlowBarMs => _barTick >= 0 ? _barMs : TurnMs;

        /// <summary>Đặt mốc ở <paramref name="tick"/> (trận tính giờ: server đếm tới đòn đầu từ lúc gửi BattleStart).</summary>
        public void StartAt(int tick)
        {
            StartTick = tick;
            Started = true;
        }

        /// <summary>Đòn theo giờ tới: đếm lại từ <paramref name="tick"/>, tới đòn kế sau <paramref name="nextMs"/> (0: giữ độ dài cũ).</summary>
        public void Restart(int tick, int nextMs)
        {
            // Thanh thời gian giữ đoạn cũ (đầy, chớp) tới lúc quái chém (MarkSwing).
            if (_barTick < 0)
            {
                _barTick = StartTick;
                _barMs = TurnMs;
            }
            if (nextMs > 0) TurnMs = nextMs;
            StartTick = tick;
            Started = true;
        }

        /// <summary>Lượt mới: đặt mốc ở <paramref name="now"/>; trận tính giờ chỉ đặt lần đầu.</summary>
        public void OpenTurn(int now)
        {
            if (!_timed || !Started) StartTick = now;
            Started = true;
        }

        /// <summary>Lượt đã chạy dở lúc vào (xem trận giữa lượt): lùi mốc để còn <paramref name="remainingMs"/>.</summary>
        public void Resume(int now, int remainingMs)
        {
            if (remainingMs <= 0 || remainingMs >= TurnMs) return;
            StartTick = now - (TurnMs - remainingMs) / BattleFlowSpec.TickMs;
        }

        /// <summary>
        /// Quái chém ở <paramref name="now"/> (docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ, <c>w69</c>): thanh thời gian về 0 và đầy đúng
        /// lúc đòn kế tới (đòn kế sắp tới hay đã trễ thì đầy luôn); đòn hết trận (<paramref name="end"/>) giữ độ dài cũ. Đồng hồ số giữ nguyên.
        /// </summary>
        public void MarkSwing(int now, bool end)
        {
            _barMs = end ? TurnMs : System.Math.Max(0, RemainingMs(now));
            _barTick = now;
        }

        /// <summary>Lần đổi trạng thái kế không dừng đồng hồ (về lại chờ nước trong cùng lượt).</summary>
        public void KeepRunningOnce() => _keepRunning = true;

        /// <summary>
        /// Đổi sang trạng thái <paramref name="next"/>: true khi phải dừng đồng hồ. Trận tính giờ: đồng hồ tới đòn quái chạy cả lúc
        /// diễn nước của mình, tới khi hết trận. Xoá cờ <see cref="KeepRunningOnce"/>.
        /// </summary>
        public bool StopsOn(BattleState next, bool ended)
        {
            bool stop = !BattlePacing.ClockRuns(next) && !_keepRunning && !(_timed && next != BattleState.End && !ended);
            _keepRunning = false;
            return stop;
        }
    }
}
