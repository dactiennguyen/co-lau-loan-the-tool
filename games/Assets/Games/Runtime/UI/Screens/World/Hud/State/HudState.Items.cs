using System.Collections.Generic;
using Games.Core.Items;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public List<ItemStack> BagItems = new List<ItemStack>();
        public ItemStack[] Equipped = new ItemStack[10];
    }
}
