using System;

namespace Games.Core.Items
{
    public static class ItemSlotRules
    {
        public static int Rows(int open, int cols) => cols <= 0 ? 0 : Math.Max(0, open) / cols + 1;

        public static bool Locked(int index, int open) => index >= open;

        public static bool ShowPlus(int plus) => plus >= 1;

        public static bool ShowQuantity(int maxStack, int quantity) => maxStack > 1 && quantity > 0;

        public static bool Broken(int durability, int maxDurability) => durability == 0 && maxDurability > 0;
    }
}
