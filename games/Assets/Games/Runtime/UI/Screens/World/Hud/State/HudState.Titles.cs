using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public TitleState Titles { get; } = new TitleState();
    }

    public sealed class TitleState
    {
        public sealed class TitleEntry
        {
            public int ItemId, Group;
            public bool Owned;
            public long ExpiresMs;
            public string Source = "";
            public string Name = "";
            public int Icon = -1;
            public string Desc = "";
            public int Graphic = -1;
        }

        /// <summary>Nhóm (tab) của danh hiệu Đấu Trường: Chung, như sổ mẫu của game gốc (723, 724 ở nhóm 0).</summary>
        public const int ArenaGroup = 0;

        public int Worn = -1;
        /// <summary>Online: sổ chỉ xem, không có nút Đeo / Tháo (server đeo danh hiệu khi dùng thẻ).</summary>
        public bool ReadOnly;
        public List<TitleEntry> Entries = new List<TitleEntry>();
    }
}
