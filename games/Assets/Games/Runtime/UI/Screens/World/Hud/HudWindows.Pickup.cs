using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Map;

namespace Games.UI.Screens
{
    /// <summary>Hộp nhặt đồ rơi: bảng chi tiết của món với Nhặt / Bỏ qua. docs/app/map-entities.md#đồ-rơi-trên-bản-đồ</summary>
    sealed class PickupWindow : HudWindowBase
    {
        /// <summary>Tên gốc của hộp nhặt; <see cref="HudWindows.ClosePopup"/> đóng cả gốc này khi đóng bảng chi tiết.</summary>
        internal const string Name = "Pickup";

        public PickupWindow(HudWindows host) : base(host) { }

        public bool IsOpen => Current == Name;

        public void Open(ItemStack it, Action pick)
        {
            if (it == null) return;
            Begin(Name, true);
            Host.ItemInfo(it, -1, -1, new List<(string label, Action act)>
            {
                (DropSpec.Pick, () => { Close(); pick?.Invoke(); }),
                (DropSpec.Skip, Close),
            });
        }
    }
}
