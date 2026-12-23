using System.Collections.Generic;
using Games.Core.Ranking;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bảng xếp hạng qua server (chế độ Online, bước 6 của docs/remake/client-server-plan.md; game-server/docs/rules/ranking.md).
    /// Chỉ gửi gói: số về bằng RankingTabs, RankingList (đổ vào <see cref="HudState"/> bằng <see cref="HudRanking.Apply"/>), tab lạ
    /// bằng Notice.
    /// </summary>
    public interface IHudRanking
    {
        /// <summary>Cửa sổ BXH vừa mở ở tab <paramref name="tab"/> (mã tab của server).</summary>
        void Opened(int tab);

        /// <summary>Người chơi bấm sang tab <paramref name="tab"/> (mã tab của server).</summary>
        void TabPicked(int tab);

        /// <summary>Cửa sổ sắp mở (<paramref name="arena"/>: BXH Đấu Trường server vừa gửi): đổ lại tab của nguồn đó vào <see cref="HudState"/>.</summary>
        void Opening(bool arena);
    }

    /// <summary>Đổ bảng của server (<see cref="RemoteRanking"/>) vào <see cref="RankingState"/>, thay dữ liệu mẫu của nguồn giả.</summary>
    public static class HudRanking
    {
        /// <summary>
        /// Tab theo RankingTabs của server (chưa nhận thì giữ tab của client: cùng mã, cùng tên). Tab chưa tải: dòng
        /// <see cref="RankingState.RankList.Loading"/>. Hạng của mình 0 của server thành -1 ("Bạn chưa có tên trong bảng").
        /// </summary>
        public static void Apply(RankingState s, RemoteRanking r)
        {
            // BXH Đấu Trường chỉ có tab 7–10 (Lôi Đài Quan); BXH chung lấy tab của RankingOpen (0–6 và tab server thêm sau như 11
            // "Danh vọng"), chưa nhận thì giữ tab 0–6 của client.
            IReadOnlyList<RankingTab> tabs = s.Arena ? r.ArenaTabs : r.Tabs;
            if (tabs.Count > 0)
            {
                s.Tabs = new List<RankingState.RankTab>();
                foreach (RankingTab t in tabs) s.Tabs.Add(new RankingState.RankTab { Id = t.Id, Name = t.Name, Column = t.Column });
            }
            else if (!s.Arena && s.Tabs.Exists(t => RemoteRanking.IsArenaTab(t.Id))) s.Tabs = RankingState.DefaultTabs();
            s.Lists = new List<RankingState.RankList>();
            foreach (RankingState.RankTab t in s.Tabs) s.Lists.Add(List(r.Board(t.Id)));
            if (s.TabIndex >= s.Tabs.Count) s.TabIndex = 0;
        }

        static RankingState.RankList List(RankingBoard b)
        {
            if (b == null) return new RankingState.RankList { Loading = true };
            var l = new RankingState.RankList
            {
                MyRank = b.Ranked ? (int)b.MyRank : -1,
                MyValue = (int)b.MyValue,
                MyReachedAt = (long)b.MyReachedAt,
            };
            foreach (RankingRow row in b.Rows)
                l.Rows.Add(new RankingState.RankRow
                {
                    Rank = (int)row.Rank, Id = (long)row.Id, Name = row.Name, Value = (int)row.Value, ReachedAt = (long)row.ReachedAt,
                });
            return l;
        }
    }

    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: BXH của server. null: Offline, bảng mẫu của nguồn giả.</summary>
        public IHudRanking RankingHandler;

        /// <param name="index">vị trí tab trong <see cref="RankingState.Tabs"/>.</param>
        internal void RankingOpened(int index) => RankingHandler?.Opened(RankingTabId(index));

        /// <summary>
        /// Cửa sổ BXH sắp mở: nút cúp là BXH chung (tab 0–6), <paramref name="arena"/> là BXH Đấu Trường (tab 7–10). Đổi loại thì về tab
        /// đầu và bỏ tab của loại kia.
        /// </summary>
        internal void RankingOpening(bool arena)
        {
            RankingState r = State.Ranking;
            if (r.Arena != arena) r.TabIndex = 0;
            r.Arena = arena;
            if (!arena && r.Tabs.Exists(t => RemoteRanking.IsArenaTab(t.Id))) r.Tabs = RankingState.DefaultTabs();
            RankingHandler?.Opening(arena);
        }

        /// <summary>
        /// Server mở BXH Đấu Trường (Lôi Đài Quan › Bảng xếp hạng: RankingTabs 7–10 rồi RankingList của bậc mình): mở cửa sổ ở tab
        /// <paramref name="tab"/>, chỉ bốn tab Đấu Trường, không gửi RankingOpen.
        /// </summary>
        public void OpenArenaRanking(int tab) => _windows.ArenaRanking(tab);

        internal void RankingTabPicked(int index) => RankingHandler?.TabPicked(RankingTabId(index));

        int RankingTabId(int index)
        {
            List<RankingState.RankTab> tabs = State.Ranking.Tabs;
            return index >= 0 && index < tabs.Count ? tabs[index].Id : index;
        }

        /// <summary><see cref="State"/> vừa nhận bảng của server: vẽ lại cửa sổ BXH đang mở.</summary>
        public void RankingUpdated() => _windows.RankingChanged();
    }
}
