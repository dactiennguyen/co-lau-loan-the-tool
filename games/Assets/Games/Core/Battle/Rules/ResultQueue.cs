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
        readonly Queue<MoveResult> _blows = new Queue<MoveResult>();
        readonly Queue<MoveResult> _shows = new Queue<MoveResult>();

        /// <summary>Kết quả hết trận không qua nước: diễn khi tới Idle/Input, bỏ mọi kết quả khác.</summary>
        public MoveResult? Abort { get; set; }

        /// <summary>
        /// Giữ một đòn theo giờ tới khi kết quả nước của mình chưa áp: áp sau nước đó (kết quả nước mang HP tuyệt đối từ trước đòn).
        /// Nước diễn lâu thì có thể tới nhiều đòn: giữ hết, đúng thứ tự tới.
        /// </summary>
        public void HoldBlow(MoveResult b) => _blows.Enqueue(b);

        /// <summary>Số đòn theo giờ đang giữ.</summary>
        public int HeldBlows => _blows.Count;

        /// <summary>
        /// Đòn theo giờ đã áp máu nhưng chưa diễn (quái lao lên chém, số sát thương, thanh máu): diễn khi hai người rảnh, để không chồng
        /// lên nước của mình.
        /// </summary>
        public void ShowLater(MoveResult b) => _shows.Enqueue(b);

        /// <summary>Số đòn theo giờ chờ diễn.</summary>
        public int BlowShows => _shows.Count;

        /// <summary>Đòn chờ diễn tới sớm nhất; null khi hết.</summary>
        public MoveResult? TakeShow() => _shows.Count > 0 ? _shows.Dequeue() : null;

        public int Count => _waiting.Count;
        /// <summary>Kết quả kế là kỹ năng (diễn bằng trạng thái Skill, không lướt quân).</summary>
        public bool NextIsCast => _waiting.Count > 0 && _waiting.Peek().Skill > 0;

        /// <summary>Bên của kết quả kế; −1 khi hàng đợi trống.</summary>
        public int NextSide => _waiting.Count > 0 ? _waiting.Peek().Side : -1;

        public void Add(MoveResult r) => _waiting.Enqueue(r);
        public MoveResult Take() => _waiting.Dequeue();

        /// <summary>Lấy kết quả hết trận ra diễn: bỏ đòn đang giữ và mọi kết quả còn chờ.</summary>
        public MoveResult? TakeAbort()
        {
            MoveResult? a = Abort;
            Abort = null;
            _blows.Clear();
            _shows.Clear();
            _waiting.Clear();
            return a;
        }

        /// <summary>Đòn đang giữ tới sớm nhất; null khi hết.</summary>
        public MoveResult? TakeHeldBlow() => _blows.Count > 0 ? _blows.Dequeue() : null;
    }
}
