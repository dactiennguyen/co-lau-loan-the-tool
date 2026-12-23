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
        readonly List<RankingTab> _arenaTabs = new List<RankingTab>();
        readonly Dictionary<int, RankingBoard> _boards = new Dictionary<int, RankingBoard>();
        bool _arenaOpening;

        /// <summary>Mã tab đầu của BXH Đấu Trường (7 "Đấu 30+" … 10 "Đấu 151+", chỉ mở từ dòng "Bảng xếp hạng" của Lôi Đài Quan).</summary>
        public const int ArenaFirstTab = 7;

        /// <summary>Mã tab cuối của BXH Đấu Trường. Mã sau đó là tab của BXH chung (11 "Danh vọng",
        /// game-server/docs/rules/ranking.md).</summary>
        public const int ArenaLastTab = 10;

        /// <summary>Tab của BXH Đấu Trường (game-server/docs/rules/arena.md#đấu-trường-xếp-hạng).</summary>
        public static bool IsArenaTab(int tab) => tab >= ArenaFirstTab && tab <= ArenaLastTab;

        public RemoteRanking(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteRanking(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.RankingTabs, f =>
            {
                List<RankingTab> tabs = RankingMessages.Tabs(f.Payload);
                // Lôi Đài Quan › Bảng xếp hạng: server gửi bốn tab Đấu Trường rồi RankingList của bậc mình; giữ riêng, không thay tab chung.
                bool arena = tabs.Count > 0 && tabs.TrueForAll(t => IsArenaTab(t.Id));
                List<RankingTab> into = arena ? _arenaTabs : _tabs;
                into.Clear();
                into.AddRange(tabs);
                _arenaOpening = arena;
                Changed?.Invoke();
            });
            r.On(Opcodes.S2C.RankingList, f =>
            {
                RankingBoard b = RankingMessages.List(f.Payload);
                _boards[b.Tab] = b;
                Changed?.Invoke();
                if (!_arenaOpening || !IsArenaTab(b.Tab)) return;
                _arenaOpening = false;
                ArenaOpened?.Invoke(b.Tab);
            });
        }

        /// <summary>Tab của server (RankingTabs gần nhất); rỗng khi chưa mở bảng lần nào trong phiên.</summary>
        public IReadOnlyList<RankingTab> Tabs => _tabs;

        /// <summary>Tab BXH Đấu Trường (RankingTabs của Lôi Đài Quan gần nhất); rỗng khi chưa mở lần nào trong phiên.</summary>
        public IReadOnlyList<RankingTab> ArenaTabs => _arenaTabs;

        /// <summary>Server vừa mở BXH Đấu Trường (RankingTabs tab 7–10 rồi RankingList của tab này, bậc của mình): client mở cửa sổ ở tab đó.</summary>
        public event Action<int>? ArenaOpened;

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
            _arenaTabs.Clear();
            _boards.Clear();
            _arenaOpening = false;
        }
    }
}
