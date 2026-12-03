using System.Collections.Generic;
using Games.Core.Items;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public List<ItemStack> BagItems = new List<ItemStack>();
        public ItemStack[] Equipped = new ItemStack[10];
        public GearSetConfig GearSets = new GearSetConfig();
        public Dictionary<int, OpenFee> OpenFees = new Dictionary<int, OpenFee>();

        public struct OpenFee
        {
            public int Fee, Currency;
        }
    }
}
