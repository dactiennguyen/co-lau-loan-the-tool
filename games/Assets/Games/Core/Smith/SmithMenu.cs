using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Map;

namespace Games.Core.Smith
{
    /// <summary>
    /// Nút lá của Pháp sư (NPC 161) mở cửa sổ Thợ rèn ở phía client. Online: menu do server gửi (data/world.toml), client chỉ bắt các
    /// nút lá mở cửa sổ (server trả "chức năng này chưa mở" cho các nút đó). Offline: cây nút dựng ở <c>SmithNpc/SmithNpcMenu</c>
    /// (ghép cả dòng của Chế tạo).
    /// </summary>
    public static class SmithMenu
    {
        /// <summary>Nút lá mở cửa sổ nào; null: không phải nút của cửa sổ Pháp sư.</summary>
        public static SmithMode? ModeOf(string label)
        {
            if (string.IsNullOrEmpty(label)) return null;
            label = label.Trim();
            if (label == SmithSpec.MenuUpgrade[0]) return SmithMode.Upgrade;
            if (label == SmithSpec.MenuUpgrade[1]) return SmithMode.Careful;
            if (label == SmithSpec.MenuUpgrade[2]) return SmithMode.Transmute;
            if (label == SmithSpec.MenuStarUp) return SmithMode.StarUp;
            if (label == SmithSpec.MenuFuse) return SmithMode.Fuse;
            if (label == SmithSpec.MenuSplit) return SmithMode.Split;
            if (label == SmithSpec.MenuCharm) return SmithMode.CharmMerge;
            if (label == SmithSpec.MenuReelement) return SmithMode.Reelement;
            if (label == SmithSpec.MenuRingMerge) return SmithMode.RingMerge;
            if (label == SmithSpec.MenuGearWash) return SmithMode.GearWash;
            foreach ((string gem, SmithMode mode) in SmithSpec.MenuGemJobs)
                if (label == gem) return mode;
            int spirit = SmithSpec.MenuSpiritJobs.IndexOf(label);
            if (spirit >= 0) return SmithMode.SpiritOpen + spirit;
            return null;
        }

        /// <summary>
        /// Menu đang hiện có cả Nâng cấp [Thường] và [Cẩn thận] (admin tắt được từng dòng, docs/rules/npc-menu.md#tắt-một-nút): cửa sổ Nâng cấp có
        /// công tắc đổi kiểu.
        /// </summary>
        public static bool HasBothUpgrades(IReadOnlyList<NpcRow> rows)
        {
            bool normal = false, careful = false;
            if (rows != null)
                foreach (NpcRow r in rows)
                {
                    SmithMode? mode = ModeOf(r.Label);
                    normal |= mode == SmithMode.Upgrade;
                    careful |= mode == SmithMode.Careful;
                }
            return normal && careful;
        }

        /// <summary>Nhãn của dòng <paramref name="id"/> trong các nút đang hiện; "" khi không có.</summary>
        public static string LabelOf(IReadOnlyList<NpcRow> rows, byte id)
        {
            if (rows == null) return "";
            foreach (NpcRow r in rows)
                if (r.Id == id) return r.Label;
            return "";
        }
    }
}
