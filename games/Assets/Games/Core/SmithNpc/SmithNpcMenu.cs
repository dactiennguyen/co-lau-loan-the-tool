using System.Collections.Generic;
using System.Linq;
using Games.Core.Craft;
using Games.Core.Map;
using Games.Core.Smith;
using Games.Core.Text;

namespace Games.Core.SmithNpc
{
    /// <summary>
    /// Cây menu Offline của Pháp sư (NPC 161), chép đúng cây nút của server (data/world.toml, docs/rules/npc-menu.md#thợ-rèn). Menu này ghép dòng
    /// của hai nghiệp vụ (Thợ rèn và Chế tạo) nên nằm ở trên cả hai: <c>Smith</c> và <c>Craft</c> không dùng nhau. Nút lá mở cửa sổ nào thì mỗi
    /// nghiệp vụ tự đọc (<see cref="SmithMenu.ModeOf"/>, <see cref="CraftMenu.ActionOf"/>); menu bậc của Chế tạo trang bị ở <see cref="CraftMenu"/>.
    /// </summary>
    public static class SmithNpcMenu
    {
        /// <summary>Lời Pháp sư khi mở menu Offline: chép lời NPC của server (chữ của server, không dịch).</summary>
        public const string Greeting = ServerTextSpec.Smith.Greeting;

        /// <summary>
        /// Mã dòng của menu client dựng: không trùng mã dòng menu loại, bậc của <see cref="CraftMenu"/> (50…, 60…).
        /// </summary>
        const byte RootBase = 0, CraftBase = 10, GearBase = 20, GemBase = 30, PetBase = 40;
        public const byte CraftRow = 3, GearRow = 4, GemRow = 5, PetRow = 6;

        /// <summary>Nút gốc: Nâng cấp [Thường], [Cẩn thận] (vẽ thành một ô), Luyện đá, Chế tạo, Trang bị, Bảo thạch, Linh thú &amp; cánh.</summary>
        public static IReadOnlyList<NpcRow> Root { get; } = Rows(RootBase, new[]
        {
            SmithSpec.MenuUpgrade[0], SmithSpec.MenuUpgrade[1], SmithSpec.MenuFuse, CraftSpec.MenuRoot, SmithSpec.MenuGearRoot, SmithSpec.MenuGemRoot,
            SmithSpec.MenuPetRoot,
        });

        public static IReadOnlyList<NpcRow> CraftRows { get; } = Rows(CraftBase, new[]
        {
            CraftSpec.MenuGear, CraftSpec.MenuWings, CraftSpec.MenuIceSword, SmithSpec.MenuRingMerge, SmithSpec.MenuCharm,
        });

        /// <summary>Nhóm Trang bị: Nâng sao, Chuyển hoá, Đổi hệ, Tách đá.</summary>
        public static IReadOnlyList<NpcRow> GearRows { get; } = Rows(GearBase, new[]
        {
            SmithSpec.MenuStarUp, SmithSpec.MenuUpgrade[2], SmithSpec.MenuReelement, SmithSpec.MenuSplit,
        });

        /// <summary>Bảo thạch: Đục lỗ, Khảm, Gỡ, Chế Tạo, Dung hợp.</summary>
        public static IReadOnlyList<NpcRow> GemRows { get; } = Rows(GemBase, SmithSpec.MenuGemJobs.Select(j => j.label).ToArray());

        /// <summary>Nhóm Linh thú &amp; cánh: Khai Linh, Tẩy Linh, Phóng sinh, Tẩy cánh / cải trang.</summary>
        public static IReadOnlyList<NpcRow> PetRows { get; } = Rows(PetBase, SmithSpec.MenuSpiritJobs.Append(SmithSpec.MenuGearWash).ToArray());

        /// <summary>Menu con Offline của dòng <paramref name="id"/>; null khi dòng đó không có menu con.</summary>
        public static IReadOnlyList<NpcRow>? Sub(byte id) => id switch
        {
            CraftRow => CraftRows,
            GearRow => GearRows,
            GemRow => GemRows,
            PetRow => PetRows,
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
