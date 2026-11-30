using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class RankTab
        {
            public int Id;
            public string Name = "", Column = "";
        }

        public sealed class RankRow
        {
            public int Rank, Id, Value;
            public string Name = "";
            public long ReachedAt;
        }

        public sealed class RankList
        {
            public List<RankRow> Rows = new List<RankRow>();
            public int MyRank = -1, MyValue;
            public long MyReachedAt;
        }

        public List<RankTab> RankTabs = new List<RankTab>
        {
            new RankTab { Id = 0, Name = "Cao thủ", Column = "Cấp độ" },
            new RankTab { Id = 1, Name = "Sứ quân", Column = "Cấp" },
            new RankTab { Id = 2, Name = "12 châu", Column = "Cấp" },
            new RankTab { Id = 3, Name = "Cường hoá", Column = "Tổng cấp" },
            new RankTab { Id = 4, Name = "Hỏa", Column = "Cấp độ" },
            new RankTab { Id = 5, Name = "Lôi", Column = "Cấp độ" },
            new RankTab { Id = 6, Name = "Thủy", Column = "Cấp độ" },
        };

        public List<RankList> RankLists = new List<RankList>();
        public int RankTabIndex;
    }
}
