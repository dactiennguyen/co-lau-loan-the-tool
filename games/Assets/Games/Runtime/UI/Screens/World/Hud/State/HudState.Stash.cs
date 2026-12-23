using System;
using Games.Core.Items;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        /// <summary>Kho đồ của NPC (docs/app/hud-windows.md#kho-đồ).</summary>
        public StashState Stash { get; } = new StashState();
    }

    public sealed class StashState
    {
        /// <summary>Các ô kho, dài bằng sức chứa; null là ô trống.</summary>
        public ItemStack[] Slots = Array.Empty<ItemStack>();

        public int Used
        {
            get
            {
                int n = 0;
                foreach (ItemStack it in Slots)
                    if (it != null) n++;
                return n;
            }
        }

        public ItemStack At(int slot) => slot >= 0 && slot < Slots.Length ? Slots[slot] : null;
    }
}
