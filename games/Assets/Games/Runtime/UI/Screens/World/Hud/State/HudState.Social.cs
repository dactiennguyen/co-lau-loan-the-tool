using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public SocialState Social { get; } = new SocialState();
    }

    /// <summary>Chặn chat và bảng "Thông tin" của người chơi khác (menu người chơi).</summary>
    public sealed class SocialState
    {
        /// <summary>Một người trong danh sách chặn chat (như <c>com.mh.d.sqb</c>).</summary>
        public sealed class BlockedPlayer
        {
            public long Id;
            public string Name = "";
        }

        /// <summary>Danh sách chặn chat. Online: bản của <c>RemoteSocial</c>; Offline: sửa trên máy.</summary>
        public List<BlockedPlayer> BlockedChat = new List<BlockedPlayer>();

        public bool IsBlocked(long id)
        {
            if (id == 0) return false;
            foreach (BlockedPlayer b in BlockedChat)
                if (b.Id == id) return true;
            return false;
        }

        /// <summary>
        /// Bảng "Thông tin" của người chơi khác (gói PlayerInfo đã đổi sang dữ liệu HUD). Tiềm năng theo thứ tự của HUD
        /// (<see cref="Games.Core.Auth.AttributeSpec.Names"/>: Cường Lực, Nội Lực, Thân Pháp, Thể Lực).
        /// </summary>
        public sealed class PlayerSheet
        {
            public long Id;
            public CharacterRecord Look = new CharacterRecord();
            public long Hp, MaxHp;
            public float ExpPercent;
            /// <summary>Người đó đang Ẩn Chỉ Số: không có số máu, tiềm năng, chỉ số; bảng hiện câu thay cho chúng.</summary>
            public bool StatsHidden;
            /// <summary>Tiềm năng gốc: thẻ ở trên bảng Chỉ số.</summary>
            public int[] Base = new int[4];
            /// <summary>Tiềm năng tổng (gốc + đồ): bốn dòng đầu của phần CHỈ SỐ.</summary>
            public int[] Total = new int[4];
            /// <summary>Mười dòng CHỈ SỐ theo thứ tự của <see cref="Stats"/> ở Bản thân (cột trái rồi cột phải).</summary>
            public List<KeyValuePair<string, string>> Stats = new List<KeyValuePair<string, string>>();
            public ItemStack[] Equipped = new ItemStack[10];
            /// <summary>Thưởng đúng hệ, bộ cùng hệ của server (Online) theo ô của <see cref="Equipped"/>; trống ở Offline.</summary>
            public Dictionary<int, GearBonusRow> Bonus = new Dictionary<int, GearBonusRow>();

            public GearBonusRow BonusOf(int kind) => Bonus.TryGetValue(kind, out GearBonusRow b) ? b : null;
        }
    }
}
