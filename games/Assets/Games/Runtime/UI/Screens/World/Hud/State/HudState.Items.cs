using System.Collections.Generic;
using Games.Core.Items;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public List<ItemStack> bagItems = new List<ItemStack>();
        public ItemStack[] equipped = new ItemStack[10];
    }
}
