using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;

namespace Games.Core.Smith
{
    /// <summary>Món sau việc của Pháp sư (bản ghi <see cref="ItemRow"/> của SmithResult) thành món của túi trên máy.</summary>
    public static class SmithResultItem
    {
        /// <summary>
        /// Bản trong túi (<paramref name="bag"/>, món ở ô <see cref="ItemRow.Slot"/>) nếu đã khớp bản ghi (Offline: túi đổi trước khi có
        /// kết quả), không thì dựng từ bản ghi của server (Online, túi về sau), giữ phần bản ghi không mang (độ bền, bộ) của món cùng
        /// mã trong túi. Bản ghi không có chỉ số thì giữ chỉ số của món trong túi.
        /// </summary>
        public static ItemStack From(ItemRow row, ItemStack? bag, ItemCatalog catalog)
        {
            int id = ServerItemIds.ClientItemId(row.ItemId);
            // Tẩy cánh / cải trang, Đổi hệ giữ nguyên mã, cấp +, số lượng: phải so cả khoá, hệ, chỉ số mới biết túi đã đổi chưa.
            if (bag != null && bag.ItemId == id && bag.Plus == row.Plus && bag.Quantity == row.Quantity && bag.Locked == row.Locked
                && bag.Element == row.Element && (row.Stats == null || row.Stats.Count == 0 || SameStats(bag.Stats, row.Stats)))
                return bag.Clone();
            ItemStack it = bag != null && bag.ItemId == id ? bag.Clone() : new ItemStack { ItemId = id };
            it.Quantity = Math.Max(1, row.Quantity);
            it.Locked = row.Locked;
            it.Plus = row.Plus;
            it.Element = row.Element;
            it.Quality = catalog.Get(id)?.IsEquipment == true ? row.Quality : Quality.None;
            // Bản ghi của server mang chỉ số ở cấp mới (Online).
            if (row.Stats != null && row.Stats.Count > 0) it.Stats = new List<KeyValuePair<int, int>>(row.Stats);
            return it;
        }

        /// <summary>Cùng các dòng chỉ số, cùng thứ tự.</summary>
        public static bool SameStats(List<KeyValuePair<int, int>> a, List<KeyValuePair<int, int>> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i].Key != b[i].Key || a[i].Value != b[i].Value) return false;
            return true;
        }
    }
}
