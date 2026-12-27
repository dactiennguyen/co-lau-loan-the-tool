using System.Collections.Generic;
using Games.Core.Craft;
using Games.Core.Map;
using Games.Core.Smith;
using Games.Core.Text;

namespace Games.Core.SmithNpc
{
    /// <summary>
    /// Cây menu Offline của Pháp sư (NPC 161), chép đúng cây nút của server (data/world.toml). Menu này ghép dòng của hai nghiệp vụ
    /// (Thợ rèn: Nâng cấp, Luyện đá, Ghép bùa, Tách đá, và trong Chế tạo: Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục, Linh thú, Tẩy cánh, cải trang; Chế tạo: cánh, trang
    /// bị, Băng Kiếm) nên nằm ở trên cả hai: <c>Smith</c> và <c>Craft</c> không dùng nhau. Nút lá mở cửa sổ nào thì mỗi nghiệp vụ tự
    /// đọc (<see cref="SmithMenu.ModeOf"/>, <see cref="CraftMenu.ActionOf"/>); menu bậc của Chế tạo trang bị ở <see cref="CraftMenu"/>.
    /// </summary>
    public static class SmithNpcMenu
    {
        /// <summary>Lời Pháp sư khi mở menu Offline: chép lời NPC của server (chữ của server, không dịch).</summary>
        public const string Greeting = ServerTextSpec.Smith.Greeting;

        /// <summary>
        /// Mã dòng của menu client dựng: không trùng mã dòng của server (0…) và mã dòng menu loại, bậc của
        /// <see cref="CraftMenu"/> (50…, 60…).
        /// </summary>
        const byte UpgradeMenu = 1, FuseRow = 2, SplitRow = 3, CharmRow = 5, UpgradeBase = 10;
        public const byte CraftRow = 4, SpiritRow = 45;
        const byte WingsRow = 40, GearRow = 41, IceSwordRow = 42, ReelementRow = 43, RingMergeRow = 44, SpiritBase = 46, GearWashRow = 49;
        const byte GemRow = 6, GemBase = 20;

        /// <summary>Nút gốc Offline (như menu của server: Nâng cấp, Luyện đá, Ghép bùa, Tách đá, Chế tạo).</summary>
        public static IReadOnlyList<NpcRow> Root { get; } = new[]
        {
            new NpcRow(UpgradeMenu, ServerTextSpec.Smith.MenuUpgradeRoot), new NpcRow(FuseRow, SmithSpec.MenuFuse),
            new NpcRow(CharmRow, SmithSpec.MenuCharm), new NpcRow(SplitRow, SmithSpec.MenuSplit),
            new NpcRow(GemRow, SmithSpec.MenuGemRoot), new NpcRow(CraftRow, CraftSpec.MenuRoot),
        };

        /// <summary>Menu con Offline của Bảo thạch: Đục lỗ, Khảm bảo thạch, Gỡ bảo thạch, Chế Tạo Bảo Thạch, Dung hợp bảo thạch (Nâng sao ở Nâng cấp).</summary>
        public static IReadOnlyList<NpcRow> GemRows { get; } = GemMenu();

        static NpcRow[] GemMenu()
        {
            var rows = new NpcRow[SmithSpec.MenuGemJobs.Count];
            for (int i = 0; i < rows.Length; i++) rows[i] = new NpcRow((byte)(GemBase + i), SmithSpec.MenuGemJobs[i].label);
            return rows;
        }

        /// <summary>Menu con Offline của nút Chế tạo (server: data/world.toml).</summary>
        public static IReadOnlyList<NpcRow> CraftRows { get; } = new[]
        {
            new NpcRow(WingsRow, CraftSpec.MenuWings), new NpcRow(GearRow, CraftSpec.MenuGear), new NpcRow(IceSwordRow, CraftSpec.MenuIceSword),
            new NpcRow(ReelementRow, SmithSpec.MenuReelement), new NpcRow(RingMergeRow, SmithSpec.MenuRingMerge),
            new NpcRow(SpiritRow, SmithSpec.MenuSpirit), new NpcRow(GearWashRow, SmithSpec.MenuGearWash),
        };

        /// <summary>Menu con Offline của Linh thú: Khai Linh, Tẩy Linh, Phóng sinh (lời "Cậu muốn ta giúp việc gì.", đo CR1).</summary>
        public static IReadOnlyList<NpcRow> SpiritRows { get; } = Rows(SpiritBase, SmithSpec.MenuSpiritJobs);

        /// <summary>Menu con Offline của dòng <paramref name="id"/>; null khi dòng đó không có menu con.</summary>
        public static IReadOnlyList<NpcRow>? Sub(byte id) => id switch
        {
            UpgradeMenu => Rows(UpgradeBase, SmithSpec.MenuUpgradeRows),
            CraftRow => CraftRows,
            SpiritRow => SpiritRows,
            GemRow => GemRows,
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
