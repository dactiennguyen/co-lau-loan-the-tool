using System.Collections.Generic;
using Games.Core.Text;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public RankingState Ranking { get; } = new RankingState();
    }

    public sealed class RankingState
    {
        public sealed class RankTab
        {
            public int Id;
            public string Name = "", Column = "";
        }

        public sealed class RankRow
        {
            public int Rank, Value;
            public long Id;
            public string Name = "";
            public long ReachedAt;
        }

        public sealed class RankList
        {
            public List<RankRow> Rows = new List<RankRow>();
            public int MyRank = -1, MyValue;
            public long MyReachedAt;
            /// <summary>Online: đã xin server, chưa nhận (cửa sổ hiện "Đang tải...").</summary>
            public bool Loading;
        }

        /// <summary>Cửa sổ đang là BXH Đấu Trường (tab 7–10, mở từ Lôi Đài Quan); nút cúp trả về tab chung.</summary>
        public bool Arena;

        public List<RankTab> Tabs = DefaultTabs();

        /// <summary>Tab chung của client (cùng mã, cùng tên với 7 tab đầu của RankingTabs) dùng khi chưa nhận RankingTabs. Tab server
        /// thêm sau (11 "Danh vọng") chỉ có khi server gửi: cửa sổ đang mở dựng lại hàng tab (<c>RankingWindow</c>).</summary>
        public static List<RankTab> DefaultTabs() => new List<RankTab>
        {
            new RankTab { Id = 0, Name = L.T("ranking.tab.master"), Column = L.T("ranking.column.level_full") },
            new RankTab { Id = 1, Name = L.T("ranking.tab.clan"), Column = L.T("ranking.column.level") },
            new RankTab { Id = 2, Name = L.T("ranking.tab.zones"), Column = L.T("ranking.column.level") },
            new RankTab { Id = 3, Name = L.T("ranking.tab.upgrade"), Column = L.T("ranking.column.total_level") },
            new RankTab { Id = 4, Name = L.T("common.element.fire"), Column = L.T("ranking.column.level_full") },
            new RankTab { Id = 5, Name = L.T("common.element.thunder"), Column = L.T("ranking.column.level_full") },
            new RankTab { Id = 6, Name = L.T("common.element.water"), Column = L.T("ranking.column.level_full") },
        };

        public List<RankList> Lists = new List<RankList>();
        public int TabIndex;
    }
}
