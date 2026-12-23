using System.Collections.Generic;
using Games.Core.Social;

namespace Games.Core.Ranking
{
    /// <summary>
    /// Chạm một dòng Bảng xếp hạng (<c>com.g.e.sqfv</c>, gọi lại <c>sqfw</c>): popup "Xem thông tin", "Kết bạn" dưới dòng. Đo trên máy
    /// 05/12 (docs/app/hud-windows.md#chạm-dòng-bxh): tab Sứ quân, 12 châu và dòng của chính mình không mở gì.
    /// </summary>
    public static class RankingMenu
    {
        /// <summary>Tab Sứ quân và 12 châu (mã tab của RankingTabs, như <c>s2c/1254</c>): dòng là sứ quân, châu chứ không phải người.</summary>
        public const int LordsTab = 1, ProvincesTab = 2;

        /// <summary>Tab mà cột số là cấp nhân vật (Cao thủ, Hỏa, Lôi, Thủy). Tab Cường hoá (3) và Danh vọng (11) là tab người chơi
        /// nhưng cột số không phải cấp.</summary>
        static readonly int[] LevelTabs = { 0, 4, 5, 6 };

        static readonly PlayerAction[] Actions = { PlayerAction.ViewInfo, PlayerAction.AddFriend };

        /// <summary>Hai nút của popup, theo thứ tự trên máy.</summary>
        public static IReadOnlyList<PlayerAction> Items => Actions;

        /// <summary>
        /// Chạm dòng (<paramref name="rowId"/>, <paramref name="rowName"/>) của tab <paramref name="tab"/> có mở popup không. Client
        /// không có mã nhân vật của mình nên nhận ra dòng của mình bằng tên (<paramref name="myName"/>, tên nhân vật không trùng).
        /// </summary>
        public static bool Opens(int tab, long rowId, string rowName, string myName) =>
            tab != LordsTab && tab != ProvincesTab && !ClanWar.ClanWarRules.IsRankingTab(tab) && rowId > 0
            && !string.Equals(rowName, myName, System.StringComparison.Ordinal);

        /// <summary>Tên ở hàng của mình (cuối cửa sổ): hai tab Tranh Bá (12, 13) xếp sứ quân, hàng của mình là sứ quân mình
        /// (<paramref name="myClan"/>; chưa có thì tên nhân vật); tab khác là tên nhân vật.</summary>
        public static string MineName(int tab, string myName, string? myClan) =>
            ClanWar.ClanWarRules.IsRankingTab(tab) && !string.IsNullOrEmpty(myClan) ? myClan! : myName;

        /// <summary>Cấp của người ở dòng (cột số của tab cấp); tab khác: 0.</summary>
        public static int LevelOf(int tab, int value) => System.Array.IndexOf(LevelTabs, tab) >= 0 ? value : 0;
    }
}
