using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Boss
{
    /// <summary>
    /// Boss thế giới của chế độ Online (Bạch Hổ; game-server/docs/rules/boss.md): giữ máu chung (BossHp) mới nhất của mỗi spawn và
    /// bảng công trạng (BossBoard) mới nhất. Server gửi BossHp ngay sau BattleStart của trận boss thế giới, nên
    /// <see cref="IsWorldBoss"/> của spawn trận đang đánh là dấu hiệu hiện nút Bảng công trạng trong trận. Event chạy trên luồng gọi
    /// Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteBoss
    {
        readonly Func<int, byte[], bool> _send;
        readonly Dictionary<uint, BossHp> _hp = new Dictionary<uint, BossHp>();

        public RemoteBoss(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteBoss(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.BossHp, f =>
            {
                BossHp h = BossMessages.Hp(f.Payload);
                _hp[h.Spawn] = h;
                // Máu tới sau bảng (cùng phiên): bảng đang mở thấy % mới mà không cần hỏi lại.
                if (Board != null && Board.Spawn == h.Spawn && Board.Session == h.Session && Board.State == BossState.Open) Board.Hp = h.Hp;
                HpChanged?.Invoke(h);
            });
            r.On(Opcodes.S2C.BossBoard, f =>
            {
                Board = BossMessages.Board(f.Payload);
                BoardChanged?.Invoke(Board);
            });
        }

        /// <summary>Bảng nhận gần nhất; null khi chưa hỏi lần nào trong phiên đăng nhập.</summary>
        public BossBoard? Board { get; private set; }

        /// <summary>Máu chung mới nhất của spawn; null khi chưa nhận.</summary>
        public BossHp? Hp(uint spawn) => _hp.TryGetValue(spawn, out BossHp h) ? h : null;

        /// <summary>Spawn là boss thế giới (đã nhận BossHp hay BossBoard của nó).</summary>
        public bool IsWorldBoss(uint spawn) => spawn != 0 && (_hp.ContainsKey(spawn) || Board?.Spawn == spawn);

        public event Action<BossHp>? HpChanged;
        public event Action<BossBoard>? BoardChanged;

        /// <summary>Hỏi bảng của spawn; 0 (mặc định) là boss thế giới đã biết gần nhất, chưa biết thì để server chọn.</summary>
        public bool AskBoard(uint spawn = 0) => _send(Opcodes.C2S.BossBoard, BossMessages.AskBoard(spawn != 0 ? spawn : Board?.Spawn ?? 0));

        /// <summary>Đăng xuất, mất kết nối: quên máu và bảng của phiên cũ.</summary>
        public void Reset()
        {
            _hp.Clear();
            Board = null;
        }
    }
}
