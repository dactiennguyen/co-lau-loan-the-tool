using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class RankTab
        {
            public int id;
            public string name = "", column = "";
        }

        public sealed class RankRow
        {
            public int rank, id, value;
            public string name = "";
            public long reachedAt;
        }

        public sealed class RankList
        {
            public List<RankRow> rows = new List<RankRow>();
            public int myRank = -1, myValue;
            public long myReachedAt;
        }

        public List<RankTab> rankTabs = new List<RankTab>
        {
            new RankTab { id = 0, name = "Cao thủ", column = "Cấp độ" },
            new RankTab { id = 1, name = "Sứ quân", column = "Cấp" },
            new RankTab { id = 2, name = "12 châu", column = "Cấp" },
            new RankTab { id = 3, name = "Cường hoá", column = "Tổng cấp" },
            new RankTab { id = 4, name = "Hỏa", column = "Cấp độ" },
            new RankTab { id = 5, name = "Lôi", column = "Cấp độ" },
            new RankTab { id = 6, name = "Thủy", column = "Cấp độ" },
        };

        public List<RankList> rankLists = new List<RankList>();
        public int rankTab;
    }
}
