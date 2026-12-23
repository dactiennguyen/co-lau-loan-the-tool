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
        public int BagOpen = 40;
        public bool BrokenEquip;
        /// <summary>Hiện ô Ẩn Cải Trang: người chơi có cải trang và server có tính năng này (gói Costume).</summary>
        public bool CostumeToggle;

        public struct OpenFee
        {
            public int Fee, Currency;
        }
    }
}
