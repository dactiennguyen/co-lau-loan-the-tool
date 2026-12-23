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

        /// <summary>Từ mã này là danh hiệu của bản làm lại (docs/remake/title-art.md), không phải thẻ của Đấu Trường.</summary>
        public const int FirstRemakeTitle = 804;

        /// <summary>Mã danh hiệu đang đeo; −1 khi không đeo.</summary>
        public int Worn = -1;
        public List<TitleEntry> Entries = new List<TitleEntry>();
    }
}
