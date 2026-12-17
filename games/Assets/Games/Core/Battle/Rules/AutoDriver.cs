using System;
using Games.Core.Match3;

namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Tự đánh trong một trận (docs/app/auto-fight-levels.md): bật/tắt, đếm ngược tới lúc chọn nước (docs/app/battle-skills.md#nhịp-tự-chơi),
    /// hỏi <see cref="IBattleAdvisor"/> và cho nó xem kết quả. <see cref="BattleFlow"/> quyết định lúc nào được đi và thực hiện nước.
    /// </summary>
    public sealed class AutoDriver
    {
        const int NoResult = int.MinValue;

        readonly IBattleAdvisor _advisor;
        readonly Random _rng;
        int _resultTick = NoResult;

        public AutoDriver(IBattleAdvisor advisor, AutoPlayConfig config, Random? rng = null)
        {
            _advisor = advisor;
            _rng = rng ?? new Random();
            Config = config;
        }

        /// <summary>Cài đặt tự chơi của trận này (<c>com.mh.a.sqa</c>).</summary>
        public AutoPlayConfig Config { get; }
        /// <summary>Nút Tự động đang bật.</summary>
        public bool On { get; set; }
        /// <summary>Đã tắt tự đánh cho riêng trận này (docs/app/battle-screen.md#nút-trong-trận-comgtsqad).</summary>
        public bool Stopped { get; set; }
        public bool Active => On && !Stopped;
        /// <summary>Máy đang đánh nốt một trận tay: nhịp có phần ngẫu nhiên (<see cref="BattleFlowSpec.Auto.AssistSpreadMs"/>).</summary>
        public bool Assisting { get; set; }
        /// <summary>Trận tính giờ: nhịp ngắn (<see cref="BattleFlowSpec.Auto.TimedMoveMs"/>).</summary>
        public bool Timed { get; set; }
        /// <summary>Số tick còn tới lúc chọn nước; 0 là không chờ.</summary>
        public int Delay { get; set; }
        /// <summary>Máy chủ vừa từ chối lần chọn trước trong lượt này: không thử lại kỹ năng, bình.</summary>
        public bool RejectedThisTurn { get; set; }

        /// <summary>Đếm một tick: true đúng tick hết giờ chờ.</summary>
        public bool CountDown() => Delay > 0 && --Delay == 0;

        /// <summary>Kết quả một nước (không phải kỹ năng) tới ở <paramref name="tick"/>: nhịp tự chơi chờ thêm sau nó.</summary>
        public void NoteResult(int tick) => _resultTick = tick;

        // docs/app/battle-skills.md#nhịp-tự-chơi
        /// <summary>Số tick chờ trước khi chọn nước: <see cref="BattleFlowSpec.Auto.MoveMs"/> kể từ lúc bàn nhận nước (rơi xong, hiện xong
        /// chữ lượt), không sớm hơn mốc của game gốc sau gói kết quả đổi viên trước (<c>sqa.a7</c>). Game gốc 700 + ngẫu nhiên 0…700;
        /// bản làm lại cố định, trừ lúc đánh nốt trận tay (<see cref="Assisting"/>). Trận tính giờ (<see cref="Timed"/>) chờ ngắn hơn và bỏ mốc đó.</summary>
        public int NextWait(int now)
        {
            int ticks = Ceil(Timed ? BattleFlowSpec.Auto.TimedMoveMs : BattleFlowSpec.Auto.MoveMs);
            if (!Timed && _resultTick != NoResult)
                ticks = Math.Max(ticks, _resultTick + Ceil(BattleFlowSpec.Auto.AfterResultMs + BattleFlowSpec.Auto.GapMs) - now);
            if (Assisting) ticks += _rng.Next(Ceil(BattleFlowSpec.Auto.AssistSpreadMs) + 1);
            return Math.Max(1, ticks);
        }

        static int Ceil(int ms) => (ms + BattleFlowSpec.TickMs - 1) / BattleFlowSpec.TickMs;

        // Bên đi chưa nhận kết quả này: tự đánh học giá trị quân từ trước/sau (docs/app/auto-fight-levels.md#học-giá-trị-quân).
        public void Observe(MoveResult r, Outcome? settled, Fighter before, int side) => _advisor.Observe(r, settled, before, side);

        // docs/app/auto-fight-levels.md: thuật toán riêng của bản làm lại, chạy một lần mỗi lượt của mình (không chạy mỗi tick).
        /// <summary>Hành động cho lượt này; chọn bình máu thì đếm một bình đã uống trước khi gửi.</summary>
        public AutoChoice Decide(Board board, BattleStart start, int turnsLeft)
        {
            AutoChoice c = _advisor.Decide(board, start, Config, RejectedThisTurn, turnsLeft);
            if (c.Kind == AutoChoiceKind.Item && c.HpPotion) Config.PotionsTaken++;
            return c;
        }
    }
}
