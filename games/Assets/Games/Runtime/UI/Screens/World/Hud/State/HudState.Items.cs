using System.Collections.Generic;
using Games.Core.Items;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public ItemState Items { get; } = new ItemState();
    }

    public sealed class ItemState
    {
        public List<ItemStack> Bag = new List<ItemStack>();
        public ItemStack[] Equipped = new ItemStack[10];
        public GearSetConfig GearSets = new GearSetConfig();
        public Dictionary<int, OpenFee> OpenFees = new Dictionary<int, OpenFee>();
        /// <summary>Các hộp người chơi chọn loại đồ (mã của client) → ô trang bị (<see cref="ItemSpec.EquipSlots"/>) của các loại có trong hộp: nút
        /// Mở hiện <see cref="ChooseGearWindow"/>.</summary>
        public Dictionary<int, int[]> Choosers = new Dictionary<int, int[]>();
        /// <summary>Các hộp người chơi chọn đúng một món (mã của client) → các món chọn được: nút Mở hiện <see cref="PickItemWindow"/>.</summary>
        public Dictionary<int, PickGift[]> Pickers = new Dictionary<int, PickGift[]>();
        public int BagOpen = 40;
        public bool BrokenEquip;
        /// <summary>Hiện ô Ẩn Cải Trang: người chơi có cải trang và server có tính năng này (gói Costume).</summary>
        public bool CostumeToggle;

        public struct OpenFee
        {
            public int Fee, Currency;
        }

        /// <summary>Một món của hộp chọn món: mã của client, số lượng ít nhất, nhiều nhất, số ngày dùng (0 vĩnh viễn).</summary>
        public struct PickGift
        {
            public int Item, Min, Max, Days;
        }
    }
}
