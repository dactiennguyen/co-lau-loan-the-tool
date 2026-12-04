using System;
using System.Collections.Generic;
using System.Text;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Shop;
using Games.Core.Smith;
using Games.Core.Text;

namespace Games.Core.Craft
{
    /// <summary>Việc của một nút menu Chế tạo.</summary>
    public enum CraftAction
    {
        None,
        /// <summary>Cửa sổ Chế tạo cánh.</summary>
        Wings,
        /// <summary>Cửa sổ Chế tạo Băng Kiếm.</summary>
        IceSword,
        /// <summary>Một loại trang bị (Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền): menu ba bậc.</summary>
        GearType,
        /// <summary>Một bậc của loại vừa chọn: cửa sổ Chế tạo trang bị.</summary>
        GearTier,
    }

    /// <summary>
    /// Menu Chế tạo của Pháp sư (NPC 161) ở phía client. Online: server gửi Chế tạo → Chế tạo cánh / Chế tạo trang bị (Nón, Áo, Vũ
    /// khí, Nhẫn, Giày, Dây chuyền) / Chế Băng Kiếm và trả "chưa mở" cho nút lá, nên client bắt nút lá: mở cửa sổ, hay tự hiện menu bậc
    /// như <c>s2c/57</c> của game gốc (lời đo CR1). Offline: dựng lại cả cây đó.
    /// </summary>
    public static class CraftMenu
    {
        /// <summary>Mã dòng của menu client dựng: không trùng mã dòng của server (0…).</summary>
        public const byte RootRow = 4, WingsRow = 40, GearRow = 41, IceSwordRow = 42, ReelementRow = 43, RingMergeRow = 44, SpiritRow = 45,
            SpiritBase = 46, TypeBase = 50, TierBase = 60;

        /// <summary>Việc của nút có nhãn <paramref name="label"/>; <paramref name="index"/> = loại / bậc.</summary>
        public static CraftAction ActionOf(string label, out int index)
        {
            index = -1;
            if (string.IsNullOrEmpty(label)) return CraftAction.None;
            label = label.Trim();
            if (label == CraftSpec.MenuWings) return CraftAction.Wings;
            if (label == CraftSpec.MenuIceSword) return CraftAction.IceSword;
            index = CraftSpec.GearTypes.IndexOf(label);
            if (index >= 0) return CraftAction.GearType;
            index = TierOf(label);
            return index >= 0 ? CraftAction.GearTier : CraftAction.None;
        }

        static readonly string[] Roman = { "I", "II", "III", "IV", "V" };

        /// <summary>"Bậc II (Lv 51)" → 1; −1 khi không phải nút bậc.</summary>
        static int TierOf(string label)
        {
            int cut = label.IndexOf(CraftSpec.TierLevelPrefix, StringComparison.Ordinal);
            if (cut <= 0 || !label.EndsWith(CraftSpec.TierLevelSuffix, StringComparison.Ordinal)) return -1;
            string head = label.Substring(0, cut);
            for (int i = 0; i < Roman.Length; i++)
                if (head == ServerTextSpec.Craft.TierPrefix + Roman[i]) return i;
            return -1;
        }

        /// <summary>Công thức trang bị của một loại ("Nhẫn Bậc I", "Nhẫn Bậc II", …), theo cấp cần.</summary>
        public static List<CraftRecipe> Tiers(IReadOnlyList<CraftRecipe> recipes, string type)
        {
            var list = new List<CraftRecipe>();
            if (recipes == null || string.IsNullOrEmpty(type)) return list;
            foreach (CraftRecipe r in recipes)
                if (r.Group == CraftRecipe.Gear && r.Name.StartsWith(type + " ", StringComparison.Ordinal)) list.Add(r);
            list.Sort((a, b) => a.Level != b.Level ? a.Level.CompareTo(b.Level) : a.Id.CompareTo(b.Id));
            return list;
        }

        /// <summary>Tên bậc trong tên công thức: "Nhẫn Bậc I" → "Bậc I".</summary>
        public static string TierName(CraftRecipe r, string type) =>
            r.Name.StartsWith(type + " ", StringComparison.Ordinal) ? r.Name.Substring(type.Length + 1) : r.Name;

        /// <summary>Tên tiền của phí: "Xu khóa hoặc Xu" (Bậc I) hay "Xu".</summary>
        public static string FeeName(CraftRecipe r) => r.XuKhoa ? CraftSpec.XuOrLocked : CraftSpec.Xu;

        /// <summary>
        /// Lời menu một loại (đo CR1): "Chế tạo Nhẫn cần:\nBậc I: Quặng Bậc 1 x24, Linh Thạch Bậc 1 x24, 2.140 Xu khóa hoặc Xu\nBậc II: …
        /// 23.700 Xu\n…\nDùng Xu khóa thì trang bị chế ra khoá giao dịch" (dòng cuối khi có bậc trả được bằng Xu khóa).
        /// </summary>
        public static string TierText(IReadOnlyList<CraftRecipe> tiers, string type)
        {
            var sb = new StringBuilder(CraftSpec.TierAskPrefix).Append(type).Append(CraftSpec.TierAskSuffix);
            bool locked = false;
            foreach (CraftRecipe r in tiers)
            {
                sb.Append('\n').Append(TierName(r, type)).Append(": ");
                foreach (CraftInput i in r.Inputs) sb.Append(i.Name).Append(" x").Append(i.Quantity).Append(", ");
                sb.Append(ShopRules.Dots(r.Xu)).Append(' ').Append(FeeName(r));
                locked |= r.XuKhoa;
            }
            if (locked) sb.Append('\n').Append(CraftSpec.LockedXuNote);
            return sb.ToString();
        }

        /// <summary>Nút bậc: "Bậc I (Lv 21)", mã dòng <see cref="TierBase"/> + bậc.</summary>
        public static IReadOnlyList<NpcRow> TierRows(IReadOnlyList<CraftRecipe> tiers, string type)
        {
            var rows = new NpcRow[tiers.Count];
            for (int i = 0; i < tiers.Count; i++)
                rows[i] = new NpcRow((byte)(TierBase + i), TierName(tiers[i], type) + CraftSpec.TierLevelPrefix + tiers[i].Level + CraftSpec.TierLevelSuffix);
            return rows;
        }

        /// <summary>Menu con Offline của nút Chế tạo (server: data/world.toml).</summary>
        public static IReadOnlyList<NpcRow> Root { get; } = new[]
        {
            new NpcRow(WingsRow, CraftSpec.MenuWings), new NpcRow(GearRow, CraftSpec.MenuGear), new NpcRow(IceSwordRow, CraftSpec.MenuIceSword),
            new NpcRow(ReelementRow, SmithSpec.MenuReelement), new NpcRow(RingMergeRow, SmithSpec.MenuRingMerge),
            new NpcRow(SpiritRow, SmithSpec.MenuSpirit),
        };

        /// <summary>Menu con Offline của Linh thú: Khai Linh, Tẩy Linh, Phóng sinh (lời "Cậu muốn ta giúp việc gì.", đo CR1).</summary>
        public static IReadOnlyList<NpcRow> SpiritRows { get; } = Rows(SpiritBase, SmithSpec.MenuSpiritJobs);

        /// <summary>Menu con Offline của Chế tạo trang bị: Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền.</summary>
        public static IReadOnlyList<NpcRow> GearTypeRows { get; } = Rows(TypeBase, CraftSpec.GearTypes);

        static NpcRow[] Rows(byte first, IReadOnlyList<string> labels)
        {
            var rows = new NpcRow[labels.Count];
            for (int i = 0; i < labels.Count; i++) rows[i] = new NpcRow((byte)(first + i), labels[i]);
            return rows;
        }
    }
}
