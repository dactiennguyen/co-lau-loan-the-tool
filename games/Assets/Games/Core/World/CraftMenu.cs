using System;
using System.Collections.Generic;
using System.Text;
using Games.Core.Net;
using Games.Core.Specs;

namespace Games.Core.World
{
    /// <summary>Việc của một nút menu Chế tạo.</summary>
    public enum CraftAction
    {
        None,
        /// <summary>Cửa sổ Chế tạo cánh.</summary>
        Wings,
        /// <summary>Cửa sổ Chế tạo Băng Kiếm.</summary>
        IceSword,
        /// <summary>Một loại trang bị (Nón, Áo, Vũ khí, Nhẫn): menu ba bậc.</summary>
        GearType,
        /// <summary>Một bậc của loại vừa chọn: cửa sổ Chế tạo trang bị.</summary>
        GearTier,
        /// <summary>Menu đổi Băng Tâm.</summary>
        ExchangeMenu,
        /// <summary>Đổi ngay (1, 5, hết).</summary>
        Exchange,
    }

    /// <summary>
    /// Menu Chế tạo của Pháp sư (NPC 161) ở phía client. Online: server gửi Chế tạo → Chế tạo cánh / Chế tạo trang bị (Nón, Áo, Vũ
    /// khí, Nhẫn) / Chế Băng Kiếm / Đổi Băng Tâm lấy bình rỗng và trả "chưa mở" cho nút lá, nên client bắt nút lá: mở cửa sổ, hay tự
    /// hiện menu bậc / menu đổi như <c>s2c/57</c> của game gốc (lời đo O1). Offline: dựng lại cả cây đó.
    /// </summary>
    public static class CraftMenu
    {
        /// <summary>Mã dòng của menu client dựng: không trùng mã dòng của server (0…).</summary>
        public const byte RootRow = 4, WingsRow = 40, GearRow = 41, IceSwordRow = 42, ExchangeRow = 43, TypeBase = 50, TierBase = 60, ExchangeBase = 70;

        /// <summary>Việc của nút có nhãn <paramref name="label"/>; <paramref name="index"/> = loại / bậc / lần đổi.</summary>
        public static CraftAction ActionOf(string label, out int index)
        {
            index = -1;
            if (string.IsNullOrEmpty(label)) return CraftAction.None;
            label = label.Trim();
            if (label == CraftSpec.MenuWings) return CraftAction.Wings;
            if (label == CraftSpec.MenuIceSword) return CraftAction.IceSword;
            if (label == CraftSpec.MenuExchange) return CraftAction.ExchangeMenu;
            index = Array.IndexOf(CraftSpec.GearTypes, label);
            if (index >= 0) return CraftAction.GearType;
            index = Array.IndexOf(CraftSpec.ExchangeRows, label);
            if (index >= 0)
            {
                index = CraftSpec.ExchangeTimes[index];
                return CraftAction.Exchange;
            }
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
                if (head == "Bậc " + Roman[i]) return i;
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

        /// <summary>
        /// Lời menu một loại (đo O1): "Chế tạo Nhẫn cần:\nBậc I: Quặng Bậc 1 x24, Linh Thạch Bậc 1 x24, 2.400 Xu\nBậc II: …".
        /// </summary>
        public static string TierText(IReadOnlyList<CraftRecipe> tiers, string type)
        {
            var sb = new StringBuilder(CraftSpec.TierAskPrefix).Append(type).Append(CraftSpec.TierAskSuffix);
            foreach (CraftRecipe r in tiers)
            {
                sb.Append('\n').Append(TierName(r, type)).Append(": ");
                foreach (CraftInput i in r.Inputs) sb.Append(i.Name).Append(" x").Append(i.Quantity).Append(", ");
                sb.Append(ShopRules.Dots(r.Xu)).Append(" Xu");
            }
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

        /// <summary>Công thức đổi Băng Tâm (nhóm 3); null khi bảng không có.</summary>
        public static CraftRecipe ExchangeRecipe(IReadOnlyList<CraftRecipe> recipes)
        {
            if (recipes == null) return null;
            foreach (CraftRecipe r in recipes)
                if (r.Group == CraftRecipe.Exchange && r.Inputs.Count > 0) return r;
            return null;
        }

        /// <summary>
        /// Lời menu đổi (đo O1): "Đổi 8 Băng Tâm lấy 1 Bình Huyết Linh (Rỗng). Bạn đang có 8 Băng Tâm."; tên món ra lấy ở bảng vật
        /// phẩm của client (<paramref name="outName"/>).
        /// </summary>
        public static string ExchangeText(CraftRecipe r, string outName, long have)
        {
            CraftInput i = r.Inputs[0];
            return $"Đổi {i.Quantity} {i.Name} lấy {r.Quantity} {outName}. Bạn đang có {have} {i.Name}.";
        }

        public static IReadOnlyList<NpcRow> ExchangeMenuRows { get; } = Rows(ExchangeBase, CraftSpec.ExchangeRows);

        /// <summary>Menu con Offline của nút Chế tạo (server: data/world.toml).</summary>
        public static IReadOnlyList<NpcRow> Root { get; } = new[]
        {
            new NpcRow(WingsRow, CraftSpec.MenuWings), new NpcRow(GearRow, CraftSpec.MenuGear), new NpcRow(IceSwordRow, CraftSpec.MenuIceSword),
            new NpcRow(ExchangeRow, CraftSpec.MenuExchange),
        };

        /// <summary>Menu con Offline của Chế tạo trang bị: Nón, Áo, Vũ khí, Nhẫn.</summary>
        public static IReadOnlyList<NpcRow> GearTypeRows { get; } = Rows(TypeBase, CraftSpec.GearTypes);

        static NpcRow[] Rows(byte first, string[] labels)
        {
            var rows = new NpcRow[labels.Length];
            for (int i = 0; i < labels.Length; i++) rows[i] = new NpcRow((byte)(first + i), labels[i]);
            return rows;
        }
    }
}
