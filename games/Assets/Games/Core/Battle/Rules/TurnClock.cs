namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Đồng hồ lượt của <see cref="BattleFlow"/> (docs/app/battle-screen.md#đồng-hồ-lượt): tick bắt đầu lượt, độ dài lượt, và thanh thời
    /// gian của trận tính giờ (docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ). Đếm bằng tick của trận (<see cref="BattleFlow.Now"/>).
    /// </summary>
    public sealed class TurnClock
    {
        readonly bool _timed;
        int _endBlowTick = -1;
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

        /// <summary>Số ms của thanh thời gian (trận tính giờ): như <see cref="ElapsedMs"/>, đòn hết trận đếm lại từ lúc tới.</summary>
        public int BlowElapsedMs(int now) => (now - (_endBlowTick >= 0 ? _endBlowTick : StartTick)) * BattleFlowSpec.TickMs;

        /// <summary>Đặt mốc ở <paramref name="tick"/> (trận tính giờ: server đếm tới đòn đầu từ lúc gửi BattleStart).</summary>
        public void StartAt(int tick)
        {
            StartTick = tick;
            Started = true;
        }

        /// <summary>Đòn theo giờ tới: đếm lại từ <paramref name="tick"/>, tới đòn kế sau <paramref name="nextMs"/> (0: giữ độ dài cũ).</summary>
        public void Restart(int tick, int nextMs)
        {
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

        /// <summary>Đòn hết trận tới ở <paramref name="tick"/>: thanh thời gian đếm lại, đồng hồ số giữ nguyên.</summary>
        public void MarkEndBlow(int tick) => _endBlowTick = tick;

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
