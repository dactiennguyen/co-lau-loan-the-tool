using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Boss
{
    /// <summary>
    /// Boss thế giới của chế độ Online (Bạch Hổ; game-server/docs/rules/boss.md): giữ máu chung (BossHp) mới nhất của mỗi spawn và
    /// bảng công trạng (BossBoard) mới nhất. Server gửi BossHp ngay sau BattleStart của trận boss thế giới, nên
    /// <see cref="IsWorldBoss"/> của spawn trận đang đánh là dấu hiệu hiện nút Bảng công trạng trong trận. Event chạy trên luồng gọi
    /// Pump (Unity: luồng chính). Lịch sử Bạch Hổ (BossHistory, BossSession) là phần riêng của bản làm lại, game gốc không có.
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
            r.On(Opcodes.S2C.BossHistory, f =>
            {
                History = BossMessages.History(f.Payload);
                HistoryChanged?.Invoke(History);
            });
            r.On(Opcodes.S2C.BossSession, f =>
            {
                Session = BossMessages.Session(f.Payload);
                SessionChanged?.Invoke(Session);
            });
        }

        /// <summary>Bảng nhận gần nhất; null khi chưa hỏi lần nào trong phiên đăng nhập.</summary>
        public BossBoard? Board { get; private set; }

        /// <summary>Trang Lịch sử nhận gần nhất; null khi chưa hỏi lần nào trong phiên đăng nhập.</summary>
        public BossHistoryPage? History { get; private set; }

        /// <summary>Bảng của phiên cũ nhận gần nhất (BossSession); null khi chưa hỏi.</summary>
        public BossPastSession? Session { get; private set; }

        /// <summary>Máu chung mới nhất của spawn; null khi chưa nhận.</summary>
        public BossHp? Hp(uint spawn) => _hp.TryGetValue(spawn, out BossHp h) ? h : null;

        /// <summary>Spawn là boss thế giới (đã nhận BossHp hay BossBoard của nó).</summary>
        public bool IsWorldBoss(uint spawn) => spawn != 0 && (_hp.ContainsKey(spawn) || Board?.Spawn == spawn);

        public event Action<BossHp>? HpChanged;
        public event Action<BossBoard>? BoardChanged;
        public event Action<BossHistoryPage>? HistoryChanged;
        public event Action<BossPastSession>? SessionChanged;

        /// <summary>Hỏi bảng của spawn; 0 (mặc định) là boss thế giới đã biết gần nhất, chưa biết thì để server chọn.</summary>
        public bool AskBoard(uint spawn = 0) => _send(Opcodes.C2S.BossBoard, BossMessages.AskBoard(spawn != 0 ? spawn : Board?.Spawn ?? 0));

        /// <summary>Hỏi một trang Lịch sử (từ 1) của cùng boss với <see cref="AskBoard"/>: spawn đã biết gần nhất, chưa biết thì 0.</summary>
        public bool AskHistory(int page) =>
            _send(Opcodes.C2S.BossHistory, BossMessages.AskHistory(Board?.Spawn ?? History?.Spawn ?? 0, Math.Max(1, Math.Min(page, ushort.MaxValue))));

        /// <summary>Hỏi bảng đầy đủ của một phiên trong Lịch sử (<see cref="BossHistoryEntry.Id"/>).</summary>
        public bool AskSession(ulong id) => _send(Opcodes.C2S.BossSession, BossMessages.AskSession(id));

        /// <summary>Đăng xuất, mất kết nối: quên máu, bảng và lịch sử của phiên cũ.</summary>
        public void Reset()
        {
            _hp.Clear();
            Board = null;
            History = null;
            Session = null;
        }
    }
}
