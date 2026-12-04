using System.Collections.Generic;

namespace Games.Core.Battle.Rules
{
    /// <summary>
    /// Kết quả nước đã tới mà <see cref="BattleFlow"/> chưa diễn: hàng đợi nước (chủ yếu của quái), kết quả hết trận không qua nước
    /// (<see cref="MoveResult.Aborted"/>, đòn hết trận) và đòn theo giờ tới lúc nước của mình đang chờ áp.
    /// </summary>
    public sealed class ResultQueue
    {
        readonly Queue<MoveResult> _waiting = new Queue<MoveResult>();

        /// <summary>Kết quả hết trận không qua nước: diễn khi tới Idle/Input, bỏ mọi kết quả khác.</summary>
        public MoveResult? Abort { get; set; }

        /// <summary>
        /// Đòn theo giờ tới khi kết quả nước của mình chưa áp: áp sau nước đó (kết quả nước mang HP tuyệt đối từ trước đòn).
        /// </summary>
        public MoveResult? HeldBlow { get; set; }

        public int Count => _waiting.Count;
        /// <summary>Kết quả kế là kỹ năng (diễn bằng trạng thái Skill, không lướt quân).</summary>
        public bool NextIsCast => _waiting.Count > 0 && _waiting.Peek().Skill > 0;

        public void Add(MoveResult r) => _waiting.Enqueue(r);
        public MoveResult Take() => _waiting.Dequeue();

        /// <summary>Lấy kết quả hết trận ra diễn: bỏ đòn đang giữ và mọi kết quả còn chờ.</summary>
        public MoveResult? TakeAbort()
        {
            MoveResult? a = Abort;
            Abort = null;
            HeldBlow = null;
            _waiting.Clear();
            return a;
        }

        public MoveResult? TakeHeldBlow()
        {
            MoveResult? b = HeldBlow;
            HeldBlow = null;
            return b;
        }
    }
}
