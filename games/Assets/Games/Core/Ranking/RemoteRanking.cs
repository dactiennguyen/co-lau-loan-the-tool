using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Ranking
{
    /// <summary>
    /// Bảng xếp hạng của chế độ Online (bước 6 của docs/remake/client-server-plan.md; game-server/docs/rules/ranking.md): mở bảng
    /// gửi RankingOpen 130 (server trả danh sách tab rồi tab 0), đổi tab gửi RankingTab 131. Giữ tab đã tải gần nhất của mỗi tab để
    /// mở lại hiện ngay trong lúc chờ số mới. Tab lạ: server trả Notice (client đã hiện toast). Event chạy trên luồng gọi Pump
    /// (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteRanking
    {
        readonly Func<int, byte[], bool> _send;
        readonly List<RankingTab> _tabs = new List<RankingTab>();
        readonly Dictionary<int, RankingBoard> _boards = new Dictionary<int, RankingBoard>();

        public RemoteRanking(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteRanking(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.RankingTabs, f =>
            {
                _tabs.Clear();
                _tabs.AddRange(RankingMessages.Tabs(f.Payload));
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.RankingList, f =>
            {
                RankingBoard b = RankingMessages.List(f.Payload);
                _boards[b.Tab] = b;
                Changed?.Invoke();
            });
        }

        /// <summary>Tab của server (RankingTabs gần nhất); rỗng khi chưa mở bảng lần nào trong phiên.</summary>
        public IReadOnlyList<RankingTab> Tabs => _tabs;

        /// <summary>Tab đã tải gần nhất; null khi chưa nhận.</summary>
        public RankingBoard? Board(int tab) => _boards.TryGetValue(tab, out RankingBoard b) ? b : null;

        /// <summary>Có gói xếp hạng vừa tới.</summary>
        public event Action? Changed;

        /// <summary>Mở bảng: server trả RankingTabs rồi RankingList của tab 0.</summary>
        public bool Open() => _send(Opcodes.C2S.RankingOpen, Array.Empty<byte>());

        public bool RequestTab(int tab) => _send(Opcodes.C2S.RankingTab, RankingMessages.Tab(tab));

        /// <summary>Đăng xuất, mất kết nối: quên bảng của phiên cũ (hạng của mình thuộc nhân vật cũ).</summary>
        public void Reset()
        {
            _tabs.Clear();
            _boards.Clear();
        }
    }
}
