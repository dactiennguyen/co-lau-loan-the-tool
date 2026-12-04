using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Map;
using Games.Core.Text;

namespace Games.Core.Smith
{
    /// <summary>
    /// Menu của Pháp sư (NPC 161) ở phía client. Online: menu do server gửi (data/world.toml), client chỉ bắt các nút lá mở
    /// cửa sổ (server trả "chức năng này chưa mở" cho các nút đó). Offline: dựng lại đúng cây nút đó cho nguồn giả.
    /// </summary>
    public static class SmithMenu
    {
        /// <summary>Lời Pháp sư khi mở menu Offline: chép lời NPC của server (chữ của server, không dịch).</summary>
        public const string Greeting = ServerTextSpec.Smith.Greeting;

        const byte UpgradeMenu = 1, FuseMenu = 2, SplitRow = 3, UpgradeBase = 10, FuseBase = 20;

        /// <summary>Nút lá mở cửa sổ nào; null: không phải nút của cửa sổ Pháp sư.</summary>
        public static SmithMode? ModeOf(string label)
        {
            if (string.IsNullOrEmpty(label)) return null;
            label = label.Trim();
            if (label == SmithSpec.MenuUpgrade[0]) return SmithMode.Upgrade;
            if (label == SmithSpec.MenuUpgrade[1]) return SmithMode.Careful;
            if (label == SmithSpec.MenuUpgrade[2]) return SmithMode.Transmute;
            if (label == SmithSpec.MenuFuse[0]) return SmithMode.FuseLock;
            if (label == SmithSpec.MenuFuse[1]) return SmithMode.FuseXu;
            if (label == SmithSpec.MenuSplit) return SmithMode.Split;
            if (label == SmithSpec.MenuReelement) return SmithMode.Reelement;
            if (label == SmithSpec.MenuRingMerge) return SmithMode.RingMerge;
            int spirit = SmithSpec.MenuSpiritJobs.IndexOf(label);
            if (spirit >= 0) return SmithMode.SpiritOpen + spirit;
            return null;
        }

        /// <summary>Nhãn của dòng <paramref name="id"/> trong các nút đang hiện; "" khi không có.</summary>
        public static string LabelOf(IReadOnlyList<NpcRow> rows, byte id)
        {
            if (rows == null) return "";
            foreach (NpcRow r in rows)
                if (r.Id == id) return r.Label;
            return "";
        }

        /// <summary>Nút gốc Offline (như menu của server: Nâng cấp, Luyện đá, Tách đá, Chế tạo).</summary>
        public static IReadOnlyList<NpcRow> Root { get; } = new[]
        {
            new NpcRow(UpgradeMenu, ServerTextSpec.Smith.MenuUpgradeRoot), new NpcRow(FuseMenu, ServerTextSpec.Smith.MenuFuseRoot),
            new NpcRow(SplitRow, SmithSpec.MenuSplit),
            new NpcRow(CraftMenu.RootRow, CraftSpec.MenuRoot),
        };

        /// <summary>Menu con Offline của dòng <paramref name="id"/>; null khi dòng đó không có menu con.</summary>
        public static IReadOnlyList<NpcRow>? Sub(byte id) => id switch
        {
            UpgradeMenu => Rows(UpgradeBase, SmithSpec.MenuUpgrade),
            FuseMenu => Rows(FuseBase, SmithSpec.MenuFuse),
            CraftMenu.RootRow => CraftMenu.Root,
            CraftMenu.SpiritRow => CraftMenu.SpiritRows,
            _ => null,
        };

        static NpcRow[] Rows(byte first, IReadOnlyList<string> labels)
        {
            var rows = new NpcRow[labels.Count];
            for (int i = 0; i < labels.Count; i++) rows[i] = new NpcRow((byte)(first + i), labels[i]);
            return rows;
        }
    }
}
